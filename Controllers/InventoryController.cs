using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryApp.Models;
using InventoryApp.Services;
using InventoryApp.ViewModels;

namespace InventoryApp.Controllers
{
    [Route("inventory")]
    public class InventoryController : Controller
    {
        private readonly IInventoryService _inventoryService;
        private readonly IItemService _itemService;
        private readonly ITagService _tagService;

        public InventoryController(
            IInventoryService inventoryService, 
            IItemService itemService,
            ITagService tagService)
        {
            _inventoryService = inventoryService;
            _itemService = itemService;
            _tagService = tagService;
        }

        [HttpGet("")]
        [Authorize]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var model = new DashboardViewModel
            {
                MyInventories = (await _inventoryService.GetUserInventoriesAsync(userId)).ToList(),
                AccessibleInventories = (await _inventoryService.GetAccessibleInventoriesAsync(userId)).ToList()
            };

            return View(model);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id, string tab = "items")
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var inventory = await _inventoryService.GetInventoryAsync(id, userId);

            if (inventory == null)
                return NotFound();

            ViewBag.CurrentTab = tab;
            ViewBag.Items = await _itemService.GetInventoryItemsAsync(id, userId);

            return View(inventory);
        }

        [HttpGet("create")]
        [Authorize]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await GetCategoriesAsync();
            return View(new InventoryViewModel());
        }

        [HttpPost("create")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InventoryViewModel model, string? TagNamesJson)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Parse tags from JSON
                if (!string.IsNullOrEmpty(TagNamesJson))
                {
                    model.TagNames = System.Text.Json.JsonSerializer.Deserialize<List<string>>(TagNamesJson) ?? new List<string>();
                }

                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                var createdInventory = await _inventoryService.CreateInventoryAsync(model, userId);
                
                TempData["SuccessMessage"] = "Инвентарь успешно создан!";
                return RedirectToAction(nameof(Details), new { id = createdInventory.Id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Ошибка при создании инвентаря: {ex.Message}";
                return View(model);
            }
        }

        [HttpGet("{id:int}/edit")]
        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var inventory = await _inventoryService.GetInventoryAsync(id, userId);

            if (inventory == null)
                return NotFound();

            if (!inventory.CanEdit)
                return Forbid();

            ViewBag.Categories = await GetCategoriesAsync();
            return View(inventory);
        }

        [HttpPost("{id:int}/edit")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, InventoryViewModel model, string? TagNamesJson)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Parse tags from JSON
                if (!string.IsNullOrEmpty(TagNamesJson))
                {
                    model.TagNames = System.Text.Json.JsonSerializer.Deserialize<List<string>>(TagNamesJson) ?? new List<string>();
                }

                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                await _inventoryService.UpdateInventoryAsync(model, userId);
                
                TempData["SuccessMessage"] = "Инвентарь успешно обновлен!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Edit), new { id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Ошибка при обновлении инвентаря: {ex.Message}";
                return View(model);
            }
        }

        [HttpPost("{id:int}/delete")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                await _inventoryService.DeleteInventoryAsync(id, userId);
                
                TempData["SuccessMessage"] = "Инвентарь успешно удален!";
                return RedirectToAction(nameof(Index));
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Ошибка при удалении инвентаря: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost("{inventoryId:int}/items")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateItem(int inventoryId, [FromBody] Dictionary<string, object?> customFieldValues)
        {
            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                var canWrite = await _inventoryService.CanUserAccessInventoryAsync(inventoryId, userId, requireWrite: true);
                
                if (!canWrite)
                    return Forbid();

                var item = await _itemService.CreateItemAsync(inventoryId, customFieldValues, userId);
                
                return Json(new { success = true, item });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPut("items/{itemId:int}")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateItem(int itemId, [FromBody] UpdateItemRequest request)
        {
            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                var item = await _itemService.UpdateItemAsync(itemId, request.CustomFieldValues, userId, request.Version);
                
                return Json(new { success = true, item });
            }
            catch (UnauthorizedAccessException)
            {
                return Json(new { success = false, message = "Недостаточно прав доступа" });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpDelete("items/{itemId:int}")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int itemId)
        {
            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                await _itemService.DeleteItemAsync(itemId, userId);
                
                return Json(new { success = true });
            }
            catch (UnauthorizedAccessException)
            {
                return Json(new { success = false, message = "Недостаточно прав доступа" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("items/{itemId:int}/like")]
        [Authorize]
        public async Task<IActionResult> ToggleLike(int itemId)
        {
            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
                var isLiked = await _itemService.ToggleLikeAsync(itemId, userId);
                
                return Json(new { success = true, isLiked });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // API endpoints для автокомплита
        [HttpGet("api/tags/search")]
        public async Task<IActionResult> SearchTags(string q)
        {
            if (string.IsNullOrWhiteSpace(q))
                return Json(new List<object>());

            var tags = await _tagService.SearchTagsAsync(q);
            return Json(tags.Take(10).Select(t => new { id = t.Id, text = t.Name }));
        }

        private async Task<List<Category>> GetCategoriesAsync()
        {
            // Здесь должен быть сервис для категорий, пока заглушка
            return new List<Category>
            {
                new() { Id = "equipment", Name = "Equipment" },
                new() { Id = "furniture", Name = "Furniture" },
                new() { Id = "books", Name = "Books" },
                new() { Id = "documents", Name = "Documents" },
                new() { Id = "other", Name = "Other" }
            };
        }
    }

    // DTOs для API
    public class UpdateItemRequest
    {
        public Dictionary<string, object?> CustomFieldValues { get; set; } = new();
        public int Version { get; set; }
    }
}