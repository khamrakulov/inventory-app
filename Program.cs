using InventoryApp.Data;
using InventoryApp.Models;
using InventoryApp.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Kestrel configuration for Docker
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8080);
});

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? Environment.GetEnvironmentVariable("DATABASE_URL")
                       ?? throw new InvalidOperationException("DB connection string not found");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Data Protection
var dataProtectionPath = Environment.GetEnvironmentVariable("DATA_PROTECTION_PATH") ?? "/app/keys";
Directory.CreateDirectory(dataProtectionPath);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
    .SetApplicationName("InventoryApp");

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedEmail = false;
    options.User.RequireUniqueEmail = true;
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.None;
    options.Cookie.HttpOnly = true;
})
.AddGoogle("Google", googleOptions =>
{
    googleOptions.ClientId = builder.Configuration["Authentication:Google:ClientId"]
                             ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID")
                             ?? throw new InvalidOperationException("Missing Google ClientId");
    googleOptions.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]
                                 ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_SECRET")
                                 ?? throw new InvalidOperationException("Missing Google ClientSecret");
    
    googleOptions.CallbackPath = "/signin-google";
    googleOptions.SaveTokens = true;
    
    googleOptions.Events = new Microsoft.AspNetCore.Authentication.OAuth.OAuthEvents
    {
        OnCreatingTicket = async context =>
        {
            var email = context.Principal?.FindFirst(ClaimTypes.Email)?.Value;
            if (!string.IsNullOrEmpty(email))
            {
                context.Identity?.AddClaim(new Claim("provider", "Google"));
            }
        }
    };
})
.AddGitHub("GitHub", githubOptions =>
{
    githubOptions.ClientId = builder.Configuration["Authentication:GitHub:ClientId"]
                             ?? Environment.GetEnvironmentVariable("GITHUB_CLIENT_ID")
                             ?? throw new InvalidOperationException("Missing GitHub ClientId");
    githubOptions.ClientSecret = builder.Configuration["Authentication:GitHub:ClientSecret"]
                                 ?? Environment.GetEnvironmentVariable("GITHUB_CLIENT_SECRET")
                                 ?? throw new InvalidOperationException("Missing GitHub ClientSecret");
    
    githubOptions.CallbackPath = "/signin-github";
    githubOptions.SaveTokens = true;
    githubOptions.Scope.Add("user:email");
    
    githubOptions.Events = new Microsoft.AspNetCore.Authentication.OAuth.OAuthEvents
    {
        OnCreatingTicket = async context =>
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
            request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", context.AccessToken);
            
            var response = await context.Backchannel.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var userJson = await response.Content.ReadAsStringAsync();
                var user = System.Text.Json.JsonDocument.Parse(userJson);
                
                var login = user.RootElement.GetProperty("login").GetString();
                var avatarUrl = user.RootElement.GetProperty("avatar_url").GetString();
                
                if (!string.IsNullOrEmpty(login))
                {
                    context.Identity?.AddClaim(new Claim("github_login", login));
                }
                
                if (!string.IsNullOrEmpty(avatarUrl))
                {
                    context.Identity?.AddClaim(new Claim("avatar_url", avatarUrl));
                }
                
                context.Identity?.AddClaim(new Claim("provider", "GitHub"));
            }
            
            var emailRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user/emails");
            emailRequest.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            emailRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", context.AccessToken);
            
            var emailResponse = await context.Backchannel.SendAsync(emailRequest);
            if (emailResponse.IsSuccessStatusCode)
            {
                var emailJson = await emailResponse.Content.ReadAsStringAsync();
                var emails = System.Text.Json.JsonDocument.Parse(emailJson);
                
                foreach (var emailElement in emails.RootElement.EnumerateArray())
                {
                    var isPrimary = emailElement.GetProperty("primary").GetBoolean();
                    var isVerified = emailElement.GetProperty("verified").GetBoolean();
                    
                    if (isPrimary && isVerified)
                    {
                        var email = emailElement.GetProperty("email").GetString();
                        if (!string.IsNullOrEmpty(email))
                        {
                            context.Identity?.AddClaim(new Claim(ClaimTypes.Email, email));
                            break;
                        }
                    }
                }
            }
        }
    };
});

// Services
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<ICustomIdService, CustomIdService>();

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();

var app = builder.Build();

// Database initialization
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    
    try
    {
        await context.Database.EnsureCreatedAsync();
        
        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            await roleManager.CreateAsync(new IdentityRole("Admin"));
        }
        
        if (!await roleManager.RoleExistsAsync("User"))
        {
            await roleManager.CreateAsync(new IdentityRole("User"));
        }
        
        Console.WriteLine("Database initialized successfully");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database initialization failed: {ex.Message}");
        throw;
    }
}

// Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

Console.WriteLine($"Starting InventoryApp on port 8080...");
Console.WriteLine($"Environment: {app.Environment.EnvironmentName}");

app.Run();