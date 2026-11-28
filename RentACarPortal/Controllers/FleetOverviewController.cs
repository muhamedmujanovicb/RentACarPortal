using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Services;
using Microsoft.AspNetCore.Authorization;

namespace RentACarPortal.Controllers
{
    [Authorize(Roles = "Company")]

    public class FleetOverviewController : Controller
    {
        private readonly DashboardService _dashboardService;
        private readonly FleetService _fleetService;

        public FleetOverviewController(DashboardService dashboardService, FleetService fleetService)
        {
            _dashboardService = dashboardService;
            _fleetService = fleetService;
        }

        [HttpGet]
        public IActionResult FleetOverview()
        {
            var loggedInUser = User.Identity!.Name!;
            ViewBag.Username = loggedInUser;
            //calls for dashboard service to get entire company fleet with lookups
            var vehicles = _dashboardService.GetCompanyFleetWithLookups(loggedInUser);
            return View(vehicles);
        }

        [HttpPost]
        public IActionResult DeleteVehicle(int id)
        {
            var loggedInUser = User.Identity!.Name!;

            if (_fleetService.VehicleHasContracts(id, loggedInUser))
            {
                TempData["FleetError"] = "This vehicle has contract history, so it can't be deleted.";
                return RedirectToAction("FleetOverview", "FleetOverview");
            }

            //calls for fleetservice to delete the vehicle if it passes the check
            if (!_fleetService.DeleteVehicle(id, loggedInUser)) return NotFound();
            return RedirectToAction("Dashboard", "Dashboard");
        }
    }
}