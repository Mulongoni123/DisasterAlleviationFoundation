using System.ComponentModel.DataAnnotations;

using System.ComponentModel.DataAnnotations.Schema;


namespace DisasterAlleviationFoundation.Models
{


    public class Resource
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ResourceId { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; }

        [StringLength(100)]
        public string Category { get; set; }

        public int QuantityAvailable { get; set; }

        [StringLength(50)]
        public string Unit { get; set; }

        public string Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }

    public class ResourceAllocation
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AllocationId { get; set; }

        public int ProjectId { get; set; }
        public Disaster Disaster { get; set; }

        public int ResourceId { get; set; }
        public Resource Resource { get; set; }

        public int AllocatedQuantity { get; set; }
        public int AllocatedByUserId { get; set; }
        public User AllocatedBy { get; set; }

        public DateTime AllocatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(50)]
        public string Status { get; set; } = "Allocated";
    }
}