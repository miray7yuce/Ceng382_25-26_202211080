using CateringApp.Data;
using CateringApp.Models.Entities;
using CateringApp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CateringApp.Controllers
{
    [Authorize(Roles = "Caterer")]
    public class CatererController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CatererController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET /Caterer/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers
                .Include(c => c.MenuItems)
                .FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            return View(caterer);
        }

        // GET /Caterer/Setup
        [HttpGet]
        public IActionResult Setup()
        {
            return View();
        }

        // POST /Caterer/Setup
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Setup(CatererSetupViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            // Prevent duplicate caterer profile
            var existing = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);
            if (existing != null)
                return RedirectToAction("Dashboard");

            var caterer = new Caterer
            {
                UserId = user!.Id,
                BusinessName = model.BusinessName,
                Description = model.Description,
                Address = model.Address,
                IsApproved = true // Auto-approve for this lab stage
            };

            _context.Caterers.Add(caterer);
            await _context.SaveChangesAsync();

            return RedirectToAction("Dashboard");
        }

        // GET /Caterer/Menu
        public async Task<IActionResult> Menu()
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers
                .Include(c => c.MenuItems)
                .FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            return View(caterer.MenuItems.ToList());
        }

        // GET /Caterer/CreateMenuItem
        [HttpGet]
        public async Task<IActionResult> CreateMenuItem()
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            return View(new MenuItemCreateViewModel());
        }

        // POST /Caterer/CreateMenuItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMenuItem(MenuItemCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            var menuItem = new MenuItem
            {
                CatererId = caterer.Id,
                Name = model.Name,
                Description = model.Description,
                BasePrice = model.BasePrice,
                IsAvailable = model.IsAvailable
            };

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{menuItem.Name}' menüye eklendi.";
            return RedirectToAction("Menu");
        }

        // GET /Caterer/EditMenuItem/5
        [HttpGet]
        public async Task<IActionResult> EditMenuItem(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            var item = await _context.MenuItems
                .FirstOrDefaultAsync(m => m.Id == id && m.CatererId == caterer.Id);

            if (item == null)
                return NotFound();

            var model = new MenuItemEditViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                BasePrice = item.BasePrice,
                IsAvailable = item.IsAvailable
            };

            return View(model);
        }

        // POST /Caterer/EditMenuItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMenuItem(MenuItemEditViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            var item = await _context.MenuItems
                .FirstOrDefaultAsync(m => m.Id == model.Id && m.CatererId == caterer.Id);

            if (item == null)
                return NotFound();

            item.Name = model.Name;
            item.Description = model.Description;
            item.BasePrice = model.BasePrice;
            item.IsAvailable = model.IsAvailable;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{item.Name}' güncellendi.";
            return RedirectToAction("Menu");
        }

        // POST /Caterer/DeleteMenuItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            var item = await _context.MenuItems
                .FirstOrDefaultAsync(m => m.Id == id && m.CatererId == caterer.Id);

            if (item != null)
            {
                _context.MenuItems.Remove(item);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"'{item.Name}' silindi.";
            }

            return RedirectToAction("Menu");
        }
    }
}