using System.Diagnostics;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterAlleviationFoundation.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }


        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        [HttpGet]
        public async Task<IActionResult> AdminDashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null || userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("Login", "Auth");
            }

            var adminUser = await _context.Users.FindAsync(userId);
            if (adminUser == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Auth");
            }

            // Get all statistics
            var totalUsers = await _context.Users.CountAsync();
            var totalDonors = await _context.Users.CountAsync(u => u.Role == "Donor");
            var totalVolunteers = await _context.Users.CountAsync(u => u.Role == "Volunteer");
            var totalAdmins = await _context.Users.CountAsync(u => u.Role == "Admin");

            var totalDonations = await _context.Donations.CountAsync();
            var totalDonationAmount = await _context.Donations.SumAsync(d => d.Amount);
            var totalDisasters = await _context.Disasters.CountAsync();

            var pendingDonations = await _context.Donations.CountAsync(d => d.Status == "Pending");
            var pendingVolunteers = await _context.Volunteers.CountAsync(v => !v.IsApproved);

            // Get recent data
            var recentUsers = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .ToListAsync();

            var recentDonations = await _context.Donations
                .Include(d => d.User)
                .OrderByDescending(d => d.DonatedAt)
                .Take(5)
                .ToListAsync();

            var recentDisasters = await _context.Disasters
                .Include(d => d.ReportedBy)
                .OrderByDescending(d => d.ReportedAt)
                .Take(5)
                .ToListAsync();

            var pendingVolunteerApplications = await _context.Volunteers
                .Include(v => v.User)
                .Where(v => !v.IsApproved)
                .OrderBy(v => v.RegisteredAt)
                .Take(10)
                .ToListAsync();

            var viewModel = new AdminDashboardViewModel
            {
                AdminUser = adminUser,
                TotalUsers = totalUsers,
                TotalDonors = totalDonors,
                TotalVolunteers = totalVolunteers,
                TotalAdmins = totalAdmins,
                TotalDonations = totalDonations,
                TotalDonationAmount = totalDonationAmount,
                TotalDisasters = totalDisasters,
                PendingDonations = pendingDonations,
                PendingVolunteers = pendingVolunteers,
                RecentUsers = recentUsers,
                RecentDonations = recentDonations,
                RecentDisasters = recentDisasters,
                PendingVolunteerApplications = pendingVolunteerApplications
            };

            return View(viewModel);
        }

        // POST: /Home/ApproveVolunteer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveVolunteer(int volunteerId)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Admin access required." });
            }

            var volunteer = await _context.Volunteers
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.VolunteerId == volunteerId);

            if (volunteer == null)
            {
                return Json(new { success = false, message = "Volunteer not found." });
            }

            volunteer.IsApproved = true;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Volunteer {volunteer.User.FirstName} {volunteer.User.LastName} approved successfully." });
        }

        // POST: /Home/UpdateDonationStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDonationStatus(int donationId, string status)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Admin access required." });
            }

            var donation = await _context.Donations.FindAsync(donationId);
            if (donation == null)
            {
                return Json(new { success = false, message = "Donation not found." });
            }

            donation.Status = status;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Donation status updated to {status}." });
        }

        // POST: /Home/UpdateUserStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserStatus(UserManagementModel model)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Admin access required." });
            }

            var user = await _context.Users.FindAsync(model.UserId);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found." });
            }

            user.Role = model.Role;
            user.IsActive = model.IsActive;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "User updated successfully." });
        }

        // POST: /Home/RejectVolunteer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectVolunteer(int volunteerId)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Admin access required." });
            }

            var volunteer = await _context.Volunteers
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.VolunteerId == volunteerId);

            if (volunteer == null)
            {
                return Json(new { success = false, message = "Volunteer not found." });
            }

            // Remove the volunteer record (reject the application)
            _context.Volunteers.Remove(volunteer);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Volunteer application for {volunteer.User.FirstName} {volunteer.User.LastName} has been rejected and removed." });
        }
    }
}

