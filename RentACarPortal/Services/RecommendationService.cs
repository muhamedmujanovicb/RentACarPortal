using Microsoft.EntityFrameworkCore;
using RentACarPortal.Data;
using RentACarPortal.Models;

namespace RentACarPortal.Services
{
    public class RecommendationService
    {
        private const double DefaultFuelPrice = 1.5;
        private readonly AppDbContext _context;

        public RecommendationService(AppDbContext context)
        {
            _context = context;
        }

        public List<RecommendedVehicle> Recommend(VehicleRecommendation input)
        {
            // 1. Candidates: available vehicles of the chosen company
            var vehicles = _context.Vehicles
                .Include(v => v.VehicleMake)
                .Include(v => v.VehicleModel)
                .Include(v => v.VehicleType)
                .Where(v => v.Company!.Username == input.rentalFirm && v.Status == VehicleStatus.Available)
                .ToList();

            //everyone has to fit, even if fewer seats were picked
            int neededSeats = Math.Max(input.passengerCount, input.seats);
            bool needsChildSafety = input.hasChildren || input.childrenSafety;
            bool roughConditions = input.weather == Weather.Blizzard
                                || input.terrainType == TripTerrain.Snow
                                || input.terrainType == TripTerrain.OffRoad;
            bool longTrip = input.distance > 500 || input.tripDuration >= 7;

            var results = new List<RecommendedVehicle>();

            foreach (var car in vehicles)
            {
                // 2. Hard constraints: failing one removes the car
                if (car.NumberOfSeats < neededSeats) continue;
                if (needsChildSafety && !car.HasChildrenSafety) continue;

                double tripCost = TripCost(car, input);
                if (tripCost > input.budget) continue;

                // 3. Soft scoring: points plus a reason for each
                int score = 0;
                var reasons = new List<string>();

                void Add(int points, string text)
                {
                    score += points;
                    reasons.Add($"{(points > 0 ? "+" : "")}{points}: {text}");
                }

                bool allWheels = car.DriveTerrain == DriveTrain.Awd || car.DriveTerrain == DriveTrain.FourWheelDrive;

                if (roughConditions)
                {
                    if (allWheels) Add(50, "AWD/4WD for snow, blizzard or off-road");
                    else if (car.DriveTerrain == DriveTrain.TwoWheelDrive) Add(-50, "2WD in snow, blizzard or off-road");
                }
                else if (input.weather == Weather.HeavyRain && allWheels)
                {
                    Add(20, "AWD/4WD for heavy rain");
                }

                if (input.hasElderly && (car.VehicleTypeId == VehicleTypeIds.Suv || car.VehicleTypeId == VehicleTypeIds.Minivan))
                    Add(50, "Easy to get in and out for elderly passengers");

                if (longTrip)
                {
                    if (car.ACtype == AcType.Dual) Add(20, "Dual-zone AC for a long trip");
                    if (VehicleTypeIds.Comfortable.Contains(car.VehicleTypeId)) Add(20, "Comfortable body type for a long trip");
                }

                if (input.hasGps && car.HasNavigation) Add(10, "Built-in GPS");

                // Preferences from the vehicle section of the form
                if (input.driveTerrain != DriveTrain.Unknown && car.DriveTerrain == input.driveTerrain)
                    Add(15, "Your preferred drivetrain");
                //sizes go from small to big, so a bigger boot counts too
                if (input.bootSpace != BootSize.Unknown && car.BootSpace >= input.bootSpace)
                    Add(15, "Boot is big enough");
                if (input.acType == AcType.Dual && car.ACtype == AcType.Dual)
                    Add(10, "Your preferred dual-zone AC");
                if (input.fuelConsumption > 0 && car.FuelEfficiency <= input.fuelConsumption)
                    Add(10, "Within your fuel consumption target");
                if (input.dailyRate > 0 && car.DailyRate <= input.dailyRate)
                    Add(10, "Within your preferred daily rate");

                results.Add(new RecommendedVehicle(car, score, Math.Round(tripCost, 2), reasons));
            }

            // 4. Best score first; the cheaper trip wins a tie
            return results
                .OrderByDescending(r => r.Score)
                .ThenBy(r => r.TripCost)
                .ToList();
        }

        private static double TripCost(Vehicle car, VehicleRecommendation input)
        {
            //hybrids count as petrol
            double pricePerLitre = car.FuelType == FuelType.Diesel ? input.dieselPrice : input.petrolPrice;
            //no price filled in
            if (pricePerLitre <= 0) pricePerLitre = DefaultFuelPrice;

            //fuel efficiency is in litres per 100 km
            double litres = input.distance / 100.0 * car.FuelEfficiency;
            return litres * pricePerLitre + input.highwayCosts + car.DailyRate * input.tripDuration;
        }
    }
}