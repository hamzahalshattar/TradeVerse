using System.ComponentModel.DataAnnotations;

namespace TradeVerse.Models
{
    public class Conversation
    {
        public int Id { get; set; }
        [Required]
        public string Subject { get; set; }
        public string InitiatorId { get; set; }
        public virtual ApplicationUser Initiator { get; set; }
        public string ReceiverId { get; set; }
        public virtual ApplicationUser Receiver { get; set; }
        public DateTime CreatedDate { get; set; }
        public virtual ICollection<Message> Messages { get; set; }
    }
}
