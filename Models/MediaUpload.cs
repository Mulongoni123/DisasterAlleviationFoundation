using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace DisasterAlleviationFoundation.Models
{


    public class MediaUpload
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MediaId { get; set; }

        public int? ProjectId { get; set; }
        public Disaster Disaster { get; set; }

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; }

        [StringLength(50)]
        public string FileType { get; set; }

        [Required]
        [StringLength(2000)]
        public string Url { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}