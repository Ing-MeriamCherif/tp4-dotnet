using Cinema.Models;
using Cinema.Repositories;
using Cinema.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public class RentalService : IRentalService
{
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly IMovieRepository _movies;
    private readonly IUnitOfWork _uow;
    private readonly ICustomerAccountService _accounts;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers,
                         IMovieRepository movies, IUnitOfWork uow,
                         ICustomerAccountService accounts, ILogger<RentalService> logger)
    {
        _rentals = rentals;
        _customers = customers;
        _movies = movies;
        _uow = uow;
        _accounts = accounts;
        _logger = logger;
    }

    public async Task<ServiceResult> RentAsync(int movieId, int customerId)
    {
        if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
            return ServiceResult.Fail("Client introuvable.");

        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null) return ServiceResult.Fail("Film introuvable.");

        if (await _rentals.Query().AnyAsync(r => r.MovieId == movieId && r.CustomerId == customerId))
            return ServiceResult.Fail("Vous louez déjà ce film.");
        if (!movie.IsAvailable) return ServiceResult.Fail("Ce film est déjà loué.");

        movie.IsAvailable = false;
        try
        {
            await _uow.SaveCatalogAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Conflit de concurrence sur le film {MovieId} : location refusée", movieId);
            return ServiceResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");
        }

        try
        {
            await _rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _uow.SaveRentalAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Location du film {MovieId} non enregistrée : compensation", movieId);
            movie.IsAvailable = true;
            try
            {
                await _uow.SaveCatalogAsync();
            }
            catch (Exception cex)
            {
                _logger.LogCritical(cex, "Compensation impossible : film {MovieId} marqué loué sans location", movieId);
                return ServiceResult.Fail("Erreur grave : la location a échoué et le film n'a pas pu être remis disponible.");
            }
            return ServiceResult.Fail("La location n'a pas pu être enregistrée. Le film est toujours disponible.");
        }
    }

    public async Task<ServiceResult> RentForUserAsync(string userId, int movieId)
    {
        var customerId = await _accounts.GetCustomerIdAsync(userId);
        return customerId is int id
            ? await RentAsync(movieId, id)
            : ServiceResult.Fail("Utilisateur introuvable.");
    }

    public async Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId)
    {
        var customerId = await _accounts.GetCustomerIdAsync(userId);
        return customerId is int id ? await GetRentalHistoryAsync(id) : [];
    }

    public async Task<ServiceResult> ReturnForUserAsync(int rentalId, string userId)
    {
        var customerId = await _accounts.GetCustomerIdAsync(userId);
        var owned = customerId is int id && await _rentals.Query().AnyAsync(r => r.Id == rentalId && r.CustomerId == id);
        return owned ? await ReturnAsync(rentalId) : ServiceResult.Fail("Location introuvable.");
    }

    public async Task<RentalDetailsVm?> GetDetailsForUserAsync(int rentalId, string userId, bool isAdmin)
    {
        var customerId = isAdmin ? null : await _accounts.GetCustomerIdAsync(userId);
        if (!isAdmin && customerId is null) return null;

        var rental = await _rentals.Query().AsNoTracking()
            .Where(r => r.Id == rentalId && (isAdmin || r.CustomerId == customerId))
            .Select(r => new { r.Id, r.MovieId, r.CustomerId, CustomerName = r.Customer!.Name, CustomerEmail = r.Customer.Email, r.RentedAt })
            .FirstOrDefaultAsync();
        if (rental is null) return null;

        var movie = await _movies.Query().AsNoTracking()
            .Where(m => m.Id == rental.MovieId)
            .Select(m => new { m.Name, GenreName = m.Genre!.Name })
            .FirstOrDefaultAsync();

        return new RentalDetailsVm(rental.Id, rental.MovieId, movie?.Name ?? $"Film #{rental.MovieId} (supprimé)", movie?.GenreName,
                                   rental.CustomerId, rental.CustomerName, rental.CustomerEmail, rental.RentedAt);
    }

    public async Task<ServiceResult> ReturnAsync(int rentalId)
    {
        var rental = await _rentals.GetByIdAsync(rentalId);
        if (rental is null) return ServiceResult.Fail("Location introuvable.");

        var movie = await _movies.GetByIdAsync(rental.MovieId);

        _rentals.Remove(rental);
        await _uow.SaveRentalAsync();
        if (movie is null) return ServiceResult.Ok();

        movie.IsAvailable = true;
        try
        {
            await _uow.SaveCatalogAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Retour du film {MovieId} : catalogue non mis à jour, compensation", movie.Id);
            await _rentals.AddAsync(new Rental { MovieId = rental.MovieId, CustomerId = rental.CustomerId, RentedAt = rental.RentedAt });
            await _uow.SaveRentalAsync();
            return ServiceResult.Fail("Le retour n'a pas pu être enregistré. La location est conservée.");
        }
    }

    public async Task<List<RentalListItemVm>> GetAllAsync()
    {
        var rentals = await _rentals.Query().AsNoTracking()
            .OrderByDescending(r => r.RentedAt)
            .Select(r => new { r.Id, r.MovieId, CustomerName = r.Customer!.Name, r.RentedAt })
            .ToListAsync();

        var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));
        return rentals
            .Select(r => new RentalListItemVm(r.Id, r.MovieId, Title(titles, r.MovieId), r.CustomerName, r.RentedAt))
            .ToList();
    }

    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Query().AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        return await WithTitlesAsync(rentals);
    }

    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var rentals = await _rentals.Query().AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        return await WithTitlesAsync(rentals);
    }

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        var titles = await GetTitlesAsync(counts.Select(c => c.MovieId));
        return counts.Select(c => new MostRentedMovieVm(c.MovieId, Title(titles, c.MovieId), c.Count)).ToList();
    }

    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        return await _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync() =>
        await _customers.Query()
            .Select(c => c.Rentals.Count())
            .AverageAsync(n => (double?)n) ?? 0;

    private async Task<List<RentalHistoryItemVm>> WithTitlesAsync(List<Rental> rentals)
    {
        var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));
        return rentals
            .Select(r => new RentalHistoryItemVm(r.Id, r.MovieId, Title(titles, r.MovieId), r.RentedAt))
            .ToList();
    }

    private Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        return _movies.Query()
            .Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);
    }

    private static string Title(Dictionary<int, string> titles, int movieId) =>
        titles.TryGetValue(movieId, out var title) ? title : $"Film #{movieId} (supprimé)";
}
