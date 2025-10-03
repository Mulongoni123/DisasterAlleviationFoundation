using System.Linq;
using System.Threading.Tasks;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;



namespace DisasterAlleviationFoundation.Controllers
{

    public class VolunteerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VolunteerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Volunteer/Register
        [HttpGet]
        public IActionResult Register()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            // Check if user is already registered as volunteer
            var existingVolunteer = _context.Volunteers.FirstOrDefault(v => v.UserId == userId);
            if (existingVolunteer != null)
            {
                TempData["Message"] = "You are already registered as a volunteer!";
                return RedirectToAction("Dashboard");
            }

            return View();
        }

        // POST: Volunteer/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(VolunteerRegistrationModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                {
                    return RedirectToAction("Login", "Auth");
                }

                var volunteer = new Volunteer
                {
                    UserId = userId.Value,
                    Skills = model.Skills,
                    Availability = model.Availability,
                    IsApproved = false, // Admin must approve volunteers
                    RegisteredAt = DateTime.UtcNow
                };

                _context.Volunteers.Add(volunteer);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Volunteer registration submitted successfully! Awaiting admin approval.";
                return RedirectToAction("Dashboard");
            }

            return View(model);
        }

        // GET: Volunteer/Dashboard
        [HttpGet]
        public IActionResult Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var volunteer = _context.Volunteers
                .Include(v => v.User)
                .FirstOrDefault(v => v.UserId == userId);

            if (volunteer == null)
            {
                return RedirectToAction("Register");
            }

            var assignments = _context.VolunteerAssignments
                .Include(a => a.Disaster)
                .Where(a => a.VolunteerId == volunteer.VolunteerId)
                .OrderByDescending(a => a.AssignedAt)
                .ToList();

            var availableDisasters = _context.Disasters
                .Where(d => d.Status == "Verified") // Only show verified disasters
                .ToList();

            var viewModel = new VolunteerDashboardViewModel
            {
                Volunteer = volunteer,
                Assignments = assignments,
                AvailableDisasters = availableDisasters
            };

            return View(viewModel);
        }

        // GET: Volunteer/AvailableTasks
        [HttpGet]
        public async Task<IActionResult> AvailableTasks()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var volunteer = await _context.Volunteers
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (volunteer == null || !volunteer.IsApproved)
            {
                TempData["ErrorMessage"] = "You need to be an approved volunteer to view available tasks.";
                return RedirectToAction("Dashboard", "Volunteer");
            }

            // Get active disasters that don't have tasks assigned to this volunteer
            var availableDisasters = await _context.Disasters
                .Where(d => (d.Status == "Active" || d.Status == "Verified") &&
                           !_context.VolunteerTasks.Any(t => t.DisasterId == d.DisasterId && t.VolunteerId == volunteer.VolunteerId))
                .OrderByDescending(d => d.StartDate)
                .ToListAsync();

            var availableTasks = availableDisasters.Select(d => new AvailableTaskViewModel
            {
                DisasterId = d.DisasterId,
                Title = d.Title,
                Location = d.Location,
                Description = d.Description,
                UrgencyLevel = GetUrgencyLevel(d),
                SkillsRequired = GetSkillsRequired(d)
            }).ToList();

            return View(availableTasks);
        }

        // Add these helper methods to your VolunteerController class
        private string GetUrgencyLevel(Disaster disaster)
        {
            // Add your logic to determine urgency level based on disaster properties
            // Example logic - adjust based on your actual Disaster model properties:

            if (disaster.StartDate <= DateTime.Now.AddDays(1))
                return "High";
            else if (disaster.StartDate <= DateTime.Now.AddDays(3))
                return "Medium";
            else
                return "Low";

            // Or if your Disaster model already has an UrgencyLevel property:
            // return disaster.UrgencyLevel ?? "Medium";
        }

        private string GetSkillsRequired(Disaster disaster)
        {
            // Add your logic to determine required skills based on disaster properties
            // Example logic - adjust based on your actual Disaster model properties:

            if (disaster.Title?.ToLower().Contains("medical") == true)
                return "Medical, First Aid";
            else if (disaster.Title?.ToLower().Contains("fire") == true)
                return "Fire Safety, Rescue";
            else
                return "General Assistance";

            // Or if your Disaster model already has a SkillsRequired property:
            // return disaster.RequiredSkills ?? "General Assistance";
        }
        // POST: Volunteer/ApplyForTask
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyForTask(int disasterId, string preferredRole)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var volunteer = _context.Volunteers.FirstOrDefault(v => v.UserId == userId);
            if (volunteer == null || !volunteer.IsApproved)
            {
                TempData["ErrorMessage"] = "You need to be an approved volunteer to apply for tasks.";
                return RedirectToAction("Dashboard");
            }

            // Check if already applied
            var existingAssignment = _context.VolunteerAssignments
                .FirstOrDefault(a => a.VolunteerId == volunteer.VolunteerId && a.DisasterId == disasterId);

            if (existingAssignment != null)
            {
                TempData["ErrorMessage"] = "You have already applied for this task.";
                return RedirectToAction("AvailableTasks");
            }

            var assignment = new VolunteerAssignment
            {
                VolunteerId = volunteer.VolunteerId,
                DisasterId = disasterId,
                TaskDescription = $"Volunteer application for {preferredRole}",
                Status = "Applied", // Applied, Assigned, InProgress, Completed
                AssignedAt = DateTime.UtcNow
            };

            _context.VolunteerAssignments.Add(assignment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Successfully applied for the task! Awaiting admin assignment.";
            return RedirectToAction("Dashboard");
        }

        // POST: Volunteer/UpdateAssignmentStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAssignmentStatus(int assignmentId, string status)
        {
            var assignment = await _context.VolunteerAssignments
                .Include(a => a.Volunteer)
                .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);

            if (assignment == null)
            {
                TempData["ErrorMessage"] = "Assignment not found.";
                return RedirectToAction("Dashboard");
            }

            // Verify the volunteer owns this assignment
            var userId = HttpContext.Session.GetInt32("UserId");
            if (assignment.Volunteer.UserId != userId)
            {
                TempData["ErrorMessage"] = "Unauthorized access.";
                return RedirectToAction("Dashboard");
            }

            assignment.Status = status;
            if (status == "Completed")
            {
                assignment.CompletedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Assignment status updated to {status}.";
            return RedirectToAction("Dashboard");
        }

        // ADMIN ONLY: Volunteer Management
        [HttpGet]
        public IActionResult ManageVolunteers()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("Index", "Home");
            }

            var volunteers = _context.Volunteers
                .Include(v => v.User)
                .Include(v => v.Assignments)
                .ThenInclude(a => a.Disaster)
                .ToList();

            return View(volunteers);
        }

        // ADMIN: Approve/Reject Volunteer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveVolunteer(int volunteerId, bool approve)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("Index", "Home");
            }

            var volunteer = await _context.Volunteers
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.VolunteerId == volunteerId);

            if (volunteer == null)
            {
                TempData["ErrorMessage"] = "Volunteer not found.";
                return RedirectToAction("ManageVolunteers");
            }

            volunteer.IsApproved = approve;
            await _context.SaveChangesAsync();

            var action = approve ? "approved" : "rejected";
            TempData["SuccessMessage"] = $"Volunteer {volunteer.User.FirstName} {volunteer.User.LastName} has been {action}.";
            return RedirectToAction("ManageVolunteers");
        }

        // ADMIN: Assign Volunteer to Task
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignVolunteer(int volunteerId, int disasterId, string taskDescription)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Admin access required.";
                return RedirectToAction("Index", "Home");
            }

            var assignment = new VolunteerAssignment
            {
                VolunteerId = volunteerId,
                DisasterId = disasterId,
                TaskDescription = taskDescription,
                Status = "Assigned",
                AssignedAt = DateTime.UtcNow
            };

            _context.VolunteerAssignments.Add(assignment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Volunteer assigned successfully.";
            return RedirectToAction("ManageVolunteers");
        }

        // POST: Volunteer/VolunteerForTask
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VolunteerForTask(int disasterId, string taskType)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return Json(new { success = false, message = "Please log in first." });
            }

            var volunteer = await _context.Volunteers.FirstOrDefaultAsync(v => v.UserId == userId && v.IsApproved);
            if (volunteer == null)
            {
                return Json(new { success = false, message = "You need to be an approved volunteer." });
            }

            // Create task assignment
            var task = new VolunteerTask
            {
                VolunteerId = volunteer.VolunteerId,
                DisasterId = disasterId,
                TaskType = taskType,
                Status = "Assigned",
                AssignedAt = DateTime.UtcNow
            };

            _context.VolunteerTasks.Add(task);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"You have successfully volunteered for {taskType} task!" });
        }

        // GET: Volunteer/GetActiveDisasters
        [HttpGet]
        public async Task<IActionResult> GetActiveDisasters()
        {
            var disasters = await _context.Disasters
                .Where(d => d.EndDate == null || d.EndDate > DateTime.Now)
                .Select(d => new { disasterId = d.DisasterId, title = d.Title })
                .ToListAsync();

            return Json(disasters);
        }
        // POST: Volunteer/AssignTask
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTask(int volunteerId, int disasterId, string taskType, string taskDescription, string urgency, string notes)
        {

            try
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

                var task = new VolunteerTask
                {
                    VolunteerId = volunteerId,
                    DisasterId = disasterId,
                    TaskType = taskType,
                    TaskDescription = taskDescription,
                    Urgency = urgency,
                    Status = "Assigned",
                    AssignedAt = DateTime.UtcNow,
                    AssignedBy = HttpContext.Session.GetInt32("UserId") ?? 0,
                    Notes = notes ?? "No additional notes" // Use provided notes or default
                };

                _context.VolunteerTasks.Add(task);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Task '{taskType}' assigned to {volunteer.User.FirstName} successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }

        }
        // GET: Volunteer/MyTasks
        [HttpGet]
        public async Task<IActionResult> MyTasks()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            // Get the volunteer
            var volunteer = await _context.Volunteers
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (volunteer == null || !volunteer.IsApproved)
            {
                TempData["ErrorMessage"] = "You need to be an approved volunteer to view tasks.";
                return RedirectToAction("Dashboard", "Volunteer");
            }

            // Get tasks assigned to this volunteer
            var tasks = await _context.VolunteerTasks
                .Include(t => t.Disaster)
                .Include(t => t.Volunteer)
                .Where(t => t.VolunteerId == volunteer.VolunteerId)
                .OrderByDescending(t => t.AssignedAt)
                .ToListAsync();

            return View(tasks);
        }
        // POST: Volunteer/UpdateTaskStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTaskStatus(int taskId, string status)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                {
                    return Json(new { success = false, message = "Please log in first." });
                }

                var task = await _context.VolunteerTasks
                    .Include(t => t.Volunteer)
                    .FirstOrDefaultAsync(t => t.VolunteerTaskId == taskId);

                if (task == null)
                {
                    return Json(new { success = false, message = "Task not found." });
                }

                // Check if the task belongs to the current user
                if (task.Volunteer.UserId != userId)
                {
                    return Json(new { success = false, message = "You can only update your own tasks." });
                }

                task.Status = status;
                if (status == "Completed")
                {
                    task.CompletedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Task status updated to {status} successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }

        }

    }
}


