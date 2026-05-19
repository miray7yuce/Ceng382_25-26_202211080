using CateringApp.Data;
using CateringApp.Models.Entities;
using CateringApp.Models.ViewModels;
using CateringApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CateringApp.Controllers
{
    [Authorize]
    public class RatingController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly LogService _logService;

        public RatingController(AppDbContext db, UserManager<ApplicationUser> userManager, LogService logService)
        {
            _db = db;
            _userManager = userManager;
            _logService = logService;
        }

        // POST /Rating/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(RatingSubmitViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (!ModelState.IsValid)
            {
                TempData["RatingError"] = "Please select a star rating between 1 and 5.";
                return RedirectToAction("MyOrders", "Order");
            }

            // Verify the order belongs to this user and exists
            var order = await _db.Orders
                .Include(o => o.Ratings)
                .FirstOrDefaultAsync(o => o.Id == model.OrderId && o.UserId == user.Id);

            if (order == null)
            {
                TempData["RatingError"] = "Order not found.";
                return RedirectToAction("MyOrders", "Order");
            }

            // Only allow rating of delivered orders
            if (order.Status != OrderStatus.Delivered)
            {
                TempData["RatingError"] = "You can only review orders that have been delivered.";
                return RedirectToAction("MyOrders", "Order");
            }

            // Verify caterer matches the order
            if (order.CatererId != model.CatererId)
            {
                TempData["RatingError"] = "Invalid request.";
                return RedirectToAction("MyOrders", "Order");
            }

            // Prevent duplicate caterer rating for the same order (application-level guard)
            if (order.Ratings.Any(r => r.CatererId == model.CatererId && r.MenuItemId == null))
            {
                var dupIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                await _logService.LogAsync("RatingDuplicate",
                    $"OrderId:{model.OrderId} | CatererId:{model.CatererId}",
                    "Warning", user.Id, dupIp);
                TempData["RatingError"] = "You have already submitted a review for this order.";
                return RedirectToAction("MyOrders", "Order");
            }

            var rating = new Rating
            {
                UserId = user.Id,
                OrderId = model.OrderId,
                CatererId = model.CatererId,
                Score = model.Score,
                Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _db.Ratings.Add(rating);
            await _db.SaveChangesAsync();

            var ratingIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _logService.LogAsync("RatingSubmitted",
                $"User {user.Id} rated Order #{model.OrderId} with {model.Score} stars",
                "Info", user.Id, ratingIp);

            TempData["RatingSuccess"] = "Thank you for your review!";
            return RedirectToAction("MyOrders", "Order");
        }
    }
}
