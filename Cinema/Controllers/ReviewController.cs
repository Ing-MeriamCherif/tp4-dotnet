using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Cinema.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class ReviewController : Controller
{
    private readonly CatalogDbContext _catalog;
    private readonly ReviewService _reviews;

    public ReviewController(CatalogDbContext catalog, ReviewService reviews)
    {
        _catalog = catalog;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index(int? movieId)
    {
        var movies = await _catalog.Movies.AsNoTracking().OrderBy(m => m.Name).ToListAsync();
        ViewData["Movies"] = movies;
        if (movieId is null) return View(new List<Review>());

        ViewData["Movie"] = movies.FirstOrDefault(m => m.Id == movieId);
        ViewData["Average"] = await _reviews.AverageRatingAsync(movieId.Value);
        return View(await _reviews.GetByMovieAsync(movieId.Value));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, string author, int rating, string? comment, string? tags)
    {
        if (!await _catalog.Movies.AnyAsync(m => m.Id == movieId)) return NotFound();

        await _reviews.AddAsync(new Review
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            Tags = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        });
        return RedirectToAction(nameof(Index), new { movieId });
    }
}
