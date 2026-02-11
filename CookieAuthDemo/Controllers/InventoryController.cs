using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CookieAuthDemo.Models;

namespace CookieAuthDemo.Controllers;

public class InventoryController : Controller
{
    private readonly List<InventoryItem> _inventory;

    public InventoryController(List<InventoryItem> inventory)
    {
        _inventory = inventory;
    }

    // -----------------------------------------------------------------------
    // GET /Inventory — any authenticated user with Role = "User" or "Admin"
    // -----------------------------------------------------------------------
    [Authorize(Roles = "User,Admin")]
    public IActionResult Index()
    {
        return View(_inventory);
    }

    // -----------------------------------------------------------------------
    // GET /Admin — only users with Role = "Admin"
    // -----------------------------------------------------------------------
    [Authorize(Roles = "Admin")]
    public IActionResult Admin()
    {
        return View(_inventory);
    }

    // -----------------------------------------------------------------------
    // GET /Executive — requires the "SeniorStaff" policy (Seniority > 4)
    // -----------------------------------------------------------------------
    [Authorize(Policy = "SeniorStaff")]
    public IActionResult Executive()
    {
        return View(_inventory);
    }

    // -----------------------------------------------------------------------
    // GET /Department — claims-based; filters inventory to the user's dept
    // -----------------------------------------------------------------------
    [Authorize]
    public IActionResult Department()
    {
        var department = User.FindFirst("Department")?.Value ?? string.Empty;
        var filtered = _inventory.Where(i =>
            i.Department.Equals(department, StringComparison.OrdinalIgnoreCase)).ToList();

        ViewData["Department"] = department;
        return View(filtered);
    }
}
