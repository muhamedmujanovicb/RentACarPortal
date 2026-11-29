namespace RentACarPortal.Models
{
    public record RecommendedVehicle(Vehicle Vehicle, int Score, double TripCost, List<string> Reasons);
}