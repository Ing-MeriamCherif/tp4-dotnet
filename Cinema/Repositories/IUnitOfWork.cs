namespace Cinema.Repositories;

public interface IUnitOfWork
{
    Task<int> SaveCatalogAsync(CancellationToken ct = default);
    Task<int> SaveRentalAsync(CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    int TrackedRentalEntities { get; }
}
