using Microsoft.AspNetCore.Authentication.Cookies;
using CookieAuthDemo.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. Register MVC services
// ---------------------------------------------------------------------------
builder.Services.AddControllersWithViews();

// ---------------------------------------------------------------------------
// 2. Cookie Authentication (lightweight — no ASP.NET Identity)
// ---------------------------------------------------------------------------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";       // redirect here when unauthenticated
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "CookieAuthDemo.Auth";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

// ---------------------------------------------------------------------------
// 3. Authorization policies
// ---------------------------------------------------------------------------
builder.Services.AddAuthorization(options =>
{
    // "SeniorStaff" — requires the Seniority claim with a value > 4.
    options.AddPolicy("SeniorStaff", policy =>
        policy.RequireAssertion(context =>
        {
            var seniorityClaim = context.User.FindFirst("Seniority");
            return seniorityClaim is not null
                   && int.TryParse(seniorityClaim.Value, out var years)
                   && years > 4;
        }));
});

// ---------------------------------------------------------------------------
// 4. In-memory inventory store (singleton list)
// ---------------------------------------------------------------------------
builder.Services.AddSingleton<List<InventoryItem>>(_ => new List<InventoryItem>
{
    new() { Id = 1, Name = "Laptop — Dell XPS 15",       Department = "IT", Quantity = 12 },
    new() { Id = 2, Name = "Mechanical Keyboard",         Department = "IT", Quantity = 30 },
    new() { Id = 3, Name = "Standing Desk",               Department = "HR", Quantity = 8  },
    new() { Id = 4, Name = "Ergonomic Chair",             Department = "HR", Quantity = 15 },
    new() { Id = 5, Name = "Monitor — 27\" 4K",           Department = "IT", Quantity = 20 },
    new() { Id = 6, Name = "Whiteboard",                  Department = "HR", Quantity = 5  },
    new() { Id = 7, Name = "Noise-Cancelling Headphones", Department = "IT", Quantity = 25 },
    new() { Id = 8, Name = "Webcam — Logitech Brio",     Department = "HR", Quantity = 10 },
});

// ---------------------------------------------------------------------------
// 5. Mock user store (singleton list)
// ---------------------------------------------------------------------------
builder.Services.AddSingleton<List<MockUser>>(_ => new List<MockUser>
{
    new() { Username = "alice",   Password = "pass123", Role = "User",  Department = "IT", SeniorityYears = 1  },
    new() { Username = "bob",     Password = "pass123", Role = "Admin", Department = "HR", SeniorityYears = 5  },
    new() { Username = "charlie", Password = "pass123", Role = "User",  Department = "HR", SeniorityYears = 10 },
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// 6. Middleware pipeline
// ---------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Authentication MUST come before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
