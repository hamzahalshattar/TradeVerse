using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    public enum OrderStatus
    {
        Pending,      // قيد الانتظار (هذه هي الحالة التي كانت مفقودة)
        Processing,   // قيد التجهيز
        Shipped,      // تم الشحن
        Delivered,    // تم التوصيل
        Cancelled     // ملغي
    }

    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string ImporterId { get; set; }

        [ForeignKey("ImporterId")]
        public virtual ApplicationUser Importer { get; set; }

        [Required]
        public DateTime OrderDate { get; set; }

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal OrderTotal { get; set; }

        [Required]
        public OrderStatus Status { get; set; }

        public string? StripeSessionId { get; set; }

        // ==================================================
        // ===            *** التعديلات الجديدة ***         ===
        // ==================================================
        public int? ShippingCompanyId { get; set; }

        [ForeignKey("ShippingCompanyId")]
        public virtual ShippingCompany? ShippingCompany { get; set; }
        // --- نهاية التعديلات ---

        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
