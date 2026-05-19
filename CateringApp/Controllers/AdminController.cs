using CateringApp.Data;
using CateringApp.Models.Entities;
using CateringApp.Models.Settings;
using CateringApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CateringApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly GoogleMapsSettings _mapsSettings;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly LogService _logService;

        public AdminController(
            AppDbContext context,
            IOptions<GoogleMapsSettings> mapsSettings,
            UserManager<ApplicationUser> userManager,
            LogService logService)
        {
            _context = context;
            _mapsSettings = mapsSettings.Value;
            _userManager = userManager;
            _logService = logService;
        }

        // GET /Admin
        public async Task<IActionResult> Index()
        {
            var caterers = await _context.Caterers
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            ViewData["BrowserApiKey"]   = _mapsSettings.BrowserApiKey;
            ViewData["TotalUsers"]      = await _userManager.Users.CountAsync();
            ViewData["TotalOrders"]     = await _context.Orders.CountAsync();
            ViewData["TotalRevenue"]    = await _context.Orders.SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
            ViewData["DeliveredOrders"] = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Delivered);

            return View(caterers);
        }

        // GET /Admin/Users
        public async Task<IActionResult> Users(string? search)
        {
            var query = _userManager.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(u =>
                    (u.Email != null && u.Email.ToLower().Contains(s)) ||
                    u.FullName.ToLower().Contains(s));
            }

            var list = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();

            var roles = new Dictionary<string, IList<string>>();
            foreach (var u in list)
                roles[u.Id] = await _userManager.GetRolesAsync(u);

            ViewData["UserRoles"] = roles;
            ViewData["Search"] = search;
            return View(list);
        }

        // GET /Admin/Caterers
        public async Task<IActionResult> Caterers(string? search, bool? approved)
        {
            var query = _context.Caterers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(c =>
                    c.BusinessName.ToLower().Contains(s) ||
                    (c.Address != null && c.Address.ToLower().Contains(s)));
            }
            if (approved.HasValue)
                query = query.Where(c => c.IsApproved == approved.Value);

            var list = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
            ViewData["Search"]   = search;
            ViewData["Approved"] = approved;
            return View(list);
        }

        // POST /Admin/ApproveCaterer
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCaterer(int id)
        {
            var caterer = await _context.Caterers.FindAsync(id);
            if (caterer != null)
            {
                caterer.IsApproved = true;
                await _context.SaveChangesAsync();
                var admin = await _userManager.GetUserAsync(User);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
                await _logService.LogAsync("CatererApproved",
                    $"Caterer {id} ({caterer.BusinessName}) approved by admin",
                    "Info", admin?.Id, ip);
                TempData["Success"] = $"'{caterer.BusinessName}' approved.";
            }
            return RedirectToAction("Caterers");
        }

        // POST /Admin/RevokeCaterer
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeCaterer(int id)
        {
            var caterer = await _context.Caterers.FindAsync(id);
            if (caterer != null)
            {
                caterer.IsApproved = false;
                await _context.SaveChangesAsync();
                var admin = await _userManager.GetUserAsync(User);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
                await _logService.LogAsync("CatererRevoked",
                    $"Caterer {id} ({caterer.BusinessName}) revoked by admin",
                    "Warning", admin?.Id, ip);
                TempData["Success"] = $"'{caterer.BusinessName}' revoked.";
            }
            return RedirectToAction("Caterers");
        }

        // GET /Admin/Orders
        public async Task<IActionResult> Orders(string? status, string? search)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.Caterer)
                .Include(o => o.OrderItems)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<OrderStatus>(status, true, out var s))
                query = query.Where(o => o.Status == s);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(o =>
                    o.Caterer.BusinessName.ToLower().Contains(term) ||
                    (o.User != null && o.User.FullName.ToLower().Contains(term)));
            }

            var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
            ViewData["Status"] = status;
            ViewData["Search"] = search;
            return View(orders);
        }

        // GET /Admin/Logs
        public async Task<IActionResult> Logs(string? level, string? actionFilter, string? search, int page = 1)
        {
            const int pageSize = 50;
            var query = _context.Logs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(level))
                query = query.Where(l => l.Level == level);
            if (!string.IsNullOrWhiteSpace(actionFilter))
                query = query.Where(l => l.Action.Contains(actionFilter));
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(l => l.Details != null && l.Details.Contains(search));

            var total = await query.CountAsync();
            var logs = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["Level"]      = level;
            ViewData["Action"]     = actionFilter;
            ViewData["Search"]     = search;
            ViewData["Page"]       = page;
            ViewData["TotalPages"] = (int)Math.Ceiling(total / (double)pageSize);
            ViewData["Total"]      = total;
            return View(logs);
        }
    }
}
