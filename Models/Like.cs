using System.ComponentModel.DataAnnotations;

namespace InventoryApp.Models
{
    public class Like
    {
        public int Id { get; set; }

        [Required]
        public int ItemId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Item Item { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }
}
