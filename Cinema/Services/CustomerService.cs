using Cinema.Models;
using Cinema.Repositories;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly IUnitOfWork _uow;

    public CustomerService(IGenericRepository<Customer> customers, IGenericRepository<MembershipType> memberships, IUnitOfWork uow)
    {
        _customers = customers;
        _memberships = memberships;
        _uow = uow;
    }

    public async Task<(List<Customer> Customers, QueryInfo Query)> GetWithIncludeAsync(bool tracking)
    {
        IQueryable<Customer> query = _customers.Query()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        if (!tracking) query = query.AsNoTracking();

        var sql = query.ToQueryString();
        var customers = await query.ToListAsync();
        return (customers, new QueryInfo("Include", sql, _uow.TrackedRentalEntities, !tracking));
    }

    public async Task<(List<CustomerListItemViewModel> Customers, QueryInfo Query)> GetProjectionAsync()
    {
        var query = _customers.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent,
            });

        var sql = query.ToQueryString();
        var customers = await query.ToListAsync();
        return (customers, new QueryInfo("Select → ViewModel", sql, _uow.TrackedRentalEntities, NoTracking: false));
    }

    public Task<List<SelectListItem>> GetMembershipSelectListAsync() =>
        _memberships.Query().AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToListAsync();

    public Task<List<SelectListItem>> GetCustomerSelectListAsync() =>
        _customers.Query().AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToListAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _uow.SaveRentalAsync();
    }
}
