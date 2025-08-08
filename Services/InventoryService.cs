using System.Collections;
using IntentoryApp.Models;
using InventoryApp.Data;
using InventoryApp.Models;
using InventoryApp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public InventoryService(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IEnumerable<InventoryViewModel>> GetLatestInventoriesAsync(int count = 10)
        {
            return await _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .OrderByDescending(i => i.CreatedAt)
                .Take(count)
                .Select(i => MapToViewModel(i))
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryViewModel>> GetPopularInventoriesAsync(int count = 5)
        {
            return await _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .OrderByDescending(i => i.Items.Count)
                .Take(count)
                .Select(i => MapToViewModel(i))
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryViewModel>> GetUserInventoriesAsync(string userId)
        {
            return await _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .Where(i => i.OwnerId == userId)
                .OrderByDescending(i => i.UpdatedAt)
                .Select(i => MapToViewModel(i))
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryViewModel>> GetAccessibleInventoriesAsync(string userId)
        {
            return await _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .Where(i => i.InventoryAccesses.Any(ia => ia.UserId == userId) || i.IsPublic)
                .Where(i => i.OwnerId != userId) // Исключаем собственные инвентари
                .OrderByDescending(i => i.UpdatedAt)
                .Select(i => MapToViewModel(i))
                .ToListAsync();
        }

        public async Task<InventoryViewModel?> GetInventoryAsync(int id, string? userId = null)
        {
            var inventory = await _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .Include(i => i.InventoryAccesses)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (inventory == null) return null;

            var viewModel = MapToViewModel(inventory);

            if (!string.IsNullOrEmpty(userId))
            {
                var user = await _userManager.FindByIdAsync(userId);
                var isAdmin = user != null && await _userManager.IsInRoleAsync(user, "Admin");

                viewModel.CanEdit = inventory.OwnerId == userId || isAdmin;
                viewModel.CanWrite = inventory.OwnerId == userId || isAdmin ||
                                     inventory.IsPublic ||
                                     inventory.InventoryAccesses.Any(ia => ia.UserId == userId && ia.CanWrite);
            }

            return viewModel;
        }

        public async Task<InventoryViewModel> CreateInventoryAsync(InventoryViewModel model, string userId)
        {
            var inventory = new Inventory
            {
                Title = model.Title,
                Description = model.Description,
                CategoryId = model.CategoryId,
                ImageUrl = model.ImageUrl,
                IsPublic = model.IsPublic,
                CustomIdFormat = string.IsNullOrEmpty(model.CustomIdFormat) ? "ITEM_{sequence:D4}" : model.CustomIdFormat,
                OwnerId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Inventories.Add(inventory);
            await _context.SaveChangesAsync();

            // Обновляем теги
            await UpdateInventoryTagsAsync(inventory.Id, model.TagNames);

            return await GetInventoryAsync(inventory.Id, userId) ?? throw new InvalidOperationException("Failed to retrieve created inventory");
        }

        public async Task<InventoryViewModel> UpdateInventoryAsync(InventoryViewModel model, string userId)
        {
            var inventory = await _context.Inventories
                .Include(i => i.InventoryTags)
                .FirstOrDefaultAsync(i => i.Id == model.Id);

            if (inventory == null)
                throw new ArgumentException("Inventory not found");

            var canEdit = await CanUserEditInventoryAsync(inventory.Id, userId);
            if (!canEdit)
                throw new UnauthorizedAccessException("User cannot edit this inventory");

            // Проверка версии для оптимистичной блокировки
            if (inventory.Version != model.Version)
                throw new InvalidOperationException("Inventory was modified by another user. Please refresh and try again.");

            inventory.Title = model.Title;
            inventory.Description = model.Description;
            inventory.CategoryId = model.CategoryId;
            inventory.ImageUrl = model.ImageUrl;
            inventory.IsPublic = model.IsPublic;
            inventory.CustomIdFormat = model.CustomIdFormat;
            inventory.UpdatedAt = DateTime.UtcNow;
            inventory.Version++;

            await _context.SaveChangesAsync();

            // Обновляем теги
            await UpdateInventoryTagsAsync(inventory.Id, model.TagNames);

            return await GetInventoryAsync(inventory.Id, userId) ?? throw new InvalidOperationException("Failed to retrieve updated inventory");
        }

        public async Task DeleteInventoryAsync(int id, string userId)
        {
            var inventory = await _context.Inventories.FindAsync(id);
            if (inventory == null) return;

            var canEdit = await CanUserEditInventoryAsync(id, userId);
            if (!canEdit)
                throw new UnauthorizedAccessException("User cannot delete this inventory");

            _context.Inventories.Remove(inventory);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> CanUserAccessInventoryAsync(int inventoryId, string userId, bool requireWrite = false)
        {
            var inventory = await _context.Inventories
                .Include(i => i.InventoryAccesses)
                .FirstOrDefaultAsync(i => i.Id == inventoryId);

            if (inventory == null) return false;

            var user = await _userManager.FindByIdAsync(userId);
            var isAdmin = user != null && await _userManager.IsInRoleAsync(user, "Admin");

            if (inventory.OwnerId == userId || isAdmin) return true;

            if (!requireWrite && inventory.IsPublic) return true;

            var access = inventory.InventoryAccesses.FirstOrDefault(ia => ia.UserId == userId);
            return access != null && (!requireWrite || access.CanWrite);
        }

        public async Task<bool> IsUserOwnerOrAdminAsync(int inventoryId, string userId)
        {
            var inventory = await _context.Inventories.FindAsync(inventoryId);
            if (inventory == null) return false;

            if (inventory.OwnerId == userId) return true;

            var user = await _userManager.FindByIdAsync(userId);
            return user != null && await _userManager.IsInRoleAsync(user, "Admin");
        }

        public async Task<IEnumerable<InventoryViewModel>> SearchInventoriesAsync(string searchTerm, int page = 1, int pageSize = 20)
        {
            var query = _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(i =>
                    i.Title.Contains(searchTerm) ||
                    i.Description.Contains(searchTerm) ||
                    i.InventoryTags.Any(it => it.Tag.Name.Contains(searchTerm)));
            }

            return await query
                .OrderByDescending(i => i.UpdatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => MapToViewModel(i))
                .ToListAsync();
        }

        public async Task GrantAccessAsync(int inventoryId, string userId, string grantedByUserId)
        {
            var canEdit = await CanUserEditInventoryAsync(inventoryId, grantedByUserId);
            if (!canEdit)
                throw new UnauthorizedAccessException("User cannot grant access to this inventory");

            var existingAccess = await _context.InventoryAccesses
                .FirstOrDefaultAsync(ia => ia.InventoryId == inventoryId && ia.UserId == userId);

            if (existingAccess == null)
            {
                _context.InventoryAccesses.Add(new InventoryAccess
                {
                    InventoryId = inventoryId,
                    UserId = userId,
                    CanWrite = true,
                    GrantedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
            }
        }
        
        public async Task RevokeAccessAsync(int inventoryId, string userId, string revokedByUserId)
        {
            var canEdit = await CanUserEditInventoryAsync(inventoryId, revokedByUserId);
            if (!canEdit)
                throw new UnauthorizedAccessException("User cannot revoke access to this inventory");

            var access = await _context.InventoryAccesses
                .FirstOrDefaultAsync(ia => ia.InventoryId == inventoryId && ia.UserId == userId);

            if (access != null)
            {
                _context.InventoryAccesses.Remove(access);
                await _context.SaveChangesAsync();
            }
        }
        
        private async Task<bool> CanUserEditInventoryAsync(int inventoryId, string userId)
        {
            var inventory = await _context.Inventories.FindAsync(inventoryId);
            if (inventory == null) return false;

            if (inventory.OwnerId == userId) return true;

            var user = await _userManager.FindByIdAsync(userId);
            return user != null && await _userManager.IsInRoleAsync(user, "Admin");
        }

        private async Task UpdateInventoryTagsAsync(int inventoryId, IEnumerable<string> tagNames)
        {
            // Удаляем старые связи
            var oldTags = await _context.InventoryTags
                .Where(it => it.InventoryId == inventoryId)
                .ToListAsync();
            _context.InventoryTags.RemoveRange(oldTags);

            // Добавляем новые теги
            foreach (var tagName in tagNames.Where(t => !string.IsNullOrWhiteSpace(t)))
            {
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName.Trim());
                if (tag == null)
                {
                    tag = new Tag { Name = tagName.Trim(), UsageCount = 0 };
                    _context.Tags.Add(tag);
                    await _context.SaveChangesAsync();
                }

                tag.UsageCount++;

                _context.InventoryTags.Add(new InventoryTag
                {
                    InventoryId = inventoryId,
                    TagId = tag.Id
                });
            }

            await _context.SaveChangesAsync();
        }

        private static InventoryViewModel MapToViewModel(Inventory inventory)
        {
            return new InventoryViewModel
            {
                Id = inventory.Id,
                Title = inventory.Title,
                Description = inventory.Description,
                CategoryId = inventory.CategoryId,
                ImageUrl = inventory.ImageUrl,
                IsPublic = inventory.IsPublic,
                CustomIdFormat = inventory.CustomIdFormat,
                Version = inventory.Version,
                OwnerName = inventory.Owner.UserName ?? "Unknown",
                ItemCount = inventory.Items.Count,
                CreatedAt = inventory.CreatedAt,
                UpdatedAt = inventory.UpdatedAt,
                TagNames = inventory.InventoryTags.Select(it => it.Tag.Name).ToList()
            };
        }
    }
}
