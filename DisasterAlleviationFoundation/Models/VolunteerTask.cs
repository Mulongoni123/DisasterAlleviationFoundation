namespace DisasterAlleviationFoundation.Models
{
    public class VolunteerTask
    {
        public int VolunteerTaskId { get; set; }
        public int VolunteerId { get; set; }
        public Volunteer Volunteer { get; set; }
        public int DisasterId { get; set; }
        public Disaster Disaster { get; set; }
        public string TaskType { get; set; }
        public string TaskDescription { get; set; }
        public string Urgency { get; set; }
        public string Status { get; set; } // Assigned, In Progress, Completed, Cancelled
        public DateTime AssignedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int AssignedBy { get; set; } // Admin user ID
        public string Notes { get; set; }
        
    }
}