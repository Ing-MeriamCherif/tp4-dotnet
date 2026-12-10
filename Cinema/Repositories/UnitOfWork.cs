using Cinema.Data;

namespace Cinema.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;

    public UnitOfWork(CatalogDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public Task<int> SaveCatalogAsync(CancellationToken ct = default) => _catalog.SaveChangesAsync(ct);
    public Task<int> SaveRentalAsync(CancellationToken ct = default) => _rental.SaveChangesAsync(ct);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var count = 0;
        if (_catalog.ChangeTracker.HasChanges()) count += await _catalog.SaveChangesAsync(ct);
        if (_rental.ChangeTracker.HasChanges()) count += await _rental.SaveChangesAsync(ct);
        return count;
    }

    public int TrackedRentalEntities => _rental.ChangeTracker.Entries().Count();
}
