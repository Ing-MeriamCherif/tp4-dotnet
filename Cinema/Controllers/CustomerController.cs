using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db) => _db = db;

    public async Task<IActionResult> Index(bool tracking = false)
    {
        IQueryable<Customer> query = _db.Customers
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        if (!tracking) query = query.AsNoTracking();

        var sql = query.ToQueryString();
        var customers = await query.ToListAsync();

        ViewData["Query"] = new QueryInfo("Include", sql,
            _db.ChangeTracker.Entries().Count(), !tracking);
        return View(customers);
    }

    public async Task<IActionResult> Projection()
    {
        var query = _db.Customers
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

        ViewData["Query"] = new QueryInfo("Select → ViewModel", sql,
            _db.ChangeTracker.Entries().Count(), NoTracking: false);
        return View(customers);
    }

    public IActionResult Create()
    {
        LoadMemberships();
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

            LoadMemberships();
            return View(c);
        }

        _db.Customers.Add(c);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
