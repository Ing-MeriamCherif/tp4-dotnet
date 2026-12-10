using Cinema.Repositories;
using Cinema.Models;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class GenreController : Controller
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IUnitOfWork _uow;

    public GenreController(IGenericRepository<Genre> genres, IUnitOfWork uow)
    {
        _genres = genres;
        _uow = uow;
    }

    public async Task<IActionResult> Index()
        => View(await _genres.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _genres.AddAsync(genre);
        await _uow.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
