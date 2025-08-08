using System.ComponentModel.DataAnnotations;
using InventoryApp.Models;

namespace IntentoryApp.Models
{
    public class Inventory
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string CategoryId { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        public bool IsPublic { get; set; }

        [Required]
        public string OwnerId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Версия для оптимистичной блокировки
        public int Version { get; set; }

        // Настройки Custom ID
        public string CustomIdFormat { get; set; } = "ITEM_{sequence:D4}";

        // Navigation properties
        public ApplicationUser Owner { get; set; } = null!;
        public Category Category { get; set; } = null!;
        public ICollection<Item> Items { get; set; } = new List<Item>();
        public ICollection<InventoryTag> InventoryTags { get; set; } = new List<InventoryTag>();
        public ICollection<InventoryAccess> InventoryAccesses { get; set; } = new List<InventoryAccess>();
        public ICollection<InventoryField> CustomFields { get; set; } = new List<InventoryField>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}
