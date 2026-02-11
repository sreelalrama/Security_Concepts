using Microsoft.AspNetCore.Mvc;

namespace CookieAuthDemo.Controllers;

public class HomeController : Controller
{
    // GET / — anonymous access
    public IActionResult Index() => View();
}
