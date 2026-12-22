namespace RentACarPortal.Models
{
    //have to match the ids in VehicleTypeSeed
    public static class VehicleTypeIds
    {
        public const int Sedan = 1, Hatchback = 2, Estate = 3, Suv = 4,
                         Minivan = 5, Van = 6, Convertible = 7, Coupe = 8;

        public static readonly int[] Comfortable = { Sedan, Estate, Suv, Minivan };
    }
}