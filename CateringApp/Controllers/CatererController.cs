using CateringApp.Data;
using CateringApp.Models.Entities;
using CateringApp.Models.Settings;
using CateringApp.Models.ViewModels;
using CateringApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CateringApp.Controllers
{
    [Authorize(Roles = "Caterer")]
    public class CatererController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly GoogleMapsService _mapsService;
        private readonly GoogleMapsSettings _mapsSettings;
        private readonly LogService _logService;

        public CatererController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            GoogleMapsService mapsService,
            IOptions<GoogleMapsSettings> mapsSettings,
            LogService logService)
        {
            _context = context;
            _userManager = userManager;
            _mapsService = mapsService;
            _mapsSettings = mapsSettings.Value;
            _logService = logService;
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

            var orders = await _context.Orders
                .Where(o => o.CatererId == caterer.Id)
                .ToListAsync();

            var ratings = await _context.Ratings
                .Where(r => r.CatererId == caterer.Id && r.MenuItemId == null)
                .ToListAsync();

            ViewData["BrowserApiKey"]    = _mapsSettings.BrowserApiKey;
            ViewData["TotalOrders"]      = orders.Count;
            ViewData["DeliveredOrders"]  = orders.Count(o => o.Status == OrderStatus.Delivered);
            ViewData["TotalRevenue"]     = orders.Sum(o => o.TotalAmount);
            ViewData["AverageRating"]    = ratings.Any() ? ratings.Average(r => (double)r.Score) : 0.0;
            ViewData["RatingCount"]      = ratings.Count;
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

            // Geocode the address and store coordinates (non-critical — caterer is created regardless)
            if (!string.IsNullOrWhiteSpace(model.Address))
            {
                var coords = await _mapsService.GeocodeAsync(model.Address);
                if (coords.HasValue)
                {
                    caterer.Latitude = coords.Value.Lat;
                    caterer.Longitude = coords.Value.Lng;
                    user!.Latitude = coords.Value.Lat;
                    user!.Longitude = coords.Value.Lng;
                    await _context.SaveChangesAsync();
                    await _userManager.UpdateAsync(user!);
                }
            }

            var setupIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _logService.LogAsync("CatererCreated",
                $"CatererId:{caterer.Id} | Name:{caterer.BusinessName}",
                "Info", user!.Id, setupIp);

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

            string? imageUrl = null;
            if (model.Image != null && model.Image.Length > 0)
                imageUrl = await SaveMenuImageAsync(model.Image);

            var menuItem = new MenuItem
            {
                CatererId = caterer.Id,
                Name = model.Name,
                Description = model.Description,
                BasePrice = model.BasePrice,
                IsAvailable = model.IsAvailable,
                ImageUrl = imageUrl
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
                IsAvailable = item.IsAvailable,
                ExistingImageUrl = item.ImageUrl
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

            if (model.Image != null && model.Image.Length > 0)
                item.ImageUrl = await SaveMenuImageAsync(model.Image);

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

        // POST /Caterer/UpdateOrderStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus status)
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers.FirstOrDefaultAsync(c => c.UserId == user!.Id);
            if (caterer == null) return RedirectToAction("Setup");

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.CatererId == caterer.Id);
            if (order != null)
            {
                order.Status = status;
                order.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                var statusIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                await _logService.LogAsync("OrderUpdated",
                    $"Order #{orderId} status changed to {status}",
                    "Info", user!.Id, statusIp);
                TempData["Success"] = $"Order #YY-{orderId:D5} status updated to {status}.";
            }

            return RedirectToAction("Orders");
        }

        // GET /Caterer/Orders
        public async Task<IActionResult> Orders()
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers
                .FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null) return RedirectToAction("Setup");

            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.MenuItem)
                .Where(o => o.CatererId == caterer.Id)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        // GET /Caterer/Ratings
        public async Task<IActionResult> Ratings()
        {
            var user = await _userManager.GetUserAsync(User);
            var caterer = await _context.Caterers
                .Include(c => c.Ratings.OrderByDescending(r => r.CreatedAt))
                    .ThenInclude(r => r.User)
                .Include(c => c.Ratings)
                    .ThenInclude(r => r.Order)
                .FirstOrDefaultAsync(c => c.UserId == user!.Id);

            if (caterer == null)
                return RedirectToAction("Setup");

            return View(caterer);
        }

        private async Task<string> SaveMenuImageAsync(IFormFile file)
        {
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "menu");
            Directory.CreateDirectory(uploadsDir);
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsDir, fileName);
            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);
            return $"/uploads/menu/{fileName}";
        }
    }
}