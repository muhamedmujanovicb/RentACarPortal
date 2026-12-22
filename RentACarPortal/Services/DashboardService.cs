using Microsoft.EntityFrameworkCore;
using RentACarPortal.Data;
using RentACarPortal.Models;

namespace RentACarPortal.Services
{
    public class DashboardService
    {
        private readonly AppDbContext _context;

        public DashboardService(AppDbContext context)
        {
            _context = context;
        }

        //no idea what queries here, not checked yet
        private Company? GetCompany(string username) => _context.Companies.FirstOrDefault(c => c.Username == username);
        private IQueryable<Contract> ContractsOwnedBy(int companyId) =>
        _context.Contracts.Where(c => c.CompanyId == companyId || 
        (c.CompanyId == null && _context.Vehicles.Any(v => v.CompanyId == companyId && v.RegisterNumberOfVehicle == c.RegisterNumberOfVehicle)));

        //gets pending contracts and eliminates expired ones
        public List<Contract> GetPendingContractsAndProcessExpirations(string loggedInUser)
        {
            //queries for a company vehicle by the company username
            var currentUser = _context.Companies
                .Include(u => u.Vehicles).ThenInclude(v => v.VehicleMake)
                .Include(u => u.Vehicles).ThenInclude(v => v.VehicleModel)
                .FirstOrDefault(u => u.Username == loggedInUser);

            if (currentUser == null || currentUser.Vehicles == null)
            {
                return new List<Contract>();
            }

            var currentTime = DateTime.Now;
            var companyVehicleRegs = currentUser.Vehicles.Select(v => v.RegisterNumberOfVehicle).ToList();

            // Check for expired vehicle holds and handle rollbacks
            var expiredVehicles = currentUser.Vehicles
                .Where(v => v.HoldExpiresAt != null && v.HoldExpiresAt <= currentTime)
                .ToList();

            if (expiredVehicles.Any())
            {
                //queries for expired requests on vehicles
                var expiredRegs = expiredVehicles.Select(v => v.RegisterNumberOfVehicle).ToList();

                //compares pending contracts and expired vehicles to check
                var expiredContracts = _context.Contracts
                    .Where(c => c.Status == ContractStatus.Pending && expiredRegs.Contains(c.RegisterNumberOfVehicle))
                    .ToList();

                //for every vehicle which has an expired contract it makes a new GUID 
                foreach (var vehicle in expiredVehicles)
                {
                    vehicle.Status = VehicleStatus.Available;
                    vehicle.HoldExpiresAt = null;
                    vehicle.Version = Guid.NewGuid();
                }

                //keeps expired requests as history
                foreach (var contract in expiredContracts)
                {
                    contract.Status = ContractStatus.Expired;
                    contract.CompanyId = currentUser.Id;
                    ClearPersonalData(contract);
                }

                try
                {
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    _context.ChangeTracker.Clear(); //forget our outdated copies and read fresh data below
                }
            }

            return _context.Contracts
                .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleMake)
                .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleModel)
                .Where(c => c.Status == ContractStatus.Pending && companyVehicleRegs.Contains(c.RegisterNumberOfVehicle))
                .OrderByDescending(c => c.Id)
                .ToList();
        }

        public List<Vehicle> GetCompanyFleetWithLookups(string loggedInUser)
        {
            //queries for all vehicles by vehicle make, model and type in the company which matches the username
            var user = _context.Companies
                .Include(u => u.Vehicles)
                    .ThenInclude(v => v.VehicleMake)
                .Include(u => u.Vehicles)
                    .ThenInclude(v => v.VehicleModel)
                .Include(u => u.Vehicles)
                    .ThenInclude(v => v.VehicleType) 
                .FirstOrDefault(u => u.Username == loggedInUser);

            return user?.Vehicles.ToList() ?? new List<Vehicle>();
        }

        public List<Contract> GetCompanyContracts(string loggedInUser)
        {
            //queries for companies and their contracts which are linked by ids based on the username provided
            var user = _context.Companies
                .Include(u => u.Contracts)
                .FirstOrDefault(u => u.Username == loggedInUser);

            return user?.Contracts.ToList() ?? new List<Contract>();
        }

        public (Contract? Contract, Vehicle? Vehicle) GetContractRequestDetails(int id, string loggedInUser)
        {
            //gets company by the username
            var company = GetCompany(loggedInUser);
            if (company == null) return (null, null); //if not exist, fail fast

            //gets call contracts owned by the provided company by id
            var contract = ContractsOwnedBy(company.Id)
                .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Pending);
            if (contract == null) return (null, null); //if none exist by id, fail fast

            //queries for all vehicles with the vehicle make and model id as the vehicle with the matching register number
            var vehicle = _context.Vehicles
                .Include(v => v.VehicleMake)
                .Include(v => v.VehicleModel)
                .FirstOrDefault(v => v.RegisterNumberOfVehicle == contract.RegisterNumberOfVehicle);

            return (contract, vehicle);
        }

        public bool UpdateContractStatus(int id, string newStatus, string loggedInUser)
        {
            //if the contract is not completed and the new status is not cancelled, return false aka fail fast
            if (newStatus != ContractStatus.Completed && newStatus != ContractStatus.Cancelled) return false;

            //checks if the company exists by username
            var company = GetCompany(loggedInUser);
            if (company == null) return false;

            //queries for contracts owned by the company by the company id, inlcudes all of the vehicles owned by the company by id
            //which have an active status
            var contract = ContractsOwnedBy(company.Id)
                .Include(c => c.Vehicle)
                .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Active);
            //if there is none, fail fast
            if (contract == null) return false;

            //sets the status for the contract
            contract.Status = newStatus;

            //if the vehicle linked to the contract is not null
            if (contract.Vehicle != null)
            {
                //change vehicle status and the expireation date and set a new GUID
                contract.Vehicle.Status = VehicleStatus.Available;
                contract.Vehicle.HoldExpiresAt = null;
                contract.Vehicle.Version = Guid.NewGuid();
            }

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return false; //another tab or user changed the vehicle first
            }

            return true;
        }

        public ContractEmailData? AcceptContractRequest(int id, string loggedInUser, string? remarks)
        {
            //gets the company by the provided username
            var companyUser = GetCompany(loggedInUser);
            if (companyUser == null) return null; //if there is none fail fast

            //gets all contracts owned by the company by id which include the vehicle by it's id and if it's status is pending
            var contract = ContractsOwnedBy(companyUser.Id)
                    .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleMake)
                    .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleModel)
                    .Include(c => c.Client)
                    .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Pending);
            if (contract == null) return null;//if none match the query, fail fast

            //remarks adjustment
            contract.Remarks = CleanRemarks(remarks);

            contract.Status = ContractStatus.Active;
            contract.RentalStation = loggedInUser;
            contract.CompanyId = companyUser.Id;

            if (contract.Vehicle != null)
            {
                contract.Vehicle.Status = VehicleStatus.Rented;
                contract.Vehicle.HoldExpiresAt = null;
                contract.Vehicle.Version = Guid.NewGuid();
            }

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return null; //another tab or user changed the vehicle first
            }

            return BuildEmailData(contract, companyUser, contract.Remarks);
        }

        //ENTIRE METHOD IS LIKE ACCEPT CONTRACT REQUEST IN THIS SERVICE
        public ContractEmailData? DeclineContractRequest(int id, string loggedInUser, string? remarks)
        {
            var companyUser = GetCompany(loggedInUser);
            if (companyUser == null) return null;

            var contract = ContractsOwnedBy(companyUser.Id)
                    .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleMake)
                    .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleModel)
                    .Include(c => c.Client)
                    .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Pending);
            if (contract == null) return null;

            var emailData = BuildEmailData(contract, companyUser, CleanRemarks(remarks)); // BEFORE clearing the data

            if (contract.Vehicle != null)
            {
                contract.Vehicle.Status = VehicleStatus.Available;
                contract.Vehicle.HoldExpiresAt = null;
                contract.Vehicle.Version = Guid.NewGuid();
            }

            contract.Status = ContractStatus.Declined;
            contract.CompanyId = companyUser.Id;
            ClearPersonalData(contract);

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return null; //another tab or user changed the vehicle first
            }

            return emailData;
        }

        public string? CreateContract(Contract newContract, string loggedInUser)
        {
            var company = GetCompany(loggedInUser);
            if (company == null) return "Your company account could not be found. Please log in again.";

            int days = newContract.RentalEndDate.DayNumber - newContract.RentalStartDate.DayNumber;
            if (newContract.RentalStartDate == default || days < 0 || days > 365)
                return "The return date must be on or after the pickup date, and at most 365 days later.";

            //only finds the vehicle if it belongs to this company
            var vehicle = _context.Vehicles
                .Include(v => v.VehicleType)
                .FirstOrDefault(v => v.Id == newContract.VehicleId && v.CompanyId == company.Id);
            if (vehicle == null || vehicle.Status != VehicleStatus.Available)
                return "That vehicle is not available. Please choose another one.";

            //filled in by the server, never by the form
            newContract.CompanyId = company.Id;
            newContract.RentalStation = loggedInUser;
            newContract.RegisterNumberOfVehicle = vehicle.RegisterNumberOfVehicle;
            newContract.TypeOfVehicle = vehicle.VehicleType?.Name ?? "Unknown";
            newContract.TotalPrice = vehicle.DailyRate * Math.Max(1, days);

            //optional fields arrive as null when left empty, but the database requires a value
            newContract.Comment ??= string.Empty;
            newContract.Remarks ??= string.Empty;
            newContract.FuelReturned ??= string.Empty;

            vehicle.Status = VehicleStatus.Rented;
            vehicle.HoldExpiresAt = null;
            vehicle.Version = Guid.NewGuid();

            _context.Contracts.Add(newContract);

            try
            {
                _context.SaveChanges(); //saves the contract and the vehicle together
            }
            catch (DbUpdateConcurrencyException)
            {
                return "That vehicle was just taken. Please choose another one.";
            }

            return null;
        }

        private const int MaxRemarksLength = 500;

        private static string CleanRemarks(string? remarks)
        {
            var cleaned = remarks?.Trim() ?? string.Empty;
            return cleaned.Length > MaxRemarksLength ? cleaned.Substring(0, MaxRemarksLength) : cleaned;
        }

        // Keeps what the recommender needs and removes the driver's personal details
        private static void ClearPersonalData(Contract contract)
        {
            contract.DriverFullName = string.Empty;
            contract.RentDriver = string.Empty;
            contract.Address = string.Empty;
            contract.Telephone = string.Empty;
            contract.PassportNumber = string.Empty;
            contract.PlaceOfIssue = string.Empty;
            contract.PersonalNumber = string.Empty;
            contract.DrivingLicenseNumber = string.Empty;
            contract.DateOfIssue = default;
            contract.DateOfBirth = default;
            contract.RentalStartPlace = string.Empty;   // booking copies PlaceOfIssue here
            contract.RentalEndPlace = string.Empty;
            contract.Comment = string.Empty;            // free text can contain anything
        }

        private static ContractEmailData BuildEmailData(Contract contract, Company company, string remarks) =>
            new ContractEmailData(
                ClientEmail: contract.Client?.Email ?? string.Empty,
                ClientUsername: contract.Client?.Username ?? string.Empty,
                CompanyEmail: company.Email,
                CompanyName: company.Username,
                VehicleName: contract.Vehicle != null
                        ? $"{contract.Vehicle.VehicleMake?.Name} {contract.Vehicle.VehicleModel?.Name}"
                        : contract.TypeOfVehicle,
                RegisterNumber: contract.RegisterNumberOfVehicle,
                StartDate: contract.RentalStartDate,
                EndDate: contract.RentalEndDate,
                TotalPrice: contract.TotalPrice,
                DriverName: contract.RentDriver,
                Comment: contract.Comment,
                Remarks: remarks);
    }
}