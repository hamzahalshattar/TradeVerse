namespace TradeVerse.ViewModels
{
    public class LogisticsDashboardViewModel
    {
        public string CompanyName { get; set; }
        public int PendingShipmentsCount { get; set; } // عدد الشحنات الجديدة
        public int InTransitShipmentsCount { get; set; } // عدد الشحنات قيد التوصيل
        public int DeliveredShipmentsCount { get; set; } // عدد الشحنات التي تم توصيلها
    }
}
