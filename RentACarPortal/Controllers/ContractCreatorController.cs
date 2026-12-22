using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Models;
using RentACarPortal.Services;
using Microsoft.AspNetCore.Authorization;

namespace RentACarPortal.Controllers
{
    [Authorize(Roles = "Company")]

    public class ContractCreatorController : Controller
    {
        private readonly DashboardService _dashboardService;

        public ContractCreatorController(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet]
        public IActionResult ContractCreator()
        {
            var loggedInUser = User.Identity!.Name!;
            ViewBag.Username = loggedInUser;
            //only available vehicles can be put on a new contract
            ViewBag.Vehicles = _dashboardService.GetCompanyFleetWithLookups(loggedInUser)
                .Where(v => v.Status == VehicleStatus.Available)
                .ToList();
            return View("ContractCreator");
        }

        [HttpPost]
        //only these fields are read from the form, so nobody can sneak in their own price or status
        public IActionResult NewContract([Bind("VehicleId,RentDriver,Address,Telephone,PassportNumber,PlaceOfIssue,DateOfIssue,DateOfBirth,PersonalNumber,DrivingLicenseNumber,RentalStartDate,RentalStartTime,RentalStartPlace,RentalEndDate,RentalEndTime,RentalEndPlace,Insurance,FuelRecieved,FuelReturned,FullTankSizeLiquid,Deposit,Comment,Remarks")] Contract newContract)
        {
            var loggedInUser = User.Identity!.Name!;
            var error = _dashboardService.CreateContract(newContract, loggedInUser);
            if (error != null)
            {
                TempData["ContractError"] = error;
                return RedirectToAction("ContractCreator");
            }
            return RedirectToAction("Dashboard", "Dashboard");
        }
    }
}