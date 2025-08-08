namespace InventoryApp.ViewModels
{
    public class InventoryViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CategoryId { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public bool IsPublic { get; set; }
        public List<string> TagNames { get; set; } = new();
        public string CustomIdFormat { get; set; } = string.Empty;
        public int Version { get; set; }
        
        // Additional properties for display
        public string OwnerName { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool CanEdit { get; set; }
        public bool CanWrite { get; set; }
    }
}
