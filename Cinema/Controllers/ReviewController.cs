using Cinema.Models;
using Cinema.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

public class ReviewController : Controller
{
    private readonly IMovieService _movies;
    private readonly IReviewService _reviews;

    public ReviewController(IMovieService movies, IReviewService reviews)
    {
        _movies = movies;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index(int? movieId)
    {
        var movies = await _movies.GetAllSortedAsync();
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
        if (!await _movies.ExistsAsync(movieId)) return NotFound();

        await _reviews.AddAsync(new Review
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            Tags = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        });
        return RedirectToAction(nameof(Index), new { movieId });
    }
}
