using Microsoft.EntityFrameworkCore;
using RentACarPortal.Data;
using RentACarPortal.Models;

namespace RentACarPortal.Services
{
    public class BookingManager
    {
        private readonly AppDbContext _context;

        public BookingManager(AppDbContext context)
        {
            _context = context;
        }

        //holds the vehicle and creates the request in one save, returns null if the booking failed
        public ContractEmailData? CreateContractRequest(
            int vehicleId,
            string loggedInUser,
            string driverFullName,
            DateOnly dateOfBirth,
            string personalIdNumber,
            string telephone,
            string address,
            string drivingLicenseNumber,
            string passportNumber,
            string placeOfIssue,
            DateOnly dateOfIssue,
            string notes,
            DateOnly rentStartDate,
            int rentLength
        )
        {
            var user = _context.Clients.FirstOrDefault(u => u.Username == loggedInUser);
            if (user == null) return null;

            var vehicle = _context.Vehicles
                .Include(v => v.VehicleMake)
                .Include(v => v.VehicleModel)
                .Include(v => v.VehicleType)
                .Include(v => v.Company)
                .FirstOrDefault(v => v.Id == vehicleId);
            if (vehicle == null || vehicle.Status != VehicleStatus.Available) return null;

            //change 1: hold the vehicle (not saved yet)
            vehicle.Status = VehicleStatus.Pending;
            vehicle.HoldExpiresAt = DateTime.Now.AddMinutes(10);
            //new stamp, so if someone else booked it in the meantime the save fails
            vehicle.Version = Guid.NewGuid();

            //change 2: create the request (not saved yet)
            var newContract = new Contract
            {
                ClientId = user.Id,
                VehicleId = vehicle.Id,
                RegisterNumberOfVehicle = vehicle.RegisterNumberOfVehicle,
                TypeOfVehicle = vehicle.VehicleType?.Name ?? "Unknown",
                RentDriver = driverFullName,
                Address = address,
                Telephone = telephone,
                PassportNumber = passportNumber,
                PlaceOfIssue = placeOfIssue,
                DateOfIssue = dateOfIssue,
                DateOfBirth = dateOfBirth,
                PersonalNumber = personalIdNumber,
                DrivingLicenseNumber = drivingLicenseNumber,
                RentalStartDate = rentStartDate,
                RentalEndDate = rentStartDate.AddDays(rentLength),
                //the form only asks for one city, so it's used for pickup and return
                RentalStartPlace = placeOfIssue,
                RentalEndPlace = placeOfIssue,
                Comment = notes,
                Status = ContractStatus.Pending,
                TotalPrice = vehicle.DailyRate * rentLength
            };
            _context.Contracts.Add(newContract);

            try
            {
                _context.SaveChanges(); //both changes are saved, or neither is
            }
            catch (DbUpdateConcurrencyException)
            {
                return null; //someone else booked the vehicle first
            }

            return new ContractEmailData(
                ClientEmail: user.Email,
                ClientUsername: user.Username,
                CompanyEmail: vehicle.Company?.Email ?? string.Empty,
                CompanyName: vehicle.Company?.Username ?? string.Empty,
                VehicleName: $"{vehicle.VehicleMake?.Name} {vehicle.VehicleModel?.Name}",
                RegisterNumber: newContract.RegisterNumberOfVehicle,
                StartDate: newContract.RentalStartDate,
                EndDate: newContract.RentalEndDate,
                TotalPrice: newContract.TotalPrice,
                DriverName: newContract.RentDriver,
                Comment: newContract.Comment,
                Remarks: string.Empty);
        }
    }
}