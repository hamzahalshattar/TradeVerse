using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; } = true;

        // Foreign Keys
        public int CategoryId { get; set; }
        public string ExporterId { get; set; }

        // Navigation Properties
        public virtual Category Category { get; set; }
        public virtual ApplicationUser Exporter { get; set; }

        // Relationships
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
