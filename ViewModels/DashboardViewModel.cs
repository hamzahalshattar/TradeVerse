using System.Collections.Generic;

namespace TradeVerse.ViewModels
{
    public class ProductSalesData
    {
        public string ProductName { get; set; }
        public int TotalQuantitySold { get; set; }
    }

    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalProductsSold { get; set; }
        public double AverageRating { get; set; }
        public List<ProductSalesData> TopSellingProducts { get; set; } = new List<ProductSalesData>();
    }
}
