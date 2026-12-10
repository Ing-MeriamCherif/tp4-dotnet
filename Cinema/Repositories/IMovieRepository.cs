using Cinema.Models;

namespace Cinema.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAvailableAsync();
    void SetOriginalRowVersion(Movie movie, byte[] rowVersion);
}
