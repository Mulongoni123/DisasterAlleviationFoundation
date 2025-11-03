using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace DisasterAlleviationFoundation.Models
{


    public class DisasterReportModel
    {
        [Required(ErrorMessage = "Disaster title is required")]
        [Display(Name = "Disaster Title")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Description is required")]
        [Display(Name = "Disaster Description")]
        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Location is required")]
        [Display(Name = "Location")]
        [StringLength(300, ErrorMessage = "Location cannot exceed 300 characters")]
        public string Location { get; set; }

        [Display(Name = "Disaster Type")]
        [Required(ErrorMessage = "Please select disaster type")]
        public string DisasterType { get; set; } // Flood, Earthquake, Fire, Storm, etc.

        [Display(Name = "Severity Level")]
        [Required(ErrorMessage = "Please select severity level")]
        public string SeverityLevel { get; set; } // Low, Medium, High, Critical

        [Display(Name = "Number of People Affected (estimated)")]
        [Range(0, int.MaxValue, ErrorMessage = "Please enter a valid number")]
        public int? PeopleAffected { get; set; }

        [Display(Name = "Urgent Needs")]
        public string UrgentNeeds { get; set; } // Food, Shelter, Medical, etc.

        [Display(Name = "Contact Information for Verification")]
        [StringLength(200, ErrorMessage = "Contact info cannot exceed 200 characters")]
        public string ContactInfo { get; set; }

        [Display(Name = "Additional Information")]
        [DataType(DataType.MultilineText)]
        public string AdditionalInfo { get; set; }

        [Required]
        [Display(Name = "Required Aid Types")]
        public string RequiredAidTypes { get; set; }
    }

    public class Disaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DisasterId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        [Required]
        [StringLength(1000)]
        public string Description { get; set; }

        [Required]
        [StringLength(300)]
        public string Location { get; set; }

        [StringLength(100)]
        public string DisasterType { get; set; } // Flood, Earthquake, Fire, Storm

        [StringLength(50)]
        public string SeverityLevel { get; set; } // Low, Medium, High, Critical

        public int? PeopleAffected { get; set; }
        public string UrgentNeeds { get; set; }
        public string ContactInfo { get; set; }
        public string AdditionalInfo { get; set; }

        public DateTime ReportedAt { get; set; } = DateTime.UtcNow;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Reported"; // Reported, Under Review, Verified, Resolved

        public int ReportedByUserId { get; set; }
        public User ReportedBy { get; set; }


        public string RequiredAidTypes { get; set; }
        public ICollection<VolunteerAssignment> VolunteerAssignments { get; set; }
        public ICollection<ResourceAllocation> ResourceAllocations { get; set; }
    }
}