using System.ComponentModel.DataAnnotations;
using IntentoryApp.Models;

namespace InventoryApp.Models
{
    public class Item
    {
        public int Id { get; set; }

        [Required]
        public int InventoryId { get; set; }

        [Required, MaxLength(100)]
        public string CustomId { get; set; } = string.Empty;

        [Required]
        public string CreatedById { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Версия для оптимистичной блокировки
        public int Version { get; set; }

        // Custom field values (JSON)
        public string CustomFieldValues { get; set; } = "{}";

        // Navigation properties
        public Inventory Inventory { get; set; } = null!;
        public ApplicationUser CreatedBy { get; set; } = null!;
        public ICollection<Like> Likes { get; set; } = new List<Like>();
    }
}
