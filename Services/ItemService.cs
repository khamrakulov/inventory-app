using System.Text.Json;
using InventoryApp.Data;
using InventoryApp.Models;
using InventoryApp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Services
{
    public class ItemService : IItemService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICustomIdService _customIdService;

        public ItemService(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            ICustomIdService customIdService)
        {
            _context = context;
            _userManager = userManager;
            _customIdService = customIdService;
        }

        public async Task<IEnumerable<ItemViewModel>> GetInventoryItemsAsync(int inventoryId, string? userId = null)
        {
            var query = _context.Items
                .Include(i => i.CreatedBy)
                .Include(i => i.Likes)
                .Where(i => i.InventoryId == inventoryId)
                .OrderBy(i => i.CustomId);

            var items = await query.ToListAsync();
            var result = new List<ItemViewModel>();

            foreach (var item in items)
            {
                var viewModel = await MapToViewModelAsync(item, userId);
                result.Add(viewModel);
            }

            return result;
        }

        public async Task<ItemViewModel?> GetItemAsync(int id, string? userId = null)
        {
            var item = await _context.Items
                .Include(i => i.CreatedBy)
                .Include(i => i.Likes)
                .Include(i => i.Inventory)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null) return null;

            return await MapToViewModelAsync(item, userId);
        }

        public async Task<ItemViewModel> CreateItemAsync(int inventoryId, Dictionary<string, object?> customFieldValues, string userId)
        {
            var inventory = await _context.Inventories.FindAsync(inventoryId);
            if (inventory == null)
                throw new ArgumentException("Inventory not found");

            // Генерируем Custom ID
            var sequenceNumber = await _context.Items.CountAsync(i => i.InventoryId == inventoryId) + 1;
            var customId = _customIdService.GenerateCustomId(inventory.CustomIdFormat, inventoryId, sequenceNumber);

            var item = new Item
            {
                InventoryId = inventoryId,
                CustomId = customId,
                CreatedById = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CustomFieldValues = JsonSerializer.Serialize(customFieldValues)
            };

            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            return await GetItemAsync(item.Id, userId) ?? throw new InvalidOperationException("Failed to retrieve created item");
        }

        public async Task<ItemViewModel> UpdateItemAsync(int id, Dictionary<string, object?> customFieldValues, string userId, int version)
        {
            var item = await _context.Items
                .Include(i => i.Inventory)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
                throw new ArgumentException("Item not found");

            // Проверка версии для оптимистичной блокировки
            if (item.Version != version)
                throw new InvalidOperationException("Item was modified by another user. Please refresh and try again.");

            // Проверка прав доступа
            var canWrite = await CanUserWriteItemAsync(item, userId);
            if (!canWrite)
                throw new UnauthorizedAccessException("User cannot edit this item");

            item.CustomFieldValues = JsonSerializer.Serialize(customFieldValues);
            item.UpdatedAt = DateTime.UtcNow;
            item.Version++;

            await _context.SaveChangesAsync();

            return await GetItemAsync(item.Id, userId) ?? throw new InvalidOperationException("Failed to retrieve updated item");
        }

        public async Task DeleteItemAsync(int id, string userId)
        {
            var item = await _context.Items
                .Include(i => i.Inventory)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null) return;

            var canWrite = await CanUserWriteItemAsync(item, userId);
            if (!canWrite)
                throw new UnauthorizedAccessException("User cannot delete this item");

            _context.Items.Remove(item);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ToggleLikeAsync(int itemId, string userId)
        {
            var existingLike = await _context.Likes
                .FirstOrDefaultAsync(l => l.ItemId == itemId && l.UserId == userId);

            if (existingLike != null)
            {
                _context.Likes.Remove(existingLike);
                await _context.SaveChangesAsync();
                return false; // Unliked
            }
            else
            {
                var like = new Like
                {
                    ItemId = itemId,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Likes.Add(like);
                await _context.SaveChangesAsync();
                return true; // Liked
            }
        }

        public async Task<string> GenerateCustomIdAsync(int inventoryId)
        {
            var inventory = await _context.Inventories.FindAsync(inventoryId);
            if (inventory == null)
                throw new ArgumentException("Inventory not found");

            var sequenceNumber = await _context.Items.CountAsync(i => i.InventoryId == inventoryId) + 1;
            return _customIdService.GenerateCustomId(inventory.CustomIdFormat, inventoryId, sequenceNumber);
        }

        private async Task<bool> CanUserWriteItemAsync(Item item, string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            var isAdmin = user != null && await _userManager.IsInRoleAsync(user, "Admin");

            if (item.Inventory.OwnerId == userId || isAdmin)
                return true;

            if (item.Inventory.IsPublic)
                return true;

            var hasAccess = await _context.InventoryAccesses
                .AnyAsync(ia => ia.InventoryId == item.InventoryId && ia.UserId == userId && ia.CanWrite);

            return hasAccess;
        }

        private async Task<ItemViewModel> MapToViewModelAsync(Item item, string? userId = null)
        {
            var customFieldValues = new Dictionary<string, object?>();

            try
            {
                if (!string.IsNullOrEmpty(item.CustomFieldValues))
                {
                    customFieldValues = JsonSerializer.Deserialize<Dictionary<string, object?>>(item.CustomFieldValues)
                                        ?? new Dictionary<string, object?>();
                }
            }
            catch (JsonException)
            {
                // Handle invalid JSON
                customFieldValues = new Dictionary<string, object?>();
            }

            var likeCount = item.Likes.Count;
            var isLikedByCurrentUser = !string.IsNullOrEmpty(userId) && item.Likes.Any(l => l.UserId == userId);
            var canEdit = !string.IsNullOrEmpty(userId) && await CanUserWriteItemAsync(item, userId);

            return new ItemViewModel
            {
                Id = item.Id,
                CustomId = item.CustomId,
                InventoryId = item.InventoryId,
                InventoryTitle = item.Inventory?.Title ?? "",
                CustomFieldValues = customFieldValues,
                CreatedByName = item.CreatedBy.UserName ?? "Unknown",
                CreatedAt = item.CreatedAt,
                UpdatedAt = item.UpdatedAt,
                LikeCount = likeCount,
                IsLikedByCurrentUser = isLikedByCurrentUser,
                CanEdit = canEdit,
                Version = item.Version
            };
        }
    }
}
