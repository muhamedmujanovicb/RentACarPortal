using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Services;
using Microsoft.AspNetCore.Authorization;
using RentACarPortal.Models;

namespace RentACarPortal.Controllers
{
    [Authorize(Roles = "Company")]

    public class ContractHistoryController : Controller
    {
        private readonly DashboardService _dashboardService;

        public ContractHistoryController(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet]
        public IActionResult ContractHistory()
        {
            var loggedInUser = User.Identity!.Name!;
            ViewBag.Username = loggedInUser;
            //calls for dashboard service to get all of the company contracts by the username provided
            var contracts = _dashboardService.GetCompanyContracts(loggedInUser);
            return View(contracts);
        }

        [HttpPost]
        public IActionResult UpdateStatus(int id, string newStatus)
        {
            //400: the request itself is wrong, these are the only two allowed values
            if (newStatus != ContractStatus.Completed && newStatus != ContractStatus.Cancelled) return BadRequest();

            var loggedInUser = User.Identity!.Name!;
            if (!_dashboardService.UpdateContractStatus(id, newStatus, loggedInUser))
            {
                TempData["DashboardError"] = "That contract was already completed or cancelled.";
            }
            return RedirectToAction("Dashboard", "Dashboard");
        }
    }
}