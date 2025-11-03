using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DisasterAlleviationFoundation.Models
{
    public class Volunteer
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int VolunteerId { get; set; }
        public int UserId { get; set; }
        public User User { get; set; }

        public string Skills { get; set; }
        public string Availability { get; set; } // Weekdays, Weekends, Full-time
        public bool IsApproved { get; set; } = false;
        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;


        public ICollection<VolunteerAssignment> Assignments { get; set; }
        public string AdditionalNotes { get; internal set; }
    }

    public class VolunteerAssignment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AssignmentId { get; set; }
        public int VolunteerId { get; set; }
        public Volunteer Volunteer { get; set; }

        public int DisasterId { get; set; }
        public Disaster Disaster { get; set; }

        public string TaskDescription { get; set; }
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Assigned"; // Assigned, InProgress, Completed
        public DateTime CompletedAt { get; internal set; }
    }
}