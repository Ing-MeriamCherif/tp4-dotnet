using Cinema.Models;
using Cinema.ViewModels;

namespace Cinema.Services;

public interface IMovieService
{
    Task<List<Movie>> GetByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllSortedAsync();
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
    Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder, int page, int pageSize);
    Task<PagedResult<Movie>> GetAvailableByGenrePagedTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize);

    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    Task<PagedResult<Movie>> SearchPagedAsync(string? keyword, Guid? genreId, bool onlyAvailable, string? sortOrder, int page, int pageSize);
    Task<bool> CanDeleteGenreAsync(Guid genreId);

    Task<Movie?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<List<Genre>> GetGenresAsync();
    Task<bool> GenreExistsAsync(Guid genreId);
    Task CreateAsync(Movie movie);
    Task<UpdateStatus> UpdateAsync(int id, string name, Guid genreId, byte[] rowVersion);
    Task<ServiceResult> DeleteAsync(int id);
}
