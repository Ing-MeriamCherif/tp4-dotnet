using Cinema.Models;
using Cinema.Services;
using Cinema.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

[Authorize(Roles = IdentitySeeder.AdminRole)]
public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;

    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _genres.CreateAsync(genre);
        TempData["Success"] = $"Genre « {genre.Name} » créé.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid) return View(genre);

        return await _genres.RenameAsync(id, genre.Name) ? RedirectToAction(nameof(Index)) : NotFound();
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        var result = await _genres.DeleteAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
