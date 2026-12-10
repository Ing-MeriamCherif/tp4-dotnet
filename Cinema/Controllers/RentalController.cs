using Cinema.Data;
using Cinema.Models;
using Cinema.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _userManager = userManager;
    }

    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _rentals.RentForUserAsync(userId, movieId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["Success"] = "Location enregistrée.";
        return RedirectToAction(nameof(MesLocations));
    }

    public async Task<IActionResult> MesLocations()
    {
        var userId = _userManager.GetUserId(User)!;
        return View(await _rentals.GetMyRentalsAsync(userId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var rental = await _rentals.GetDetailsForUserAsync(id, userId, User.IsInRole(IdentitySeeder.AdminRole));
        return rental is null ? NotFound() : View(rental);
    }

    [HttpPost("Rental/Rendre/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rendre(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _rentals.ReturnForUserAsync(id, userId);
        if (result.Success) TempData["Success"] = "Film rendu.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(MesLocations));
    }

    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Index() => View(await _rentals.GetAllAsync());

    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var result = await _rentals.ReturnAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
