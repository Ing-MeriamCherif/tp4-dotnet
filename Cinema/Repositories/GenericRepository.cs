using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> Set;

    public GenericRepository(IEnumerable<DbContext> contexts)
    {
        var owners = contexts.Where(c => c.Model.FindEntityType(typeof(T)) is not null).ToList();
        Context = owners.Count switch
        {
            1 => owners[0],
            0 => throw new InvalidOperationException($"Aucun DbContext enregistré ne contient l'entité {typeof(T).Name}."),
            _ => throw new InvalidOperationException($"L'entité {typeof(T).Name} est mappée dans plusieurs DbContext : utilisez un repository spécifique."),
        };
        Set = Context.Set<T>();
    }

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();
    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);
    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) => Set.AsNoTracking().Where(predicate).ToListAsync();
    public async Task AddAsync(T entity) => await Set.AddAsync(entity);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
    public IQueryable<T> Query() => Set;
}
