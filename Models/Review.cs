using System.ComponentModel.DataAnnotations;

namespace TradeVerse.Models
{
    public class Review
    {
        public int Id { get; set; }
        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
        [Required]
        public string ImporterId { get; set; }
        public virtual ApplicationUser Importer { get; set; }
        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }
        [StringLength(500)]
        public string? Comment { get; set; }
        public DateTime ReviewDate { get; set; }
    }
}
