using System.ComponentModel.DataAnnotations;
using IntentoryApp.Models;
using Microsoft.VisualBasic.FileIO;

namespace InventoryApp.Models
{
    public class InventoryField
        {
            public int Id { get; set; }
    
            [Required]
            public int InventoryId { get; set; }
    
            [Required, MaxLength(100)]
            public string Name { get; set; } = string.Empty;
    
            [MaxLength(500)]
            public string Description { get; set; } = string.Empty;
    
            [Required]
            public FieldType FieldType { get; set; }
    
            public int DisplayOrder { get; set; }
    
            public bool ShowInTable { get; set; } = true;
    
            // Field configuration (JSON)
            public string Configuration { get; set; } = "{}";
    
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
            // Navigation properties
            public Inventory Inventory { get; set; } = null!;
        }
}
