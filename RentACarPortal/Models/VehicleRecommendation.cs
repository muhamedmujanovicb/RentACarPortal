
namespace RentACarPortal.Models
{
    public class VehicleRecommendation
    {
        public int seats { get; set; }
        public double fuelConsumption { get; set; }
        public double dailyRate { get; set; }
        public bool childrenSafety { get; set; }
        public DriveTrain driveTerrain { get; set; }
        public BootSize bootSpace { get; set; }
        public AcType acType { get; set; }
        public bool hasGps { get; set; }

        public string terrainType { get; set; } = string.Empty;
        public int tripDuration { get; set; }
        public int passengerCount { get; set; }
        public bool hasChildren { get; set; }
        public bool hasElderly { get; set; }
        public int distance { get; set; }
        public int budget { get; set; }
        public string weather { get; set; } = string.Empty;

        public double fuelCost { get; set; }
        public double highwayCosts { get; set; }
    }
}
