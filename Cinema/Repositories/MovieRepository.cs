using Cinema.Models;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Repositories;

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(IEnumerable<DbContext> contexts) : base(contexts) { }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        Set.AsNoTracking()
           .Include(m => m.Genre)
           .Where(m => m.GenreId == genreId)
           .ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        Set.AsNoTracking()
           .Include(m => m.Genre)
           .Where(m => m.IsAvailable)
           .ToListAsync();

    public void SetOriginalRowVersion(Movie movie, byte[] rowVersion) =>
        Context.Entry(movie).Property(m => m.RowVersion).OriginalValue = rowVersion;
}
