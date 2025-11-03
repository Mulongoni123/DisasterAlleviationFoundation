using System.ComponentModel.DataAnnotations;
  using System.ComponentModel.DataAnnotations.Schema;


namespace DisasterAlleviationFoundation.Models
{



    public class Location
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LocationId { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; }


        [Column(TypeName = "decimal(9,6)")] // Precision for latitude (-90 to 90)
        public decimal? Latitude { get; set; }

        [Column(TypeName = "decimal(9,6)")] // Precision for longitude (-180 to 180)
        public decimal? Longitude { get; set; }

        public string Address { get; set; }
        public string Province { get; set; }
        public string City { get; set; }
    }
}