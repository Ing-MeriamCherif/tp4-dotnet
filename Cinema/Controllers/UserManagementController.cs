using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

[Authorize(Roles = IdentitySeeder.AdminRole)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _users;

    public UserManagementController(UserManager<ApplicationUser> users) => _users = users;

    public async Task<IActionResult> Index()
    {
        var users = await _users.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync();

        var items = new List<UserListItemVm>();
        foreach (var u in users)
            items.Add(new UserListItemVm(u.Email ?? u.UserName ?? u.Id, u.City, u.CustomerId, await _users.GetRolesAsync(u)));

        return View(items);
    }
}
