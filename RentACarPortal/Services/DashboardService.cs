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

        //the logged in company
        private Company? GetCompany(string username) => _context.Companies.FirstOrDefault(c => c.Username == username);
        //a request has no company until it's answered, so until then it belongs to whoever owns the vehicle
        private IQueryable<Contract> ContractsOwnedBy(int companyId) =>
        _context.Contracts.Where(c => c.CompanyId == companyId || 
        (c.CompanyId == null && _context.Vehicles.Any(v => v.CompanyId == companyId && v.RegisterNumberOfVehicle == c.RegisterNumberOfVehicle)));

        //gives the waiting requests and closes the ones whose time ran out
        //nothing runs in the background, so that only happens when the dashboard is opened
        public List<Contract> GetPendingContractsAndProcessExpirations(string loggedInUser)
        {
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

            //vehicles whose 10 minutes ran out
            var expiredVehicles = currentUser.Vehicles
                .Where(v => v.HoldExpiresAt != null && v.HoldExpiresAt <= currentTime)
                .ToList();

            if (expiredVehicles.Any())
            {
                var expiredRegs = expiredVehicles.Select(v => v.RegisterNumberOfVehicle).ToList();

                //the requests waiting on those vehicles
                var expiredContracts = _context.Contracts
                    .Where(c => c.Status == ContractStatus.Pending && expiredRegs.Contains(c.RegisterNumberOfVehicle))
                    .ToList();

                //free the vehicles again
                foreach (var vehicle in expiredVehicles)
                {
                    vehicle.Status = VehicleStatus.Available;
                    vehicle.HoldExpiresAt = null;
                    vehicle.Version = Guid.NewGuid();
                }

                //keep the request as history, but without the driver's details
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

        //lookups = make, model and type, so the pages can show names instead of ids
        public List<Vehicle> GetCompanyFleetWithLookups(string loggedInUser)
        {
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
            var user = _context.Companies
                .Include(u => u.Contracts)
                .FirstOrDefault(u => u.Username == loggedInUser);

            return user?.Contracts.ToList() ?? new List<Contract>();
        }

        public (Contract? Contract, Vehicle? Vehicle) GetContractRequestDetails(int id, string loggedInUser)
        {
            var company = GetCompany(loggedInUser);
            if (company == null) return (null, null);

            //only requests still waiting, an answered one can't be opened again
            var contract = ContractsOwnedBy(company.Id)
                .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Pending);
            if (contract == null) return (null, null);

            //looks unused, but ef connects it to contract.Vehicle by itself and the page needs that
            var vehicle = _context.Vehicles
                .Include(v => v.VehicleMake)
                .Include(v => v.VehicleModel)
                .FirstOrDefault(v => v.RegisterNumberOfVehicle == contract.RegisterNumberOfVehicle);

            return (contract, vehicle);
        }

        public bool UpdateContractStatus(int id, string newStatus, string loggedInUser)
        {
            //the only two ways a contract can end
            if (newStatus != ContractStatus.Completed && newStatus != ContractStatus.Cancelled) return false;

            var company = GetCompany(loggedInUser);
            if (company == null) return false;

            //only active ones, so a finished contract can't be changed again
            var contract = ContractsOwnedBy(company.Id)
                .Include(c => c.Vehicle)
                .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Active);
            if (contract == null) return false;

            contract.Status = newStatus;

            //older walk-in contracts have no vehicle
            if (contract.Vehicle != null)
            {
                //the car is back, so it can be rented again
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
            var companyUser = GetCompany(loggedInUser);
            if (companyUser == null) return null;

            //has to be pending, otherwise it was already answered or it expired
            var contract = ContractsOwnedBy(companyUser.Id)
                    .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleMake)
                    .Include(c => c.Vehicle).ThenInclude(v => v!.VehicleModel)
                    .Include(c => c.Client)
                    .FirstOrDefault(c => c.Id == id && c.Status == ContractStatus.Pending);
            if (contract == null) return null;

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

        //like accept, but the car is freed and the driver's details are wiped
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

            var emailData = BuildEmailData(contract, companyUser, CleanRemarks(remarks)); //has to happen before the details are wiped below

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
            //returning it the same day still costs one day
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

        //the form stops at 500 too, this is for when someone gets around it
        private static string CleanRemarks(string? remarks)
        {
            var cleaned = remarks?.Trim() ?? string.Empty;
            return cleaned.Length > MaxRemarksLength ? cleaned.Substring(0, MaxRemarksLength) : cleaned;
        }

        //wipes everything about the driver, but keeps the vehicle, dates and price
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
            contract.Comment = string.Empty;            // people can write anything in here, so it goes too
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