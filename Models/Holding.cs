using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج الحيازة - يمثل حيازة أصل واحد في المحفظة
    /// </summary>
    public class Holding
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PortfolioId { get; set; }

        [Required]
        [StringLength(20)]
        public string Symbol { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,4)")]
        public decimal AverageCost { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,4)")]
        public decimal CurrentPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal GainLoss { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal GainLossPercentage { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Foreign Keys
        public virtual Portfolio Portfolio { get; set; }
    }
}
