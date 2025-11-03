using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DisasterAlleviationFoundation.Models
{
    
    public class AuditLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LogId { get; set; }

        public int? UserId { get; set; }
        public User User { get; set; }

        [Required]
        [StringLength(200)]
        public string Action { get; set; } // Created, Updated, Deleted, etc.

        [StringLength(200)]
        public string TableName { get; set; }

        [StringLength(200)]
        public string RecordId { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public string Details { get; set; } // JSON or detailed description
    }
}