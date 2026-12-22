using Microsoft.EntityFrameworkCore;
using RentACarPortal.Data;
using RentACarPortal.Models;

namespace RentACarPortal.Services
{
    public class StatisticsService
    {
        private readonly AppDbContext _context;

        public StatisticsService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<StatisticsDataDto?> GetStatisticsDataAsync(string currentUsername)
        {
            var user = await _context.Companies.FirstOrDefaultAsync(u => u.Username == currentUsername);
            if (user == null)
            {
                return null;
            }

            //the names are needed for the charts
            var userVehicles = await _context.Vehicles
                .Include(v => v.VehicleMake)
                .Include(v => v.VehicleModel)
                .Include(v => v.VehicleType)
                .Where(v => v.CompanyId == user.Id)
                .ToListAsync();

            int totalFleetCount = userVehicles.Count;

            //only rentals that really happened, so nothing pending, cancelled, declined or expired
            var userContracts = await _context.Contracts
                .Where(c => c.CompanyId == user.Id && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Completed))
                .ToListAsync();

            //chart 1: how much of the fleet was rented each month
            var utilizationByMonth = userContracts
                .GroupBy(c => new { c.RentalStartDate.Year, c.RentalStartDate.Month })
                .Select(g => new {
                    Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                    RentedCount = g.Where(c => c.VehicleId != null).Select(c => c.VehicleId).Distinct().Count()
                })
                .OrderBy(x => x.Period)
                .ToList();

            double overallUtilization = totalFleetCount > 0 ? ((double)(userContracts.Select(c => c.VehicleId).Distinct().Count()) / totalFleetCount) * 100 : 0;

            var utilizationMonths = utilizationByMonth.Any() ? utilizationByMonth.Select(x => x.Period).ToArray() : new[] { "Current Fleet" };
            var utilizationValues = utilizationByMonth.Any() ? utilizationByMonth.Select(x => totalFleetCount > 0 ? Math.Round(((double)x.RentedCount / totalFleetCount) * 100, 1) : 0.0).ToArray() : new[] { Math.Round(overallUtilization, 1) };

            //chart 2: which vehicle types earn the most
            var revenueByType = userVehicles
                .Join(userContracts,
                        //both sides of a join need the same type
                        vehicle => (int?)vehicle.Id,
                        contract => contract.VehicleId,
                    (vehicle, contract) => new {
                        Type = vehicle.VehicleType?.Name ?? "Standard",
                        //the price from the day of the deal, not today's rate
                        Revenue = contract.TotalPrice
                    })
                .GroupBy(x => x.Type)
                .Select(g => new {
                    Type = g.Key,
                    TotalRevenue = g.Sum(x => x.Revenue)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .Take(5)
                .ToList();

            var revenueLabels = revenueByType.Select(x => x.Type).ToArray();
            var revenueValues = revenueByType.Select(x => x.TotalRevenue).ToArray();

            //chart 3: the five most rented vehicles
            var popularVehicles = userVehicles
                //a normal join would skip the vehicles nobody rented yet
                .GroupJoin(userContracts,
                    vehicle => (int?)vehicle.Id,
                    contract => contract.VehicleId,
                    (vehicle, contracts) => new {
                        VehicleName = vehicle.VehicleMake != null && vehicle.VehicleModel != null
                            ? $"{vehicle.VehicleMake.Name} {vehicle.VehicleModel.Name}"
                            : $"{vehicle.VehicleMake} {vehicle.VehicleModel}",
                        RentalCount = contracts.Count()
                    })
                .OrderByDescending(x => x.RentalCount)
                .Take(5)
                .ToList();

            var popularLabels = popularVehicles.Select(x => x.VehicleName).ToArray();
            var popularValues = popularVehicles.Select(x => (double)x.RentalCount).ToArray();

            //chart 4: how long each type is usually rented
            var avgDurationByType = userContracts
                .Join(userVehicles,
                    contract => contract.VehicleId,
                    vehicle => (int?)vehicle.Id,
                    (contract, vehicle) => new {
                        //returning it the same day counts as one day
                        RentLength = (double)Math.Max(1, contract.RentalEndDate.DayNumber - contract.RentalStartDate.DayNumber),
                        Type = vehicle.VehicleType?.Name ?? "Standard"
                    })
                .GroupBy(x => x.Type)
                .Select(g => new {
                    Type = g.Key,
                    AvgDuration = g.Average(x => x.RentLength)
                })
                .ToList();

            var durationLabels = avgDurationByType.Select(x => x.Type).ToArray();
            var durationValues = avgDurationByType.Select(x => Math.Round(x.AvgDuration, 1)).ToArray();

            return new StatisticsDataDto
            {
                UtilizationMonths = utilizationMonths,
                UtilizationValues = utilizationValues,
                RevenueLabels = revenueLabels,
                RevenueValues = revenueValues,
                PopularLabels = popularLabels,
                PopularValues = popularValues,
                DurationLabels = durationLabels,
                DurationValues = durationValues
            };
        }

        public class StatisticsDataDto
        {
            public string[] UtilizationMonths { get; set; } = Array.Empty<string>();
            public double[] UtilizationValues { get; set; } = Array.Empty<double>();
            public string[] RevenueLabels { get; set; } = Array.Empty<string>();
            public double[] RevenueValues { get; set; } = Array.Empty<double>();
            public string[] PopularLabels { get; set; } = Array.Empty<string>();
            public double[] PopularValues { get; set; } = Array.Empty<double>();
            public string[] DurationLabels { get; set; } = Array.Empty<string>();
            public double[] DurationValues { get; set; } = Array.Empty<double>();
        }
    }
}