using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج المتداول الاجتماعي - يمثل ملف المتداول في النظام الاجتماعي
    /// </summary>
    public class SocialTrader
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [StringLength(500)]
        public string Bio { get; set; }

        public int FollowersCount { get; set; } = 0;

        public int FollowingCount { get; set; } = 0;

        public int TotalTrades { get; set; } = 0;

        [Column(TypeName = "decimal(5,2)")]
        public decimal WinRate { get; set; } = 0;

        [Column(TypeName = "decimal(5,2)")]
        public decimal AverageReturn { get; set; } = 0;

        public bool IsVerified { get; set; } = false;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual ICollection<Follower> Followers { get; set; } = new List<Follower>();
        public virtual ICollection<Follower> Following { get; set; } = new List<Follower>();
    }
}
