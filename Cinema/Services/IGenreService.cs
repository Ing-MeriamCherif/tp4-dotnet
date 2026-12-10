using Cinema.Models;

namespace Cinema.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> RenameAsync(Guid id, string name);
    Task<ServiceResult> DeleteAsync(Guid id);
}
