using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TradeVerse.Models
{
    /// <summary>
    /// نموذج المتابع - يمثل علاقة المتابعة بين المتداولين
    /// </summary>
    public class Follower
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("FollowerTrader")]
        public int FollowerId { get; set; }

        [Required]
        [ForeignKey("FollowingTrader")]
        public int FollowingId { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual SocialTrader FollowerTrader { get; set; }
        public virtual SocialTrader FollowingTrader { get; set; }
    }
}
