using Microsoft.AspNetCore.Mvc;
using RentACarPortal.Data;
using RentACarPortal.Models;
using RentACarPortal.Services;
using System.Net.Mail;

namespace RentACarPortal.Controllers
{
    public class SignUpController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PasswordService _passwords;
        private readonly TokenService _tokens;
        private readonly NotificationManager _notifications;
        private readonly LinkBuilder _links;

        public SignUpController(AppDbContext context, PasswordService passwords,
                TokenService tokens, NotificationManager notifications, LinkBuilder links)
        {
            _context = context;
            _passwords = passwords;
            _tokens = tokens;
            _notifications = notifications;
            _links = links;
        }

        [HttpGet]
        public IActionResult SignUpForm()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ProcessSignUp(string username, string email, string password, bool isCompany)
        {
            //has to be just an address with nothing around it,
            //and 254 characters is the most an email can have
            if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || email.Length > 254)
            {
                ViewBag.ErrorMessage = "Please enter a valid email address.";
                return View("SignUpForm");
            }

            //lowercase, so Ana@mail.com and ana@mail.com count as the same account
            email = (email ?? "").Trim().ToLowerInvariant();

            var passwordError = PasswordRules.Validate(password);
            if (passwordError != null)
            {
                ViewBag.ErrorMessage = passwordError;
                return View("SignUpForm");
            }

            //locks the database for writing, so a second signup waits here until this one is finished
            using var transaction = _context.Database.BeginTransaction();

            //companies and clients are separate tables, so check both
            bool usernameTaken = _context.Companies.Any(c => c.Username == username) || _context.Clients.Any(cl => cl.Username == username);

            if (usernameTaken)
            {
                ViewBag.ErrorMessage = "That username is already taken.";
                return View("SignUpForm");
            }
            //same for the email
            bool emailTaken = _context.Companies.Any(c => c.Email == email) || _context.Clients.Any(cl => cl.Email == email);

            if (emailTaken)
            {
                ViewBag.ErrorMessage = "That email is already registered.";
                return View("SignUpForm");
            }

            var hash = _passwords.Hash(password);

            //the email gets the token, the database only gets its hash
            var token = _tokens.GenerateToken();
            var tokenHash = _tokens.Hash(token);
            var expiresAt = DateTime.UtcNow.AddHours(24);

            if (isCompany)
            {
                _context.Companies.Add(new Company(username, email, hash)
                {
                    VerificationTokenHash = tokenHash,
                    VerificationTokenExpiresAt = expiresAt
                });
            }
            else
            {
                _context.Clients.Add(new Client(username, email, hash)
                {
                    VerificationTokenHash = tokenHash,
                    VerificationTokenExpiresAt = expiresAt
                });
            }

            _context.SaveChanges();
            transaction.Commit(); //releases the lock before the slow email part

            var link = _links.WithToken("/Verification/VerifyEmail", token);
            await _notifications.SendVerificationEmailAsync(email, username, link);

            TempData["LoginInfo"] = "Account created. Check your email and click the link to verify before logging in.";
            return RedirectToAction("LoginForm", "Login");
        }
    }
}
