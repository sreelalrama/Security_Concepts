using Microsoft.AspNetCore.Mvc;

namespace IdentityAuthDemo.Controllers;

public class HomeController : Controller
{
    // GET / — public, no auth required
    public IActionResult Index() => View();
}
