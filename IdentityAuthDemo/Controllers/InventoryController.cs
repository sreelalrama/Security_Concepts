using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IdentityAuthDemo.Models;

namespace IdentityAuthDemo.Controllers;

public class InventoryController : Controller
{
    // In-memory inventory (static so it persists across requests)
    private static readonly List<InventoryItem> Inventory =
    [
        new() { Id = 1, Name = "Laptop — Dell XPS 15",       Department = "IT", Quantity = 12 },
        new() { Id = 2, Name = "Mechanical Keyboard",         Department = "IT", Quantity = 30 },
        new() { Id = 3, Name = "Standing Desk",               Department = "HR", Quantity = 8  },
        new() { Id = 4, Name = "Ergonomic Chair",             Department = "HR", Quantity = 15 },
        new() { Id = 5, Name = "Monitor — 27\" 4K",           Department = "IT", Quantity = 20 },
        new() { Id = 6, Name = "Whiteboard",                  Department = "HR", Quantity = 5  },
        new() { Id = 7, Name = "Noise-Cancelling Headphones", Department = "IT", Quantity = 25 },
        new() { Id = 8, Name = "Webcam — Logitech Brio",     Department = "HR", Quantity = 10 },
    ];

    // -----------------------------------------------------------------------
    // GET /Inventory — Role-based: User or Admin
    // -----------------------------------------------------------------------
    [Authorize(Roles = "User,Admin")]
    public IActionResult Index()
    {
        return View(Inventory);
    }

    // -----------------------------------------------------------------------
    // GET /Inventory/Admin — Role-based: Admin only
    // -----------------------------------------------------------------------
    [Authorize(Roles = "Admin")]
    public IActionResult Admin()
    {
        return View(Inventory);
    }

    // -----------------------------------------------------------------------
    // GET /Inventory/Executive — Policy-based: "SeniorStaff" (Seniority >= 5)
    // -----------------------------------------------------------------------
    [Authorize(Policy = "SeniorStaff")]
    public IActionResult Executive()
    {
        return View(Inventory);
    }

    // -----------------------------------------------------------------------
    // GET /Inventory/Department — Claims-based filtering in controller logic
    // -----------------------------------------------------------------------
    [Authorize]
    public IActionResult Department()
    {
        var department = User.FindFirst("Department")?.Value ?? string.Empty;
        var filtered = Inventory
            .Where(i => i.Department.Equals(department, StringComparison.OrdinalIgnoreCase))
            .ToList();

        ViewData["Department"] = department;
        return View(filtered);
    }
}
