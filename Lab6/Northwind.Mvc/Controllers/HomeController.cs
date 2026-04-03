using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Northwind.Mvc.Data;
using Northwind.Mvc.Models;

namespace Northwind.Mvc.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var contactInfos = await _db.ContactInfos
            .Include(c => c.Shipper)
            .ToListAsync();
        return View(contactInfos);
    }

    // Hard Delete
    public async Task<IActionResult> Delete(int id)
    {
        var contact = await _db.ContactInfos.FindAsync(id);
        if (contact != null)
        {
            _db.ContactInfos.Remove(contact);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction("Index");
    }

    // Soft Delete
    public async Task<IActionResult> Deactivate(int id)
    {
        var contact = await _db.ContactInfos.FindAsync(id);
        if (contact != null)
        {
            contact.IsActive = false;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction("Index");
    }

    // Edit (POST)
    [HttpPost]
    public async Task<IActionResult> Edit(int id, string email, string website, string phone, string address, string city, string country, string postalCode)
    {
        var contact = await _db.ContactInfos.FindAsync(id);
        if (contact != null)
        {
            contact.Email = email;
            contact.Website = website;
            contact.Phone = phone;
            contact.Address = address;
            contact.City = city;
            contact.Country = country;
            contact.PostalCode = postalCode;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction("Index");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}