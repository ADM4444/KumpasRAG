// Controllers/HomeController.cs
using Kumpas.Services;
using Microsoft.AspNetCore.Mvc;

namespace Kumpas.Controllers;

public class HomeController : Controller
{
    private readonly AuthService _auth;

    public HomeController(AuthService auth)
    {
        _auth = auth;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _auth.GetCurrentUserAsync();
        return View(user);
    }

    public IActionResult Error() => View();
}
