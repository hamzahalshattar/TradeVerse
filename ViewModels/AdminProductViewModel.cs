namespace TradeVerse.ViewModels
{
    public class AdminProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string CategoryName { get; set; }
        public string ExporterName { get; set; }
        public bool IsAvailable { get; set; }
    }
}
