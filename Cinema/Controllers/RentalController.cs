using Cinema.Data;
using Cinema.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;

    public RentalController(IRentalService rentals) => _rentals = rentals;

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

    public IActionResult MesLocations() => View();
}
