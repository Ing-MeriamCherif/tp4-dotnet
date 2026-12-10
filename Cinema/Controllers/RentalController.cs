using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Cinema.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class RentalController : Controller
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly RentalService _service;

    public RentalController(CatalogDbContext catalog, RentalDbContext rental, RentalService service)
    {
        _catalog = catalog;
        _rental = rental;
        _service = service;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rental.Rentals.AsNoTracking()
            .Include(r => r.Customer)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var movieNames = await _catalog.Movies.AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        ViewData["MovieNames"] = movieNames;
        ViewData["Customers"] = await _rental.Customers.AsNoTracking().ToListAsync();
        ViewData["Available"] = await _catalog.Movies.AsNoTracking().Where(m => m.IsAvailable).OrderBy(m => m.Name).ToListAsync();
        return View(rentals);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId, int customerId)
    {
        var result = await _service.RentAsync(movieId, customerId);
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var result = await _service.ReturnAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
