using IntentoryApp.Models;
using InventoryApp.Data;
using InventoryApp.Models;
using InventoryApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Services
{
    public class TagService : ITagService
    {
        private readonly AppDbContext _context;

        public TagService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Tag>> GetTagsAsync()
        {
            return await _context.Tags
                .OrderByDescending(t => t.UsageCount)
                .ToListAsync();
        }

        public async Task<IEnumerable<Tag>> SearchTagsAsync(string searchTerm)
        {
            return await _context.Tags
                .Where(t => t.Name.Contains(searchTerm))
                .OrderByDescending(t => t.UsageCount)
                .Take(20)
                .ToListAsync();
        }

        public async Task<IEnumerable<TagCloudItem>> GetTagCloudAsync(int maxTags = 50)
        {
            var tags = await _context.Tags
                .OrderByDescending(t => t.UsageCount)
                .Take(maxTags)
                .ToListAsync();

            if (!tags.Any()) return new List<TagCloudItem>();

            var maxUsage = tags.Max(t => t.UsageCount);
            var minUsage = tags.Min(t => t.UsageCount);

            return tags.Select(tag => new TagCloudItem
            {
                Name = tag.Name,
                UsageCount = tag.UsageCount,
                Weight = CalculateWeight(tag.UsageCount, minUsage, maxUsage)
            }).OrderBy(t => t.Name);
        }

        public async Task<IEnumerable<InventoryViewModel>> GetInventoriesByTagAsync(string tagName)
        {
            var inventories = await _context.Inventories
                .Include(i => i.Owner)
                .Include(i => i.Category)
                .Include(i => i.Items)
                .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
                .Where(i => i.InventoryTags.Any(it => it.Tag.Name == tagName))
                .OrderByDescending(i => i.UpdatedAt)
                .ToListAsync();

            return inventories.Select(MapToViewModel);
        }

        public async Task UpdateInventoryTagsAsync(int inventoryId, IEnumerable<string> tagNames)
        {
            // Remove old tags
            var oldTags = await _context.InventoryTags
                .Where(it => it.InventoryId == inventoryId)
                .ToListAsync();

            foreach (var oldTag in oldTags)
            {
                var tag = await _context.Tags.FindAsync(oldTag.TagId);
                if (tag != null)
                {
                    tag.UsageCount = Math.Max(0, tag.UsageCount - 1);
                }
            }

            _context.InventoryTags.RemoveRange(oldTags);

            // Add new tags
            foreach (var tagName in tagNames.Where(t => !string.IsNullOrWhiteSpace(t)))
            {
                var trimmedName = tagName.Trim().ToLower();
                
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name.ToLower() == trimmedName);
                if (tag == null)
                {
                    tag = new Tag { Name = trimmedName, UsageCount = 0 };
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

            // Clean up unused tags
            var unusedTags = await _context.Tags
                .Where(t => t.UsageCount <= 0)
                .ToListAsync();

            _context.Tags.RemoveRange(unusedTags);
            await _context.SaveChangesAsync();
        }

        private static int CalculateWeight(int usage, int minUsage, int maxUsage)
        {
            if (maxUsage == minUsage) return 3;

            var range = maxUsage - minUsage;
            var normalizedUsage = (double)(usage - minUsage) / range;

            return normalizedUsage switch
            {
                >= 0.8 => 5,
                >= 0.6 => 4,
                >= 0.4 => 3,
                >= 0.2 => 2,
                _ => 1
            };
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
