using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج التداول - يمثل عملية تداول واحدة
    /// </summary>
    public class Trade
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string TraderId { get; set; }

        [Required]
        [StringLength(50)]
        public string Symbol { get; set; }

        [Required]
        [StringLength(10)]
        public string TradeType { get; set; } // Buy or Sell

        [Required]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,4)")]
        public decimal Price { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Commission { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Executed, Cancelled

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? ExecutedAt { get; set; }

        [StringLength(500)]
        public string Notes { get; set; } = string.Empty;

        // Foreign Keys
        public virtual ApplicationUser Trader { get; set; }
    }
}
