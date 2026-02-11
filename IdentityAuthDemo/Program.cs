using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using IdentityAuthDemo.Data;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. EF Core — InMemory database (no SQL Server / SQLite required)
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseInMemoryDatabase("GearVaultDb"));

// ---------------------------------------------------------------------------
// 2. ASP.NET Core Identity — standard IdentityUser + IdentityRole
// ---------------------------------------------------------------------------
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        // Relax password rules for this demo so seeded passwords are simpler
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// ---------------------------------------------------------------------------
// 3. Cookie / login paths
// ---------------------------------------------------------------------------
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "GearVault.Auth";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
});

// ---------------------------------------------------------------------------
// 4. Authorization policies
// ---------------------------------------------------------------------------
builder.Services.AddAuthorization(options =>
{
    // "SeniorStaff" — requires the custom Seniority claim with value >= 5
    options.AddPolicy("SeniorStaff", policy =>
        policy.RequireAssertion(context =>
        {
            var seniorityClaim = context.User.FindFirst("Seniority");
            return seniorityClaim is not null
                   && int.TryParse(seniorityClaim.Value, out var years)
                   && years >= 5;
        }));
});

// ---------------------------------------------------------------------------
// 5. MVC
// ---------------------------------------------------------------------------
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ---------------------------------------------------------------------------
// 6. Seed roles, users, and claims
// ---------------------------------------------------------------------------
await SeedDataAsync(app.Services);

// ---------------------------------------------------------------------------
// 7. Middleware pipeline
// ---------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// ===========================================================================
// Seed helper — runs once at startup to populate the InMemory database
// ===========================================================================
static async Task SeedDataAsync(IServiceProvider serviceProvider)
{
    using var scope = serviceProvider.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    // ---- Ensure roles exist ------------------------------------------------
    string[] roles = ["Admin", "User"];
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // ---- Seed User 1: Admin ------------------------------------------------
    const string adminEmail = "admin@gearvault.com";
    if (await userManager.FindByEmailAsync(adminEmail) is null)
    {
        var admin = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, "Admin@123");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, "Admin");
            await userManager.AddClaimsAsync(admin, new[]
            {
                new Claim("Department", "IT"),
                new Claim("Seniority", "10"),
            });
        }
    }

    // ---- Seed User 2: Standard User ----------------------------------------
    const string userEmail = "user@gearvault.com";
    if (await userManager.FindByEmailAsync(userEmail) is null)
    {
        var user = new IdentityUser
        {
            UserName = userEmail,
            Email = userEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, "User@123");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, "User");
            await userManager.AddClaimsAsync(user, new[]
            {
                new Claim("Department", "HR"),
                new Claim("Seniority", "2"),
            });
        }
    }
}
