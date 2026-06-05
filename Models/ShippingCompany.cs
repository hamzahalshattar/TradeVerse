// File: Models/ShippingCompany.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    public class ShippingCompany
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CompanyName { get; set; }

        public string? LogoUrl { get; set; }

        // صحيح: الحقل اختياري (لا يوجد [Required])
        public string? ServicesDescription { get; set; }

        [Required]
        public string CoveredRegions { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        public bool IsApproved { get; set; } = false;
    }
}
