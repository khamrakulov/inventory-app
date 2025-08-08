namespace InventoryApp.ViewModels
{
    public class DashboardViewModel
    {
        public List<InventoryViewModel> LatestInventories { get; set; } = new();
        public List<InventoryViewModel> PopularInventories { get; set; } = new();
        public List<TagCloudItem> TagCloud { get; set; } = new();
        public List<InventoryViewModel> MyInventories { get; set; } = new();
        public List<InventoryViewModel> AccessibleInventories { get; set; } = new();
    }

    public class TagCloudItem
    {
        public string Name { get; set; } = string.Empty;
        public int UsageCount { get; set; }
        public int Weight { get; set; } // 1-5 для размера шрифта
    }
}
