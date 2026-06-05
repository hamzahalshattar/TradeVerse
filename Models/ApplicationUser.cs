using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace TradeVerse.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        public string FirstName { get; set; }

        [Required]
        public string LastName { get; set; }

        [Required]
        public string UserType { get; set; }

        // ==================================================
        // ===          *** الإضافة الجديدة هنا ***         ===
        // ==================================================
        // خصائص العنوان المطلوبة لعمليات الشحن
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        // --- نهاية الإضافة ---

        public virtual ShippingCompany? ShippingCompany { get; set; }
    }
}
