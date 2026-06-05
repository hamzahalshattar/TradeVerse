using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TradeVerse.Models
{
    public class Cart
    {
        [Key]
        public int Id { get; set; }

        public string ImporterId { get; set; }
        public virtual ApplicationUser Importer { get; set; }

        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    }
}
