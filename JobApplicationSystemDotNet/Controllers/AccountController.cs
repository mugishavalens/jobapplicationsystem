using System.Security.Claims;
using JobApplicationSystemDotNet.Data;
using JobApplicationSystemDotNet.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationSystemDotNet.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<User> _hasher = new PasswordHasher<User>();

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        // LOGIN: show the form
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // LOGIN: check email + password, then create the login cookie
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null ||
                _hasher.VerifyHashedPassword(user, user.Password, model.Password) == PasswordVerificationResult.Failed)
            {
                // Same message for both cases, so nobody can guess which emails exist
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            await SignInAsync(user);
            TempData["Success"] = $"Welcome back, {user.FullName}!";

            // Only redirect to local URLs (stops redirects to other websites)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToStart(user);
        }

        // Employers start on their dashboard, employees on the job board
        private IActionResult RedirectToStart(User user)
        {
            return user.Role == "Employer"
                ? RedirectToAction("Index", "Dashboard")
                : RedirectToAction("Index", "Home");
        }

        // REGISTER: show the form
        public IActionResult Register()
        {
            return View(new User());
        }

        // REGISTER: create a new user account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register([Bind("FullName,Email,Password,Role,Company")] User user)
        {
            if (await _context.Users.AnyAsync(u => u.Email == user.Email))
            {
                ModelState.AddModelError("Email", "An account with this email already exists.");
            }

            // Employers must give their company; employees don't have one
            if (user.Role == "Employer" && string.IsNullOrWhiteSpace(user.Company))
            {
                ModelState.AddModelError("Company", "Company name is required for employers.");
            }
            if (user.Role == "Employee")
            {
                user.Company = null;
            }

            if (!ModelState.IsValid) return View(user);

            // Never store the real password: store a hash of it
            user.Password = _hasher.HashPassword(user, user.Password);
            user.CreatedAt = DateTime.Now;

            try
            {
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Could not create the account. Please try again.");
                user.Password = string.Empty;
                return View(user);
            }

            await SignInAsync(user);
            TempData["Success"] = "Your account has been created.";
            return RedirectToStart(user);
        }

        // LOGOUT: delete the login cookie
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }

        // Shown when a logged-in user opens a page for the other role
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Puts the user's id, name and role into the login cookie (these are "claims")
        private async Task SignInAsync(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));
        }
    }
}
