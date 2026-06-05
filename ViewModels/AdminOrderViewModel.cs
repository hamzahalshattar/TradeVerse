using TradeVerse.Models; // ضروري للوصول إلى OrderStatus
using System;

namespace TradeVerse.ViewModels
{
    public class AdminOrderViewModel
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public string ImporterName { get; set; }
        public int NumberOfItems { get; set; }
        public decimal OrderTotal { get; set; }
        public OrderStatus Status { get; set; }
    }
}
