// Controllers/AccountController.cs
using Kumpas.Models;
using Kumpas.Models.ViewModels;
using Kumpas.Services;
using Microsoft.AspNetCore.Mvc;

namespace Kumpas.Controllers;

public class AccountController : Controller
{
    private readonly SupabaseService   _db;
    private readonly AuthService       _auth;
    private readonly SortingHatService _hat;

    public AccountController(SupabaseService db, AuthService auth, SortingHatService hat)
    {
        _db   = db;
        _auth = auth;
        _hat  = hat;
    }

    // ── REGISTER ──────────────────────────────────────────────

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _db.SignUpAsync(
            model.Email, model.Password, model.Username, model.DisplayName);

        if (result == null)
        {
            ModelState.AddModelError("", "Registration failed. Email may already be in use.");
            return View(model);
        }

        _auth.SetSession(result.Value.accessToken, result.Value.userId);

        // Go to sorting — user must pick or spin the hat
        return RedirectToAction(nameof(SortingHat), new { userId = result.Value.userId });
    }

    // ── SORTING HAT ───────────────────────────────────────────

    [HttpGet]
    public IActionResult SortingHat(string userId)
    {
        return View(new SortingHatViewModel { UserId = userId });
    }

    /// <summary>User chose a house manually.</summary>
    [HttpPost("Account/ChooseHouse")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChooseHouse(string userId, House house)
    {
        if (!Enum.IsDefined(house))
        {
            ModelState.AddModelError("", "Invalid house selection.");
            return View(nameof(SortingHat), new SortingHatViewModel { UserId = userId });
        }

        var ok = await _db.SetHouseAsync(userId, house);
        if (!ok) return RedirectToAction(nameof(SortingHat), new { userId });

        return RedirectToAction("House", "Chat");
    }

    /// <summary>User lets the hat decide.</summary>
    [HttpPost("Account/LetHatDecide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LetHatDecide(string userId)
    {
        var house = _hat.Sort();
        var ok    = await _db.SetHouseAsync(userId, house);
        if (!ok) return RedirectToAction(nameof(SortingHat), new { userId });

        // Pass the result back to view so we can show ceremony animation
        TempData["SortedHouse"]   = house.ToString();
        TempData["CeremonyMsg"]   = _hat.GetCeremonyMessage(house);
        TempData["IsRandom"]      = true;

        return RedirectToAction(nameof(SortingResult));
    }

    [HttpGet]
    public IActionResult SortingResult()
    {
        if (TempData["SortedHouse"] is not string houseName) return RedirectToAction("Index", "Home");
        var house = Enum.Parse<House>(houseName);
        return View(new SortingHatViewModel
        {
            AssignedHouse = house,
            IsRandom      = TempData["IsRandom"] is true,
        });
    }

    [HttpGet]
    public IActionResult ProceedToHouse()
    {
        return RedirectToAction("House", "Chat");
    }

    // ── LOGIN ─────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _db.SignInAsync(model.Email, model.Password);
        if (result == null)
        {
            ModelState.AddModelError("", "Invalid email or password. Try again, muggle.");
            return View(model);
        }

        _auth.SetSession(result.Value.accessToken, result.Value.userId);

        // Check if user has been sorted
        var user = await _db.GetProfileAsync(result.Value.userId);
        if (user?.House == null)
        {
            return RedirectToAction(nameof(SortingHat), new { userId = result.Value.userId });
        }

        var returnUrl = model.ReturnUrl;
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("House", "Chat");
    }

    // ── LOGOUT ────────────────────────────────────────────────

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        _auth.ClearSession();
        return RedirectToAction("Index", "Home");
    }
}
