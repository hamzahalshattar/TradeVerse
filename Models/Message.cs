using System.ComponentModel.DataAnnotations;

namespace TradeVerse.Models
{
    public class Message
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public virtual Conversation Conversation { get; set; }
        public string SenderId { get; set; }
        public virtual ApplicationUser Sender { get; set; }
        [Required]
        public string Content { get; set; }
        public DateTime SentDate { get; set; }
        public bool IsRead { get; set; }
        public DateTime Timestamp { get; set; } // حرف s صغير

    }
}
