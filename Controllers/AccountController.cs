// AccountController.cs
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using InventoryApp.Models;
using System.Security.Claims;

namespace InventoryApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ILogger<AccountController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public IActionResult ExternalLogin(string provider, string? returnUrl = null)
        {
            if (string.IsNullOrEmpty(provider))
            {
                return BadRequest("Provider not specified");
            }

            var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            
            return Challenge(properties, provider);
        }

        // Поддержка GET запросов для прямых ссылок из навигации
        [HttpGet]
        public IActionResult Login(string provider, string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(provider))
            {
                return ExternalLogin(provider, returnUrl);
            }
            
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
        {
            returnUrl ??= Url.Content("~/");

            if (remoteError != null)
            {
                _logger.LogError($"External login error: {remoteError}");
                TempData["ErrorMessage"] = $"Error from external provider: {remoteError}";
                return RedirectToAction(nameof(Login));
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                _logger.LogWarning("External login info not found");
                TempData["ErrorMessage"] = "Error loading external login information.";
                return RedirectToAction(nameof(Login));
            }

            // Попытка входа с существующим внешним логином
            var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
            
            if (result.Succeeded)
            {
                _logger.LogInformation($"User logged in with {info.LoginProvider} provider.");
                return LocalRedirect(returnUrl);
            }

            if (result.IsLockedOut)
            {
                return RedirectToAction(nameof(Lockout));
            }

            // Если пользователь не существует, создаем нового
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var name = info.Principal.FindFirstValue(ClaimTypes.Name);

            if (string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Email not provided by external login provider.";
                return RedirectToAction(nameof(Login));
            }

            // Проверяем, есть ли уже пользователь с таким email
            var existingUser = await _userManager.FindByEmailAsync(email);
            
            if (existingUser != null)
            {
                // Пользователь существует, добавляем ему внешний логин
                var addLoginResult = await _userManager.AddLoginAsync(existingUser, info);
                if (addLoginResult.Succeeded)
                {
                    await _signInManager.SignInAsync(existingUser, isPersistent: false);
                    _logger.LogInformation($"Added external login for existing user {email}");
                    return LocalRedirect(returnUrl);
                }
                else
                {
                    foreach (var error in addLoginResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return RedirectToAction(nameof(Login));
                }
            }
            else
            {
                // Создаем нового пользователя
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                // Добавляем имя если доступно
                if (!string.IsNullOrEmpty(name))
                {
                    // Предполагая что у ApplicationUser есть свойство для имени
                    // user.FirstName = name; // раскомментируйте если есть такое свойство
                }

                var createResult = await _userManager.CreateAsync(user);
                
                if (createResult.Succeeded)
                {
                    var addLoginResult = await _userManager.AddLoginAsync(user, info);
                    
                    if (addLoginResult.Succeeded)
                    {
                        // Добавляем дополнительные claims
                        var claims = new List<Claim>();
                        
                        var provider = info.Principal.FindFirstValue("provider");
                        if (!string.IsNullOrEmpty(provider))
                        {
                            claims.Add(new Claim("provider", provider));
                        }

                        var githubLogin = info.Principal.FindFirstValue("github_login");
                        if (!string.IsNullOrEmpty(githubLogin))
                        {
                            claims.Add(new Claim("github_login", githubLogin));
                        }

                        var avatarUrl = info.Principal.FindFirstValue("avatar_url");
                        if (!string.IsNullOrEmpty(avatarUrl))
                        {
                            claims.Add(new Claim("avatar_url", avatarUrl));
                        }

                        if (claims.Any())
                        {
                            await _userManager.AddClaimsAsync(user, claims);
                        }

                        await _signInManager.SignInAsync(user, isPersistent: false);
                        _logger.LogInformation($"Created new user account for {email}");
                        return LocalRedirect(returnUrl);
                    }
                }

                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            TempData["ErrorMessage"] = "An error occurred during external login.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout(string? returnUrl = null)
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            
            if (returnUrl != null)
            {
                return LocalRedirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Lockout()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!User.Identity?.IsAuthenticated ?? false)
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var userClaims = await _userManager.GetClaimsAsync(user);
            var logins = await _userManager.GetLoginsAsync(user);

            var profileData = new
            {
                Email = user.Email,
                Claims = User.Claims.Select(c => new { c.Type, c.Value }),
                ExternalLogins = logins.Select(l => new { l.LoginProvider, l.ProviderDisplayName })
            };

            return View(profileData);
        }
    }
}