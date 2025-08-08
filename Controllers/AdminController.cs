using InventoryApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<AdminController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            var usersWithRoles = new List<AdminUserViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var isLocked = await _userManager.IsLockedOutAsync(user);

                usersWithRoles.Add(new AdminUserViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName ?? "N/A",
                    Email = user.Email ?? "N/A",
                    IsAdmin = roles.Contains("Admin"),
                    IsLocked = isLocked,
                    LockoutEnd = user.LockoutEnd,
                    CreatedAt = user.CreatedAt
                });
            }

            return View(usersWithRoles.OrderBy(u => u.UserName));
        }

        [HttpPost("toggle-admin/{userId}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAdmin(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            
            try
            {
                if (isAdmin)
                {
                    await _userManager.RemoveFromRoleAsync(user, "Admin");
                    _logger.LogInformation($"Admin role removed from user {user.UserName} by {currentUserId}");
                    
                    // Check if current user removed admin from themselves
                    if (user.Id == currentUserId)
                    {
                        TempData["InfoMessage"] = "Вы убрали у себя права администратора. Вы будете перенаправлены на главную страницу.";
                        return RedirectToAction("Index", "Home");
                    }
                    
                    TempData["SuccessMessage"] = $"Права администратора убраны у пользователя {user.UserName}";
                }
                else
                {
                    await _userManager.AddToRoleAsync(user, "Admin");
                    _logger.LogInformation($"Admin role granted to user {user.UserName} by {currentUserId}");
                    TempData["SuccessMessage"] = $"Права администратора предоставлены пользователю {user.UserName}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling admin role for user {userId}");
                TempData["ErrorMessage"] = "Произошла ошибка при изменении прав пользователя";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("toggle-lock/{userId}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLock(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            
            // Prevent admin from locking themselves
            if (user.Id == currentUserId)
            {
                TempData["ErrorMessage"] = "Вы не можете заблокировать самого себя";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var isLocked = await _userManager.IsLockedOutAsync(user);
                
                if (isLocked)
                {
                    // Unlock user
                    await _userManager.SetLockoutEndDateAsync(user, null);
                    _logger.LogInformation($"User {user.UserName} unlocked by {currentUserId}");
                    TempData["SuccessMessage"] = $"Пользователь {user.UserName} разблокирован";
                }
                else
                {
                    // Lock user for 100 years (permanent lock)
                    await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
                    _logger.LogInformation($"User {user.UserName} locked by {currentUserId}");
                    TempData["SuccessMessage"] = $"Пользователь {user.UserName} заблокирован";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling lock status for user {userId}");
                TempData["ErrorMessage"] = "Произошла ошибка при изменении статуса блокировки";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("delete/{userId}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            
            // Prevent admin from deleting themselves
            if (user.Id == currentUserId)
            {
                TempData["ErrorMessage"] = "Вы не можете удалить самого себя";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    _logger.LogInformation($"User {user.UserName} deleted by {currentUserId}");
                    TempData["SuccessMessage"] = $"Пользователь {user.UserName} удален";
                }
                else
                {
                    TempData["ErrorMessage"] = "Не удалось удалить пользователя: " + 
                        string.Join(", ", result.Errors.Select(e => e.Description));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting user {userId}");
                TempData["ErrorMessage"] = "Произошла ошибка при удалении пользователя";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("stats")]
        public async Task<IActionResult> Stats()
        {
            var totalUsers = await _userManager.Users.CountAsync();
            var totalAdmins = await _userManager.GetUsersInRoleAsync("Admin");
            var lockedUsers = await _userManager.Users.Where(u => u.LockoutEnd > DateTimeOffset.UtcNow).CountAsync();
            var recentUsers = await _userManager.Users
                .Where(u => u.CreatedAt >= DateTime.UtcNow.AddDays(-30))
                .CountAsync();

            var stats = new AdminStatsViewModel
            {
                TotalUsers = totalUsers,
                TotalAdmins = totalAdmins.Count,
                LockedUsers = lockedUsers,
                RecentUsers = recentUsers
            };

            return View(stats);
        }
    }

    // ViewModels for Admin
    public class AdminUserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsAdmin { get; set; }
        public bool IsLocked { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AdminStatsViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalAdmins { get; set; }
        public int LockedUsers { get; set; }
        public int RecentUsers { get; set; }
    }
}
