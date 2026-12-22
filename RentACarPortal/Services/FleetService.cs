using Microsoft.EntityFrameworkCore;
using RentACarPortal.Data;
using RentACarPortal.Models;

namespace RentACarPortal.Services
{
    public class FleetService
    {
        private readonly AppDbContext _context;

        public FleetService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Vehicle>> GetAvailableVehiclesByCompanyAsync(string companyName)
        {
            if (string.IsNullOrWhiteSpace(companyName))
            {
                return new List<Vehicle>();
            }

            var company = await _context.Companies
                .Include(c => c.Vehicles)
                    .ThenInclude(v => v.VehicleMake)
                .Include(c => c.Vehicles)
                    .ThenInclude(v => v.VehicleModel)
                .Include(c => c.Vehicles)
                    .ThenInclude(v => v.VehicleType)
                .FirstOrDefaultAsync(c => c.Username.ToLower() == companyName.ToLower());

            if (company == null || company.Vehicles == null)
            {
                return new List<Vehicle>();
            }

            //only vehicles which can be booked right now
            return company.Vehicles
                .Where(v => v.Status == VehicleStatus.Available)
                .ToList();
        }

        public string? AddVehicleToFleet(Vehicle newVehicle, string loggedInUser)
        {
            var user = _context.Companies.FirstOrDefault(u => u.Username == loggedInUser);
            if (user == null) return "Your company account could not be found. Please log in again.";

            //an enum accepts any number, so check that it's one that really exists
            if (newVehicle.FuelType == FuelType.Unknown || !Enum.IsDefined(newVehicle.FuelType) ||
                newVehicle.Transmission == Transmission.Unknown || !Enum.IsDefined(newVehicle.Transmission) ||
                newVehicle.DriveTerrain == DriveTrain.Unknown || !Enum.IsDefined(newVehicle.DriveTerrain) ||
                newVehicle.BootSpace == BootSize.Unknown || !Enum.IsDefined(newVehicle.BootSpace) ||
                newVehicle.ACtype == AcType.Unknown || !Enum.IsDefined(newVehicle.ACtype))
            {
                return "Please choose a valid option for every vehicle feature.";
            }

            //the database would stop it too, this just gives a nicer message
            if (_context.Vehicles.Any(v => v.RegisterNumberOfVehicle == newVehicle.RegisterNumberOfVehicle))
                return "A vehicle with that registration number already exists.";

            newVehicle.CompanyId = user.Id;
            _context.Vehicles.Add(newVehicle);
            _context.SaveChanges();
            return null;
        }

        public bool VehicleHasContracts(int id, string loggedInUser) =>
                _context.Contracts.Any(c => c.VehicleId == id && c.Vehicle!.Company!.Username == loggedInUser);

        public bool DeleteVehicle(int id, string loggedInUser)
        {
            var company = _context.Companies.FirstOrDefault(c => c.Username == loggedInUser);
            if (company == null) return false;

            //has to be their own vehicle, otherwise anyone could delete it by changing the id
            var vehicle = _context.Vehicles.FirstOrDefault(v => v.Id == id && v.CompanyId == company.Id);
            if (vehicle == null) return false;

            _context.Vehicles.Remove(vehicle);
            _context.SaveChanges();
            return true;
        }

        //small lookups for the dropdowns and lists
        public List<VehicleMake> GetAllMakes() => _context.VehicleMake.ToList();
        public List<VehicleModel> GetAllModels() => _context.VehicleModel.ToList();
        public List<VehicleType> GetAllVehicleTypes() => _context.VehicleType.ToList();
        public List<Company> GetAllCompanies() => _context.Companies.ToList();
        public Vehicle? GetVehicleById(int id) => _context.Vehicles.Find(id);
    }
}