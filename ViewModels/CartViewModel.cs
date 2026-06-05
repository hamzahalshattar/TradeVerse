using System.Collections.Generic;
using TradeVerse.Models;

namespace TradeVerse.ViewModels
{
    public class CartViewModel
    {
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal GrandTotal { get; set; }

        // ==================================================
        // ===            *** الإضافة الجديدة ***          ===
        // ==================================================
        public List<ShippingCompany> ApprovedShippers { get; set; } = new List<ShippingCompany>();
    }
}
