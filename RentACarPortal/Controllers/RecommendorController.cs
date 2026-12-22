using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Data;
using RentACarPortal.Models;
using RentACarPortal.Services;

namespace RentACarPortal.Controllers
{
    [Authorize(Roles = "Client")]

    public class RecommendorController : Controller
    {
        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendations;

        public RecommendorController(AppDbContext context, RecommendationService recommendations)
        {
            _context = context;
            _recommendations = recommendations;
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.Username = User.Identity!.Name!;
            ViewBag.Companies = _context.Companies.Select(c => c.Username).ToList();
            return View("Recommendor");
        }

        [HttpPost]
        public IActionResult GetRecommendation(VehicleRecommendation input)
        {
            //nonsense values would give nonsense results, so stop here
            if (string.IsNullOrWhiteSpace(input.rentalFirm) ||
                input.passengerCount < 1 ||
                input.tripDuration < 1 || input.tripDuration > 365 ||
                input.distance < 0 || input.budget < 0 || input.highwayCosts < 0)
            {
                TempData["RecommendError"] = "Please check the trip details and try again.";
                return RedirectToAction("Index");
            }

            ViewBag.Username = User.Identity!.Name!;
            var results = _recommendations.Recommend(input);
            return View("Recommendations", results);
        }
    }
}