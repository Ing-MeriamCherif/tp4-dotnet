using Cinema.Data;
using Cinema.Models;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public record RentalResult(bool Success, string? Error = null)
{
    public static RentalResult Ok() => new(true);
    public static RentalResult Fail(string error) => new(false, error);
}

public class RentalService
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;

    public RentalService(CatalogDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return RentalResult.Fail("Client introuvable.");

        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null) return RentalResult.Fail("Film introuvable.");
        if (!movie.IsAvailable) return RentalResult.Fail("Ce film est déjà loué.");

        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Conflit de concurrence sur le film {MovieId} : location refusée", movieId);
            return RentalResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");
        }

        try
        {
            _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _rental.SaveChangesAsync();
            return RentalResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Location du film {MovieId} non enregistrée : compensation", movieId);

            movie.IsAvailable = true;
            try
            {
                await _catalog.SaveChangesAsync();
            }
            catch (Exception cex)
            {
                _logger.LogCritical(cex, "Compensation impossible : film {MovieId} marqué loué sans location", movieId);
                return RentalResult.Fail("Erreur grave : la location a échoué et le film n'a pas pu être remis disponible.");
            }
            return RentalResult.Fail("La location n'a pas pu être enregistrée. Le film est toujours disponible.");
        }
    }

    public async Task<RentalResult> ReturnAsync(int rentalId)
    {
        var rental = await _rental.Rentals.FirstOrDefaultAsync(r => r.Id == rentalId);
        if (rental is null) return RentalResult.Fail("Location introuvable.");

        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == rental.MovieId);

        _rental.Rentals.Remove(rental);
        await _rental.SaveChangesAsync();

        if (movie is null) return RentalResult.Ok();

        movie.IsAvailable = true;
        try
        {
            await _catalog.SaveChangesAsync();
            return RentalResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Retour du film {MovieId} : catalogue non mis à jour, compensation", movie.Id);

            _rental.Rentals.Add(new Rental { MovieId = rental.MovieId, CustomerId = rental.CustomerId, RentedAt = rental.RentedAt });
            await _rental.SaveChangesAsync();
            return RentalResult.Fail("Le retour n'a pas pu être enregistré. La location est conservée.");
        }
    }
}
