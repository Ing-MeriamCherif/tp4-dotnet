using Cinema.Models;
using Cinema.Services;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Cinema.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IReviewService _reviews;
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;

    public MovieController(IMovieService movies, IReviewService reviews, IRentalService rentals, ICustomerService customers)
    {
        _movies = movies;
        _reviews = reviews;
        _rentals = rentals;
        _customers = customers;
    }

    public async Task<IActionResult> Index(string? keyword, Guid? genreId, bool onlyAvailable = false,
                                           string? sortOrder = null, int page = 1, int pageSize = 5)
    {
        var result = await _movies.SearchPagedAsync(keyword, genreId, onlyAvailable, sortOrder, page, pageSize);
        var genres = await _movies.GetGenresAsync();

        return View(new MovieIndexViewModel
        {
            Result = result,
            SortOrder = sortOrder,
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), genreId),
        });
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var vm = await BuildDetailsAsync(id.Value, null);
        return vm is null ? NotFound() : View(vm);
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        await CheckGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movies.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _movies.GetByIdAsync(id.Value);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,RowVersion")] Movie input)
    {
        if (id != input.Id) return NotFound();
        await CheckGenreAsync(input.GenreId);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }

        switch (await _movies.UpdateAsync(id, input.Name, input.GenreId, input.RowVersion))
        {
            case UpdateStatus.NotFound:
                return NotFound();
            case UpdateStatus.Conflict:
                var current = await _movies.GetByIdAsync(id);
                if (current is null) return NotFound();
                await LoadGenresAsync(current.GenreId);
                ModelState.Clear();
                ModelState.AddModelError("", "Ce film a été modifié (ou loué) pendant que vous l'éditiez. Les valeurs actuelles ont été rechargées : vérifiez-les puis enregistrez à nouveau.");
                return View(current);
            default:
                return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _movies.GetByIdAsync(id.Value);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _movies.DeleteAsync(id);
        if (result.Success) return RedirectToAction(nameof(Index));

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentals.RentAsync(id, customerId);
        if (result.Success) TempData["Success"] = "Film loué.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "NewReview")] ReviewInput input)
    {
        if (!ModelState.IsValid)
        {
            var vm = await BuildDetailsAsync(id, input);
            return vm is null ? NotFound() : View(nameof(Details), vm);
        }
        if (!await _movies.ExistsAsync(id)) return NotFound();

        await _reviews.AddAsync(new Review
        {
            MovieId = id,
            Author = input.Author.Trim(),
            Rating = input.Rating,
            Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
            Tags = (input.Tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Spoiler = input.Spoiler ? true : null,
            Language = string.IsNullOrWhiteSpace(input.Language) ? null : input.Language,
        });
        TempData["Success"] = "Merci pour votre avis.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<MovieDetailsViewModel?> BuildDetailsAsync(int id, ReviewInput? input)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return null;

        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviews.GetByMovieAsync(id),
            AverageRating = await _reviews.AverageRatingAsync(id),
            Customers = await _customers.GetCustomerSelectListAsync(),
            NewReview = input ?? new ReviewInput(),
        };
    }

    private async Task CheckGenreAsync(Guid genreId)
    {
        if (ModelState.GetFieldValidationState(nameof(Movie.GenreId)) != ModelValidationState.Invalid
            && !await _movies.GenreExistsAsync(genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
    }

    private async Task LoadGenresAsync(Guid? selectedId = null)
    {
        var genres = await _movies.GetGenresAsync();
        ViewData["GenreId"] = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedId);
    }
}
