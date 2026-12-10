using Cinema.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

public class RentalController : Controller
{
    private readonly IRentalService _rentals;

    public RentalController(IRentalService rentals) => _rentals = rentals;

    public async Task<IActionResult> Index() => View(await _rentals.GetAllAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var result = await _rentals.ReturnAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
