using Microsoft.AspNetCore.Identity;

namespace InventoryApp.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Id { get; set; } = String.Empty;
        public string Email { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsAdmin { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
