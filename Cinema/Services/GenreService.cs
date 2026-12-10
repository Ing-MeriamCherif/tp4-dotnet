using Cinema.Models;
using Cinema.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieService _movies;
    private readonly IUnitOfWork _uow;

    public GenreService(IGenericRepository<Genre> genres, IMovieService movies, IUnitOfWork uow)
    {
        _genres = genres;
        _movies = movies;
        _uow = uow;
    }

    public Task<List<Genre>> GetAllAsync() => _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetByIdAsync(Guid id) => _genres.Query().AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);

    public async Task CreateAsync(Genre genre)
    {
        genre.Id = Guid.NewGuid();
        await _genres.AddAsync(genre);
        await _uow.SaveCatalogAsync();
    }

    public async Task<bool> RenameAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return false;
        genre.Name = name;
        await _uow.SaveCatalogAsync();
        return true;
    }

    public async Task<ServiceResult> DeleteAsync(Guid id)
    {
        if (!await _movies.CanDeleteGenreAsync(id))
            return ServiceResult.Fail("Ce genre contient encore des films : supprimez-les ou changez leur genre d'abord.");

        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return ServiceResult.Ok();
        _genres.Remove(genre);
        await _uow.SaveCatalogAsync();
        return ServiceResult.Ok();
    }
}
