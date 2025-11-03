using System.ComponentModel.DataAnnotations;

namespace DisasterAlleviationFoundation.Models
{
    public class VolunteerRegistrationModel
    {
        [Required(ErrorMessage = "Please describe your skills")]
        [Display(Name = "Skills & Qualifications")]
        public string Skills { get; set; }

        [Required(ErrorMessage = "Please specify your availability")]
        [Display(Name = "Availability")]
        public string Availability { get; set; } // "Weekdays", "Weekends", "Full-time", "Part-time"

        [Display(Name = "Additional Notes")]
        public string AdditionalNotes { get; set; }
    }

    public class VolunteerDashboardViewModel
    {
        public Volunteer Volunteer { get; set; }
        public List<VolunteerAssignment> Assignments { get; set; }
        public List<Disaster> AvailableDisasters { get; set; }
    }

    public class AvailableTaskViewModel
    {
        public int DisasterId { get; set; }
        public string Title { get; set; }
        public string Location { get; set; }
        public string Description { get; set; }
        public string UrgencyLevel { get; set; }
        public string SkillsRequired { get; set; }
    }
}