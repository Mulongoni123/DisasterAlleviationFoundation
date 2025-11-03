using System.Security.Cryptography;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterAlleviationFoundation.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Auth/Register
        public IActionResult Register()
        {
            return View();
        }

        //GET:/Auth/Login
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

                if (user == null || !VerifyPassword(model.Password, user.PasswordHash))
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    return View(model);
                }

                if (!user.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "Account is deactivated. Please contact administrator.");
                    return View(model);
                }

                user.LastLoginAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");

                TempData["SuccessMessage"] = $"Welcome back, {user.FirstName}!";

                // ROLE-BASED REDIRECTION
                return RedirectToRoleDashboard(user.Role);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Security: Ensure role is only Donor or Volunteer
                if (model.Role != "Donor" && model.Role != "Volunteer")
                {
                    model.Role = "Donor"; // Force to Donor if invalid role
                }


                // Check if email already exists
                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email address is already registered.");
                    return View(model);
                }


                string passwordHash = HashPassword(model.Password);

                var user = new User
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    PasswordHash = passwordHash,
                    Phone = model.Phone,
                    Address = model.Address,
                    Role = model.Role,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // If user registered as Volunteer, create Volunteer record
                if (model.Role == "Volunteer")
        {
            var volunteer = new Volunteer
            {
                UserId = user.Id,
                Skills = model.Skills,
                Availability = model.Availability,
                AdditionalNotes = model.AdditionalNotes,
                IsApproved = false, // Admin must approve
                RegisteredAt = DateTime.UtcNow
            };

            _context.Volunteers.Add(volunteer);
            await _context.SaveChangesAsync();
        }


                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");

                TempData["SuccessMessage"] = $"Registration successful! Welcome to Disaster Alleviation Foundation.";

                // ROLE-BASED REDIRECTION
                return RedirectToRoleDashboard(user.Role);
            }

            return View(model);
        }

        // Helper method for role-based redirection
        
        private IActionResult RedirectToRoleDashboard(string role)
        {
            return role switch
            {
                "Volunteer" => RedirectToAction("Dashboard", "Volunteer"),
                "Donor" => RedirectToAction("DonationDashboard", "Donation"), // Changed to Donation controller
                "Admin" => RedirectToAction("AdminDashboard", "Home"),
                _ => RedirectToAction("Index", "Home")
            };
        }
        // POST: /Auth/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Index", "Home");
        }

        // GET: /Auth/Logout (for GET requests)
        public IActionResult LogoutGet()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Index", "Home");
        }

        // Password hashing method
        private string HashPassword(string password)
        {
            // Generate a 128-bit salt
            byte[] salt = new byte[128 / 8];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            // Derive a 256-bit subkey (use HMACSHA256 with 100,000 iterations)
            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 100000,
                numBytesRequested: 256 / 8));

            // Combine salt and hash
            return $"{Convert.ToBase64String(salt)}.{hashed}";
        }

        // Password verification method
        private bool VerifyPassword(string password, string storedHash)
        {
            try
            {
                var parts = storedHash.Split('.', 2);
                if (parts.Length != 2) return false;

                var salt = Convert.FromBase64String(parts[0]);
                var expectedHash = parts[1];

                string actualHash = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                    password: password,
                    salt: salt,
                    prf: KeyDerivationPrf.HMACSHA256,
                    iterationCount: 100000,
                    numBytesRequested: 256 / 8));

                return actualHash == expectedHash;
            }
            catch
            {
                return false;
            }
        }

        // GET: /Auth/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: /Auth/Profile
        public async Task<IActionResult> Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }

            var userRole = HttpContext.Session.GetString("UserRole");

            // Add role-specific data to ViewBag
            if (userRole == "Donor")
            {
                var totalDonations = await _context.Donations
                    .Where(d => d.UserId == userId)
                    .CountAsync();
                var totalAmount = await _context.Donations
                    .Where(d => d.UserId == userId)
                    .SumAsync(d => d.Amount);

                ViewBag.TotalDonations = totalDonations;
                ViewBag.TotalAmount = totalAmount;
            }
            else if (userRole == "Volunteer")
            {
                var volunteerInfo = await _context.Volunteers
                    .FirstOrDefaultAsync(v => v.UserId == userId);
                ViewBag.VolunteerInfo = volunteerInfo;
            }
            // Admin doesn't need additional data for now

            return View(user);
        }
    }
}