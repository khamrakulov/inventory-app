using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using InventoryApp.Models;
using InventoryApp.Services;
using InventoryApp.ViewModels;

namespace InventoryApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly IInventoryService _inventoryService;
        private readonly ITagService _tagService;

        public HomeController(IInventoryService inventoryService, ITagService tagService)
        {
            _inventoryService = inventoryService;
            _tagService = tagService;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                LatestInventories = (await _inventoryService.GetLatestInventoriesAsync(10)).ToList(),
                PopularInventories = (await _inventoryService.GetPopularInventoriesAsync(5)).ToList(),
                TagCloud = (await _tagService.GetTagCloudAsync(30)).ToList()
            };

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    model.MyInventories = (await _inventoryService.GetUserInventoriesAsync(userId)).Take(5).ToList();
                    model.AccessibleInventories = (await _inventoryService.GetAccessibleInventoriesAsync(userId)).Take(5).ToList();
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Search(string q, int page = 1)
        {
            ViewBag.SearchTerm = q;
            ViewBag.CurrentPage = page;

            if (string.IsNullOrWhiteSpace(q))
            {
                return View(new List<InventoryViewModel>());
            }

            var results = await _inventoryService.SearchInventoriesAsync(q, page, 20);
            return View(results);
        }

        [HttpGet]
        public async Task<IActionResult> Tag(string name)
        {
            ViewBag.TagName = name;
            var inventories = await _tagService.GetInventoriesByTagAsync(name);
            return View("Search", inventories);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}