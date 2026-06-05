using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج التوصية - يمثل توصية استثمارية من النظام الذكي
    /// </summary>
    public class Recommendation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        [StringLength(20)]
        public string Symbol { get; set; }

        [Required]
        [StringLength(10)]
        public string Action { get; set; } // Buy, Sell, Hold

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal Confidence { get; set; } // 0-100

        [StringLength(500)]
        public string Reason { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal? TargetPrice { get; set; }

        public bool IsActedUpon { get; set; } = false;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
    }
}
