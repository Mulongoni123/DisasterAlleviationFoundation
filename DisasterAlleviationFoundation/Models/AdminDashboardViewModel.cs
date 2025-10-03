using System.ComponentModel.DataAnnotations;

namespace DisasterAlleviationFoundation.Models
{
    public class AdminDashboardViewModel
    {
        public User AdminUser { get; set; }
        public int TotalUsers { get; set; }
        public int TotalDonors { get; set; }
        public int TotalVolunteers { get; set; }
        public int TotalAdmins { get; set; }
        public int TotalDonations { get; set; }
        public decimal TotalDonationAmount { get; set; }
        public int TotalDisasters { get; set; }
        public int PendingDonations { get; set; }
        public int PendingVolunteers { get; set; }
        public List<User> RecentUsers { get; set; }
        public List<Donation> RecentDonations { get; set; }
        public List<Disaster> RecentDisasters { get; set; }
        public List<Volunteer> PendingVolunteerApplications { get; set; }
    }

    public class UserManagementModel
    {
        public int UserId { get; set; }

        [Required]
        [Display(Name = "Role")]
        public string Role { get; set; }

        [Display(Name = "Active Status")]
        public bool IsActive { get; set; }
    }
}