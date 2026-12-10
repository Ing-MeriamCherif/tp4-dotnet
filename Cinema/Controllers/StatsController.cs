using Cinema.Services;
using Cinema.ViewModels;
using Cinema.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

[Authorize(Roles = IdentitySeeder.AdminRole)]
public class StatsController : Controller
{
    private readonly IMovieService _movies;
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;

    public StatsController(IMovieService movies, IRentalService rentals, ICustomerService customers)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
    }

    public async Task<IActionResult> Index(Guid? genreId, string? keyword, int? customerId, int page = 1, int pageSize = 2)
    {
        var genres = await _movies.GetGenresAsync();
        var genre = genres.FirstOrDefault(g => g.Id == genreId) ?? genres.FirstOrDefault();
        var gid = genre?.Id ?? Guid.Empty;

        var (customers, _) = await _customers.GetWithIncludeAsync(tracking: false);
        var customer = customers.FirstOrDefault(c => c.Id == customerId) ?? customers.FirstOrDefault();
        var cid = customer?.Id ?? 0;

        return View(new StatsViewModel
        {
            GenreId = genre?.Id,
            GenreName = genre?.Name,
            Genres = genres,
            ByGenreName = genre is null ? [] : await _movies.GetByGenreNameAsync(genre.Name),
            AllSorted = await _movies.GetAllSortedAsync(),
            ByGenreId = await _movies.GetByGenreIdAsync(gid),
            AvailablePaged = await _movies.GetAvailableByGenrePagedAsync(gid, "name", page, pageSize),
            AvailablePagedTooEarly = await _movies.GetAvailableByGenrePagedTooEarlyAsync(gid, "name", page, pageSize),
            MovieList = await _movies.GetMovieListAsync(),
            CountByGenre = await _movies.GetMovieCountByGenreAsync(),
            Keyword = keyword,
            SearchResult = await _movies.SearchAsync(keyword, null, onlyAvailable: false),
            CanDeleteGenre = await _movies.CanDeleteGenreAsync(gid),
            Customer = customer,
            LastRentals = await _rentals.GetLastRentalsAsync(cid, 3),
            MostRented = await _rentals.GetMostRentedMoviesAsync(3),
            NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync(),
            History = await _rentals.GetRentalHistoryAsync(cid),
        });
    }
}
