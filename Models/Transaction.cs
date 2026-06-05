using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج المعاملة - تمثل معاملة مالية (إيداع، سحب، عمولة، إلخ)
    /// </summary>
    public class Transaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PortfolioId { get; set; }

        [Required]
        [StringLength(20)]
        public string TransactionType { get; set; } // Deposit, Withdrawal, Commission, Dividend

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Completed"; // Pending, Completed, Failed

        [StringLength(100)]
        public string PaymentMethod { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Foreign Keys
        public virtual Portfolio Portfolio { get; set; }
    }
}
