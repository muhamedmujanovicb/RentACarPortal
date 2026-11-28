using System.ComponentModel.DataAnnotations;

namespace RentACarPortal.Models
{
    public class Vehicle
    {
        // IMPORTANT ATTRIBUTES
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company? Company { get; set; }
        [ConcurrencyCheck]
        public Guid Version { get; set; } = Guid.NewGuid();

        // VEHICLE MAKE LINK
        public int VehicleMakeId { get; set; }
        public VehicleMake? VehicleMake { get; set; }

        // VEHICLE MODEL LINK
        public int VehicleModelId { get; set; }
        public VehicleModel? VehicleModel { get; set; }

        // VEHICLE SPECIFIC ATTRIBUTES
        public int Year { get; set; }
        public int NumberOfSeats { get; set; }
        public FuelType FuelType { get; set; }
        public Transmission Transmission { get; set; }
        public double FuelEfficiency { get; set; }
        public double FuelTankSize { get; set; }

        // VEHICLE TYPE LINK
        public int VehicleTypeId { get; set; }
        public VehicleType? VehicleType { get; set; }

        //OTHER ATTRIBUTES
        public bool HasChildrenSafety { get; set; }
        public DriveTrain DriveTerrain { get; set; }
        public BootSize BootSpace { get; set; }
        public AcType ACtype { get; set; }
        public bool HasNavigation { get; set; }
        public DateTime? HoldExpiresAt { get; set; }

        // VEHICLE BUSINESS ATTRIBUTES
        public double DailyRate { get; set; }
        public bool HasInsurance { get; set; }
        public string Status { get; set; } = VehicleStatus.Available;
        public string RegisterNumberOfVehicle { get; set; } = string.Empty;

        public Vehicle() { }
    }
}