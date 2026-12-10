using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Cinema.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class MovieController : Controller
{
    private readonly CatalogDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentals;
    private readonly ReviewService _reviews;

    public MovieController(CatalogDbContext db, RentalDbContext rentalDb,
                           RentalService rentals, ReviewService reviews)
    {
        _db = db;
        _rentalDb = rentalDb;
        _rentals = rentals;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre);

        query = sortOrder switch
        {
            "name_desc"  => query.OrderByDescending(m => m.Name),
            "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _            => query.OrderBy(m => m.Name),
        };

        var total = await _db.Movies.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return View(new MovieIndexViewModel
        {
            Movies = movies, SortOrder = sortOrder, Page = page, PageSize = pageSize, TotalCount = total,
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
        if (ModelState.GetFieldValidationState(nameof(Movie.GenreId)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && !await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,RowVersion")] Movie input)
    {
        if (id != input.Id) return NotFound();
        if (ModelState.GetFieldValidationState(nameof(Movie.GenreId)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && !await _db.Genres.AnyAsync(g => g.Id == input.GenreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }

        var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        _db.Entry(movie).Property(m => m.RowVersion).OriginalValue = input.RowVersion;
        movie.Name = input.Name;
        movie.GenreId = input.GenreId;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            var current = await _db.Movies.AsNoTracking().FirstAsync(m => m.Id == id);
            await LoadGenresAsync(current.GenreId);
            ModelState.Clear();
            ModelState.AddModelError("", "Ce film a été modifié (ou loué) pendant que vous l'éditiez. Les valeurs actuelles ont été rechargées : vérifiez-les puis enregistrez à nouveau.");
            return View(current);
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return RedirectToAction(nameof(Index));

        if (!movie.IsAvailable)
        {
            TempData["Error"] = "Impossible de supprimer un film en cours de location.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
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
        if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();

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
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return null;

        var customers = await _rentalDb.Customers.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviews.GetByMovieAsync(id),
            AverageRating = await _reviews.AverageRatingAsync(id),
            Customers = customers,
            NewReview = input ?? new ReviewInput(),
        };
    }

    private async Task LoadGenresAsync(Guid? selectedId = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewData["GenreId"] = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedId);
    }
}
