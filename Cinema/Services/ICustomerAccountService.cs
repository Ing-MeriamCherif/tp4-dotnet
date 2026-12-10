using Cinema.Models;

namespace Cinema.Services;

public interface ICustomerAccountService
{
    Task<int> EnsureCustomerAsync(ApplicationUser user, string? displayName = null);
    Task<int?> GetCustomerIdAsync(string userId);
}
