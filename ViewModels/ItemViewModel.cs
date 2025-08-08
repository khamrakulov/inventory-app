namespace InventoryApp.ViewModels
{
    public class ItemViewModel
    {
        public int Id { get; set; }
        public string CustomId { get; set; } = string.Empty;
        public int InventoryId { get; set; }
        public string InventoryTitle { get; set; } = string.Empty;
        public Dictionary<string, object?> CustomFieldValues { get; set; } = new();
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int LikeCount { get; set; }
        public bool IsLikedByCurrentUser { get; set; }
        public bool CanEdit { get; set; }
        public int Version { get; set; }
    }
}
