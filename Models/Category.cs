using System.ComponentModel.DataAnnotations;

namespace TradeVerse.Models
{
    public class Category
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
    }
}
