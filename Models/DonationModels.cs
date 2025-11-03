namespace DisasterAlleviationFoundation.Models
{
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    public class DonationModel
    {
        [Required(ErrorMessage = "Please select donation type")]
        [Display(Name = "Donation Type")]
        public string DonationType { get; set; } // Money, Food, Clothing, Medical, Shelter, Other

        [Display(Name = "Amount (R)")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Please enter a valid amount greater than 0")]
        public decimal? Amount { get; set; }

        [Required(ErrorMessage = "Please select category")]
        [Display(Name = "Category")]
        public string Category { get; set; } // Emergency Relief, Food Security, Medical Aid, Shelter Support, Clothing, Hygiene Kits

        [Required(ErrorMessage = "Please describe your donation")]
        [Display(Name = "Description")]
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        [Display(Name = "Quantity")]
        [Range(1, int.MaxValue, ErrorMessage = "Please enter a valid quantity")]
        public int? Quantity { get; set; }

        [Display(Name = "Unit of Measurement")]
        [StringLength(50, ErrorMessage = "Unit cannot exceed 50 characters")]
        public string Unit { get; set; } // kg, pieces, boxes, liters, packs, sets

        [Display(Name = "Preferred Distribution Location")]
        [StringLength(300, ErrorMessage = "Location cannot exceed 300 characters")]
        public string PreferredLocation { get; set; }

        [Display(Name = "Special Instructions")]
        [DataType(DataType.MultilineText)]
        public string SpecialInstructions { get; set; }

        [Display(Name = "Anonymous Donation")]
        public bool IsAnonymous { get; set; } = false;
    }

    public class Donation
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DonationId { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        [Required]
        [StringLength(100)]
        public string DonationType { get; set; } // Money, Food, Clothing, Medical, Shelter, Other

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(100)]
        public string Category { get; set; } // Emergency Relief, Food Security, Medical Aid, Shelter Support, Clothing, Hygiene Kits

        [Required]
        [StringLength(500)]
        public string Description { get; set; }

        public int? Quantity { get; set; }

        [StringLength(50)]
        public string Unit { get; set; }

        [StringLength(300)]
        public string PreferredLocation { get; set; }

        public string SpecialInstructions { get; set; }
        public bool IsAnonymous { get; set; } = false;

        public DateTime DonatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, Received, In Transit, Distributed

        [StringLength(200)]  // Remove [Required] attribute to allow NULL
        public string? PaymentReference { get; set; } // For monetary donations only

        public int? DisasterId { get; set; }
        public Disaster Disaster { get; set; } // Optional: Link to specific disaster

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}