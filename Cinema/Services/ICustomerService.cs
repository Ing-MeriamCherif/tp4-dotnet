using Cinema.Models;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Cinema.Services;

public interface ICustomerService
{
    Task<(List<Customer> Customers, QueryInfo Query)> GetWithIncludeAsync(bool tracking);
    Task<(List<CustomerListItemViewModel> Customers, QueryInfo Query)> GetProjectionAsync();
    Task<List<SelectListItem>> GetMembershipSelectListAsync();
    Task<List<SelectListItem>> GetCustomerSelectListAsync();
    Task CreateAsync(Customer customer);
}
