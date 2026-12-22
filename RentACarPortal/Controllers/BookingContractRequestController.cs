using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Services;
using Microsoft.AspNetCore.Authorization;

namespace RentACarPortal.Controllers
{
    [Authorize(Roles = "Client")]

    public class BookingContractRequestController : Controller
    {
        private readonly BookingManager _bookingManager;
        private readonly FleetService _fleetService;
        private readonly NotificationManager _notificationManager;

        public BookingContractRequestController(BookingManager bookingManager, FleetService fleetService, NotificationManager notificationManager)
        {
            _bookingManager = bookingManager;
            _fleetService = fleetService;
            _notificationManager = notificationManager;
        }

        [HttpGet]
        public IActionResult BookingContractRequest(string selectedCompany, int vehicleId)
        {
            var loggedInUser = User.Identity!.Name!;
            ViewBag.Username = loggedInUser;
            ViewBag.SelectedCompany = selectedCompany;

            var vehicle = _fleetService.GetVehicleById(vehicleId);
            //only for showing the price on the form, the real one is calculated when the request is sent
            ViewBag.VehiclePrice = vehicle != null ? vehicle.DailyRate : 0.00;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SubmitRequest(
            int vehicleId,
            string driverFullName,
            DateOnly dateOfBirth,
            string personalIdNumber,
            string telephone,
            string address,
            string drivingLicenseNumber,
            string passportNumber,
            string placeOfIssue,
            DateOnly dateOfIssue,
            DateOnly rentStartDate,
            int rentLength,
            string? notes
        )
        {
            var loggedInUser = User.Identity!.Name!;

            //checked here too, because the limits in the form can be removed in the browser
            if (rentLength < 1 || rentLength > 365)
            {
                TempData["BookingError"] = "Rent length must be between 1 and 365 days.";
                return RedirectToAction("BookingCompanies", "UserDashboard");
            }

            var emailData = _bookingManager.CreateContractRequest(
                vehicleId,
                loggedInUser,
                driverFullName,
                dateOfBirth,
                personalIdNumber,
                telephone,
                address,
                drivingLicenseNumber,
                passportNumber,
                placeOfIssue,
                dateOfIssue,
                notes ?? string.Empty,
                rentStartDate,
                rentLength
            );
            if (emailData == null)
            {
                TempData["BookingError"] = "Sorry, that vehicle is no longer available.";
                return RedirectToAction("BookingCompanies", "UserDashboard");
            }

            //the booking is already saved, so a failed email can't undo it
            await _notificationManager.SendRequestSentToClientAsync(emailData);
            await _notificationManager.SendNewRequestToCompanyAsync(emailData);

            return RedirectToAction("UserDashboard", "UserDashboard");
        }
    }
}