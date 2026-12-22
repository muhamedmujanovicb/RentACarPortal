using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Data;
using RentACarPortal.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace RentACarPortal.Controllers
{
    public class LoginController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PasswordService _passwords;

        public LoginController(AppDbContext context, PasswordService passwords)
        {
            _context = context;
            _passwords = passwords;
        }

        [HttpGet]
        public IActionResult LoginForm()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ProcessLogin(string username, string password)
        {
            var matchingCompany = _context.Companies.FirstOrDefault(c => c.Username == username);

            //one login form for both, so try the companies first
            if (matchingCompany != null && _passwords.Verify(matchingCompany.Password, password))
            {
                //only said after a correct password, so it doesn't give away which accounts exist
                if (!matchingCompany.IsEmailVerified)
                {
                    ViewBag.ErrorMessage = "Please verify your email before logging in. Check your inbox for the verification link.";
                    return View("LoginForm");
                }

                await SignInUser(matchingCompany.Id, matchingCompany.Username, "Company");
                return RedirectToAction("Dashboard", "Dashboard");
            }

            //not a company, so try the clients
            var matchingClient = _context.Clients.FirstOrDefault(cl => cl.Username == username);
            if (matchingClient != null && _passwords.Verify(matchingClient.Password, password))
            {
                if (!matchingClient.IsEmailVerified)
                {
                    ViewBag.ErrorMessage = "Please verify your email before logging in. Check your inbox for the verification link.";
                    return View("LoginForm");
                }

                await SignInUser(matchingClient.Id, matchingClient.Username, "Client");
                return RedirectToAction("UserDashboard", "UserDashboard");
            }

            //doesn't say which one was wrong, on purpose
            ViewBag.ErrorMessage = "Invalid username or password";
            return View("LoginForm");
        }

        //puts the id, name and role into the cookie, so every page knows who's logged in
        private async Task SignInUser(int id, string username, string role)
        {
            var claims = new List<Claim>
      {
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Name, username),
        new Claim(ClaimTypes.Role, role)
      };
            //the cookie is encrypted, so nobody can give themselves another role
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("LoginForm");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
