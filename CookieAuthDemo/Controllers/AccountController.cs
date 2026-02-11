using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using CookieAuthDemo.Models;

namespace CookieAuthDemo.Controllers;

public class AccountController : Controller
{
    private readonly List<MockUser> _users;

    public AccountController(List<MockUser> users)
    {
        _users = users;
    }

    // -----------------------------------------------------------------------
    // GET /Account/Login
    // -----------------------------------------------------------------------
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // -----------------------------------------------------------------------
    // POST /Account/Login — validate credentials, build ClaimsIdentity, sign in
    // -----------------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // Look up the mock user store
        var user = _users.FirstOrDefault(u =>
            u.Username.Equals(model.Username, StringComparison.OrdinalIgnoreCase)
            && u.Password == model.Password);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        // Build claims from mock user data
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name,       user.Username),
            new(ClaimTypes.Role,       user.Role),
            new("Department",          user.Department),
            new("Seniority",           user.SeniorityYears.ToString()),
        };

        var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    // -----------------------------------------------------------------------
    // POST /Account/Logout
    // -----------------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // -----------------------------------------------------------------------
    // GET /Account/AccessDenied
    // -----------------------------------------------------------------------
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
