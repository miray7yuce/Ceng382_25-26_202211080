using CateringApp.Data;
using CateringApp.Models.Entities;
using CateringApp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CateringApp.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET /Order/MyOrders
        public async Task<IActionResult> MyOrders()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var orders = await _db.Orders
                .Include(o => o.Caterer)
                .Include(o => o.OrderItems)
                .Include(o => o.Ratings)
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var vm = orders.Select(o => new OrderListItemViewModel
            {
                Order = o,
                HasCatererRating = o.Ratings.Any(r => r.CatererId == o.CatererId && r.MenuItemId == null),
                ExistingScore = o.Ratings
                    .FirstOrDefault(r => r.CatererId == o.CatererId && r.MenuItemId == null)?.Score
            }).ToList();

            return View(vm);
        }
    }
}
