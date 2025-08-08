using InventoryApp.Models;
using InventoryApp.ViewModels;

namespace InventoryApp.Services
{
    public interface IInventoryService
    {
        Task<IEnumerable<InventoryViewModel>> GetLatestInventoriesAsync(int count = 10);
        Task<IEnumerable<InventoryViewModel>> GetPopularInventoriesAsync(int count = 5);
        Task<IEnumerable<InventoryViewModel>> GetUserInventoriesAsync(string userId);
        Task<IEnumerable<InventoryViewModel>> GetAccessibleInventoriesAsync(string userId);
        Task<InventoryViewModel?> GetInventoryAsync(int id, string? userId = null);
        Task<InventoryViewModel> CreateInventoryAsync(InventoryViewModel model, string userId);
        Task<InventoryViewModel> UpdateInventoryAsync(InventoryViewModel model, string userId);
        Task DeleteInventoryAsync(int id, string userId);
        Task<bool> CanUserAccessInventoryAsync(int inventoryId, string userId, bool requireWrite = false);
        Task<bool> IsUserOwnerOrAdminAsync(int inventoryId, string userId);
        Task<IEnumerable<InventoryViewModel>> SearchInventoriesAsync(string searchTerm, int page = 1, int pageSize = 20);
        Task GrantAccessAsync(int inventoryId, string userId, string grantedByUserId);
        Task RevokeAccessAsync(int inventoryId, string userId, string revokedByUserId);
    }
    
    public interface IItemService
    {
        Task<IEnumerable<ItemViewModel>> GetInventoryItemsAsync(int inventoryId, string? userId = null);
        Task<ItemViewModel?> GetItemAsync(int id, string? userId = null);
        Task<ItemViewModel> CreateItemAsync(int inventoryId, Dictionary<string, object?> customFieldValues, string userId);
        Task<ItemViewModel> UpdateItemAsync(int id, Dictionary<string, object?> customFieldValues, string userId, int version);
        Task DeleteItemAsync(int id, string userId);
        Task<bool> ToggleLikeAsync(int itemId, string userId);
        Task<string> GenerateCustomIdAsync(int inventoryId);
    }
    
    public interface ITagService
    {
        Task<IEnumerable<Tag>> GetTagsAsync();
        Task<IEnumerable<Tag>> SearchTagsAsync(string searchTerm);
        Task<IEnumerable<TagCloudItem>> GetTagCloudAsync(int maxTags = 50);
        Task<IEnumerable<InventoryViewModel>> GetInventoriesByTagAsync(string tagName);
        Task UpdateInventoryTagsAsync(int inventoryId, IEnumerable<string> tagNames);
    }
    
    public interface ICustomIdService
    {
        string GenerateCustomId(string format, int inventoryId, int sequenceNumber);
        bool ValidateCustomIdFormat(string format);
        string GetCustomIdPreview(string format);
    }
}
