using System.ComponentModel.DataAnnotations;
using IntentoryApp.Models;

namespace InventoryApp.Models
{
    public class InventoryAccess
    {
        public int Id { get; set; }

        [Required]
        public int InventoryId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public bool CanWrite { get; set; } = true;

        public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Inventory Inventory { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }
}
