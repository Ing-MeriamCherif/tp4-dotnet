using Cinema.Models;

namespace Cinema.ViewModels;

public class StatsViewModel
{
    public Guid? GenreId { get; init; }
    public string? GenreName { get; init; }
    public IReadOnlyList<Genre> Genres { get; init; } = [];
    public IReadOnlyList<Movie> ByGenreName { get; init; } = [];
    public IReadOnlyList<Movie> AllSorted { get; init; } = [];
    public IReadOnlyList<Movie> ByGenreId { get; init; } = [];
    public required PagedResult<Movie> AvailablePaged { get; init; }
    public required PagedResult<Movie> AvailablePagedTooEarly { get; init; }
    public IReadOnlyList<MovieListItemVm> MovieList { get; init; } = [];
    public IReadOnlyList<GenreMovieCountVm> CountByGenre { get; init; } = [];
    public IReadOnlyList<Movie> SearchResult { get; init; } = [];
    public string? Keyword { get; init; }
    public bool CanDeleteGenre { get; init; }
    public Customer? Customer { get; init; }
    public IReadOnlyList<RentalHistoryItemVm> LastRentals { get; init; } = [];
    public IReadOnlyList<MostRentedMovieVm> MostRented { get; init; } = [];
    public IReadOnlyList<Movie> NeverRented { get; init; } = [];
    public double AverageRentalsPerCustomer { get; init; }
    public IReadOnlyList<RentalHistoryItemVm> History { get; init; } = [];
}
