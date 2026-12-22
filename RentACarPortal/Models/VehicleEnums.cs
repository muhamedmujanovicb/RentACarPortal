namespace RentACarPortal.Models
{
    //0 is always Unknown, so an empty field never counts as a real choice
    public enum FuelType { Unknown = 0, Petrol = 1, Diesel = 2, Hybrid = 3 }
    public enum Transmission { Unknown = 0, Manual = 1, Automatic = 2 }
    public enum DriveTrain { Unknown = 0, TwoWheelDrive = 1, FourWheelDrive = 2, Awd = 3 }
    //keep these from small to big, the recommender compares them
    public enum BootSize { Unknown = 0, Small = 1, Medium = 2, Big = 3 }
    public enum AcType { Unknown = 0, Single = 1, Dual = 2 }
    public enum TripTerrain { Unknown = 0, City = 1, Highway = 2, OffRoad = 3, Snow = 4 }
    public enum Weather { Unknown = 0, Sunny = 1, HeavyRain = 2, Blizzard = 3 }

    //how they look on the pages, because 2WD reads better than TwoWheelDrive
    public static class VehicleEnumLabels
    {
        public static string Label(this DriveTrain value) => value switch
        {
            DriveTrain.TwoWheelDrive => "2WD",
            DriveTrain.FourWheelDrive => "4WD",
            DriveTrain.Awd => "AWD",
            _ => "Unknown"
        };

        public static string Label(this AcType value) => value switch
        {
            AcType.Single => "Single zone",
            AcType.Dual => "Dual zone",
            _ => "Unknown"
        };
    }
}
