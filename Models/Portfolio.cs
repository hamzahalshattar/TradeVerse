using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج المحفظة - تمثل محفظة المستثمر
    /// </summary>
    public class Portfolio
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalBalance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AvailableBalance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal InvestedAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalGainLoss { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal PerformancePercentage { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual ICollection<Holding> Holdings { get; set; } = new List<Holding>();
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
