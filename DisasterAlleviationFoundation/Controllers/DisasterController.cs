using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterAlleviationFoundation.Controllers
{
    public class DisasterController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DisasterController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Disaster/Report
        [HttpGet]
        public IActionResult Report()
        {
            return View();
        }

        // POST: Disaster/Report
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Report(DisasterReportModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var userId = HttpContext.Session.GetInt32("UserId");
                    if (userId == null)
                    {
                        return RedirectToAction("Login", "Auth");
                    }

                    var disaster = new Disaster
                    {
                        Title = model.Title,
                        Description = model.Description,
                        Location = model.Location,
                        DisasterType = model.DisasterType,
                        SeverityLevel = model.SeverityLevel,
                        PeopleAffected = model.PeopleAffected,
                        RequiredAidTypes = model.RequiredAidTypes,
                        UrgentNeeds = model.UrgentNeeds,
                        ContactInfo = model.ContactInfo,
                        AdditionalInfo = model.AdditionalInfo,
                        ReportedByUserId = userId.Value, // Correct property name
                        Status = "Reported", // Matches your model default
                        ReportedAt = DateTime.UtcNow, // Your model has this
                        StartDate = DateTime.UtcNow // Also set StartDate
                    };

                    _context.Disasters.Add(disaster);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Disaster report submitted successfully! Our team will review it shortly.";
                    return RedirectToAction("Index", "Home");
                }
                catch (Exception ex)
                {
                    // Log the error
                    ModelState.AddModelError("", "An error occurred while submitting the report. Please try again.");
                    Console.WriteLine($"Error submitting disaster report: {ex.Message}");
                }
            }

            return View(model);
        }

        // GET: Disaster/Index (View all disasters)
        public async Task<IActionResult> Index()
        {
            var disasters = await _context.Disasters
                .Include(d => d.ReportedBy) // Correct navigation property name
                .OrderByDescending(d => d.ReportedAt) // Use ReportedAt from your model
                .ToListAsync();

            return View(disasters);
        }

        // GET: Disaster/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var disaster = await _context.Disasters
                .Include(d => d.ReportedBy) // Correct navigation property name
                .FirstOrDefaultAsync(d => d.DisasterId == id);

            if (disaster == null)
            {
                return NotFound();
            }

            return View(disaster);
        }

        // ADMIN: Update disaster status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int disasterId, string status)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("Index");
            }

            var disaster = await _context.Disasters.FindAsync(disasterId);
            if (disaster == null)
            {
                return NotFound();
            }

            disaster.Status = status;

            // If resolving the disaster, set an end date
            if (status == "Resolved" || status == "Verified")
            {
                disaster.EndDate = DateTime.UtcNow;
            }

            // If activating/verifying, ensure StartDate is set
            if ((status == "Verified" || status == "Active") && disaster.StartDate == null)
            {
                disaster.StartDate = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Disaster status updated to {status}.";
            return RedirectToAction("Index");
        }

        // AJAX version for status updates (for your JavaScript calls)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatusAjax(int disasterId, string status)
        {
            try
            {
                var userRole = HttpContext.Session.GetString("UserRole");
                if (userRole != "Admin")
                {
                    return Json(new { success = false, message = "Admin access required." });
                }

                var disaster = await _context.Disasters.FindAsync(disasterId);
                if (disaster == null)
                {
                    return Json(new { success = false, message = "Disaster not found." });
                }

                disaster.Status = status;

                if (status == "Resolved" || status == "Verified")
                {
                    disaster.EndDate = DateTime.UtcNow;
                }

                if ((status == "Verified" || status == "Active") && disaster.StartDate == null)
                {
                    disaster.StartDate = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"Disaster '{disaster.Title}' has been {status.ToLower()}."
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
    }
}
