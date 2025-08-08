using System.ComponentModel.DataAnnotations;
using IntentoryApp.Models;

namespace InventoryApp.Models
{
    public class Comment
    {
        public int Id { get; set; }

        [Required]
        public int InventoryId { get; set; }

        [Required]
        public string AuthorId { get; set; } = string.Empty;

        [Required, MaxLength(2000)]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Inventory Inventory { get; set; } = null!;
        public ApplicationUser Author { get; set; } = null!;
    }
}
