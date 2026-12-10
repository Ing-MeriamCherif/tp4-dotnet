using Cinema.Models;
using Cinema.Services;
using Cinema.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

[Authorize(Roles = IdentitySeeder.AdminRole)]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;

    public CustomerController(ICustomerService customers) => _customers = customers;

    public async Task<IActionResult> Index(bool tracking = false)
    {
        var (customers, query) = await _customers.GetWithIncludeAsync(tracking);
        ViewData["Query"] = query;
        return View(customers);
    }

    public async Task<IActionResult> Projection()
    {
        var (customers, query) = await _customers.GetProjectionAsync();
        ViewData["Query"] = query;
        return View(customers);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Memberships = await _customers.GetMembershipSelectListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            ViewBag.Memberships = await _customers.GetMembershipSelectListAsync();
            return View(c);
        }

        await _customers.CreateAsync(c);
        return RedirectToAction(nameof(Index));
    }
}
