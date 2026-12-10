using Cinema.Models;
using Cinema.Repositories;
using Cinema.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;
    private readonly IUnitOfWork _uow;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres, IUnitOfWork uow)
    {
        _movies = movies;
        _genres = genres;
        _uow = uow;
    }

    public Task<List<Movie>> GetByGenreNameAsync(string genreName) =>
        _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    public Task<List<Movie>> GetAllSortedAsync() =>
        _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId) =>
        (await _movies.GetByGenreAsync(genreId)).OrderBy(m => m.Name).ToList();

    public async Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        var filtered = _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable && m.GenreId == genreId);

        var total = await filtered.CountAsync();
        page = ClampPage(page, total, pageSize);

        var paged = ApplySort(filtered, sortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        return new PagedResult<Movie>(await paged.ToListAsync(), page, pageSize, total, paged.ToQueryString());
    }

    public async Task<PagedResult<Movie>> GetAvailableByGenrePagedTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _movies.Query().AsNoTracking().Include(m => m.Genre);
        var sql = query.ToQueryString();
        var all = await query.ToListAsync();

        var filtered = all.Where(m => m.IsAvailable && m.GenreId == genreId).ToList();
        page = ClampPage(page, filtered.Count, pageSize);

        var items = ApplySort(filtered.AsQueryable(), sortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<Movie>(items, page, pageSize, filtered.Count, sql);
    }

    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _movies.Query()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();

    public async Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync()
    {
        var counts = await _genres.Query()
            .SelectMany(g => g.Movies.DefaultIfEmpty(), (g, m) => new { g.Id, g.Name, MovieId = (int?)m!.Id })
            .GroupBy(x => new { x.Id, x.Name })
            .Select(grp => new { grp.Key.Name, Count = grp.Count(x => x.MovieId != null) })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .ToListAsync();

        return counts.Select(x => new GenreMovieCountVm(x.Name, x.Count)).ToList();
    }

    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable) =>
        BuildSearch(keyword, genreId, onlyAvailable)
            .OrderBy(m => m.Name)
            .ToListAsync();

    public async Task<PagedResult<Movie>> SearchPagedAsync(string? keyword, Guid? genreId, bool onlyAvailable,
                                                          string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = BuildSearch(keyword, genreId, onlyAvailable);
        var total = await query.CountAsync();
        page = ClampPage(page, total, pageSize);

        var items = await ApplySort(query, sortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return new PagedResult<Movie>(items, page, pageSize, total);
    }

    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        await _genres.Query().AnyAsync(g => g.Id == genreId)
        && await _movies.Query().AllAsync(m => m.GenreId != genreId);

    public Task<Movie?> GetByIdAsync(int id) =>
        _movies.Query().AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public Task<bool> ExistsAsync(int id) => _movies.Query().AnyAsync(m => m.Id == id);

    public Task<List<Genre>> GetGenresAsync() =>
        _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public Task<bool> GenreExistsAsync(Guid genreId) => _genres.Query().AnyAsync(g => g.Id == genreId);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movies.AddAsync(movie);
        await _uow.SaveCatalogAsync();
    }

    public async Task<UpdateStatus> UpdateAsync(int id, string name, Guid genreId, byte[] rowVersion)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return UpdateStatus.NotFound;

        _movies.SetOriginalRowVersion(movie, rowVersion);
        movie.Name = name;
        movie.GenreId = genreId;

        try
        {
            await _uow.SaveCatalogAsync();
            return UpdateStatus.Ok;
        }
        catch (DbUpdateConcurrencyException)
        {
            return UpdateStatus.Conflict;
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return ServiceResult.Ok();
        if (!movie.IsAvailable) return ServiceResult.Fail("Impossible de supprimer un film en cours de location.");

        _movies.Remove(movie);
        await _uow.SaveCatalogAsync();
        return ServiceResult.Ok();
    }

    private IQueryable<Movie> BuildSearch(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _movies.Query().AsNoTracking().Include(m => m.Genre);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(k));
        }
        if (genreId is Guid g)
            query = query.Where(m => m.GenreId == g);
        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query;
    }

    private static IQueryable<Movie> ApplySort(IQueryable<Movie> query, string? sortOrder) => sortOrder switch
    {
        "name_desc"  => query.OrderByDescending(m => m.Name),
        "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
        "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
        _            => query.OrderBy(m => m.Name),
    };

    private static int ClampPage(int page, int total, int pageSize) =>
        Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
}
