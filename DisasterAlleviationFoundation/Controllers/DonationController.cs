using System.ComponentModel.DataAnnotations;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterAlleviationFoundation.Controllers
{
    public class DonationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DonationController(Services.DonationService donationService, ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create()
        {
            // Get active disasters for dropdown (optional)
            var activeDisasters = _context.Disasters
                .Where(d => d.Status == "Verified")
                .ToList();

            ViewBag.ActiveDisasters = activeDisasters;
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DonationModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                {
                    return RedirectToAction("Login", "Auth");
                }

                // Additional validation based on donation type
                if (model.DonationType == "Money")
                {
                    if (!model.Amount.HasValue || model.Amount <= 0)
                    {
                        ModelState.AddModelError("Amount", "Please enter a valid amount for monetary donations.");
                        return View(model);
                    }
                }
                else
                {
                    // For goods donations, require quantity
                    if (!model.Quantity.HasValue || model.Quantity <= 0)
                    {
                        ModelState.AddModelError("Quantity", "Please enter a valid quantity for goods donations.");
                        return View(model);
                    }
                }

                var donation = new Donation
                {
                    UserId = userId.Value,
                    DonationType = model.DonationType,
                    Category = model.Category,
                    Description = model.Description,
                    PreferredLocation = model.PreferredLocation,
                    SpecialInstructions = model.SpecialInstructions,
                    IsAnonymous = model.IsAnonymous,
                    DonatedAt = DateTime.UtcNow,
                    Status = "Pending",
                    PaymentReference = null // Default to null
                };

                // Set amount or quantity based on donation type
                if (model.DonationType == "Money")
                {
                    donation.Amount = model.Amount ?? 0;
                    donation.PaymentReference = GeneratePaymentReference(); // Only generate for money
                }
                else
                {
                    donation.Amount = 0; // Goods donations don't have monetary value
                    donation.Quantity = model.Quantity;
                    donation.Unit = model.Unit;
                    // PaymentReference remains null for goods donations
                }

                _context.Donations.Add(donation);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Thank you for your donation! We will process it shortly.";
                return RedirectToAction("ThankYou", new { id = donation.DonationId });
            }

            // Reload disasters if validation fails
            var activeDisasters = _context.Disasters
                .Where(d => d.Status == "Verified")
                .ToList();
            ViewBag.ActiveDisasters = activeDisasters;

            return View(model);
        }

        private string GeneratePaymentReference()
        {
            return $"DON-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        // GET: Donation/ThankYou/5
        public IActionResult ThankYou(int id)
        {
            var donation = _context.Donations
                .Include(d => d.User)
                .FirstOrDefault(d => d.DonationId == id);

            if (donation == null)
            {
                return NotFound();
            }

            return View(donation);
        }

        // GET: Donation/History (User's donation history)
        public async Task<IActionResult> History()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var donations = await _context.Donations
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            return View(donations);
        }

        // ADMIN: View all donations
        public async Task<IActionResult> Manage()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("Index", "Home");
            }

            var donations = await _context.Donations
                .Include(d => d.User)
                .Include(d => d.Disaster)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            return View(donations);
        }

        // ADMIN: Update donation status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int donationId, string status)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("History");
            }

            var donation = await _context.Donations.FindAsync(donationId);
            if (donation == null)
            {
                return NotFound();
            }

            donation.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Donation status updated to {status}.";
            return RedirectToAction("Manage");
        }

       
        // GET: Donation/DonationDashboard
        [HttpGet]
        public async Task<IActionResult> DonationDashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Role != "Donor")
            {
                return RedirectToAction("AccessDenied", "Auth");
            }

            var donationStats = new DonationDashboardViewModel
            {
                User = user,
                TotalDonations = await _context.Donations
                    .Where(d => d.UserId == userId)
                    .CountAsync(),
                TotalAmount = await _context.Donations
                    .Where(d => d.UserId == userId)
                    .SumAsync(d => d.Amount),
                RecentDonations = await _context.Donations
                    .Where(d => d.UserId == userId)
                    .OrderByDescending(d => d.DonatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentDisasters = await _context.Disasters
                    .Where(d => d.Status == "Verified")
                    .OrderByDescending(d => d.ReportedAt)
                    .Take(3)
                    .ToListAsync()
            };

            return View(donationStats);
        }
    }
}