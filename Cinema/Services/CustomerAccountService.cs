using Cinema.Models;
using Cinema.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public class CustomerAccountService : ICustomerAccountService
{
    private const int DefaultMembershipTypeId = 1;

    private readonly UserManager<ApplicationUser> _users;
    private readonly IGenericRepository<Customer> _customers;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<CustomerAccountService> _logger;

    public CustomerAccountService(UserManager<ApplicationUser> users, IGenericRepository<Customer> customers,
                                  IUnitOfWork uow, ILogger<CustomerAccountService> logger)
    {
        _users = users;
        _customers = customers;
        _uow = uow;
        _logger = logger;
    }

    public async Task<int> EnsureCustomerAsync(ApplicationUser user, string? displayName = null)
    {
        if (user.CustomerId is int existingId && await _customers.Query().AnyAsync(c => c.Id == existingId))
            return existingId;

        var email = user.Email ?? user.UserName ?? "";
        var customer = await _customers.Query()
            .Where(c => c.Email != null && c.Email.ToLower() == email.ToLower())
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (customer is null)
        {
            customer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(displayName) ? email : displayName.Trim(),
                Email = email,
                MembershipTypeId = DefaultMembershipTypeId,
            };
            await _customers.AddAsync(customer);
            await _uow.SaveRentalAsync();
            _logger.LogInformation("Client {CustomerId} créé pour l'utilisateur {UserId}", customer.Id, user.Id);
        }

        user.CustomerId = customer.Id;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
            _logger.LogWarning("CustomerId {CustomerId} non enregistré sur l'utilisateur {UserId} : il sera retrouvé par e-mail",
                               customer.Id, user.Id);

        return customer.Id;
    }

    public async Task<int?> GetCustomerIdAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        return user is null ? null : await EnsureCustomerAsync(user);
    }
}
