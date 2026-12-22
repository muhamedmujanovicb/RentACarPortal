using System.ComponentModel.DataAnnotations;

namespace RentACarPortal.Models
{
    public class Vehicle
    {
        //id and links to other tables
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company? Company { get; set; }
        //changes on every update, so two people can't save over each other
        [ConcurrencyCheck]
        public Guid Version { get; set; } = Guid.NewGuid();

        public int VehicleMakeId { get; set; }
        public VehicleMake? VehicleMake { get; set; }

        public int VehicleModelId { get; set; }
        public VehicleModel? VehicleModel { get; set; }

        //technical details
        public int Year { get; set; }
        public int NumberOfSeats { get; set; }
        public FuelType FuelType { get; set; }
        public Transmission Transmission { get; set; }
        //litres per 100 km
        public double FuelEfficiency { get; set; }
        public double FuelTankSize { get; set; }

        public int VehicleTypeId { get; set; }
        public VehicleType? VehicleType { get; set; }

        //features
        public bool HasChildrenSafety { get; set; }
        public DriveTrain DriveTerrain { get; set; }
        public BootSize BootSpace { get; set; }
        public AcType ACtype { get; set; }
        public bool HasNavigation { get; set; }
        //when a waiting request runs out, empty if nobody is waiting
        public DateTime? HoldExpiresAt { get; set; }

        //price and availability
        public double DailyRate { get; set; }
        public bool HasInsurance { get; set; }
        public string Status { get; set; } = VehicleStatus.Available;
        public string RegisterNumberOfVehicle { get; set; } = string.Empty;

        public Vehicle() { }
    }
}