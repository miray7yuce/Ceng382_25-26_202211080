using CateringApp.Data;
using CateringApp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CateringApp.Models.Entities;

namespace CateringApp.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ChatController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET /Chat/{orderId}
        public async Task<IActionResult> Index(int orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var order = await _db.Orders
                .Include(o => o.Caterer).ThenInclude(c => c!.User)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return NotFound();

            bool isCustomer = order.UserId == user.Id;
            bool isCaterer  = order.Caterer?.UserId == user.Id;

            if (!isCustomer && !isCaterer) return Forbid();

            string chatPartnerName;
            if (isCustomer)
            {
                chatPartnerName = order.Caterer?.BusinessName ?? "Caterer";
            }
            else
            {
                var customer = await _userManager.FindByIdAsync(order.UserId);
                chatPartnerName = customer?.FullName ?? customer?.UserName ?? "Customer";
            }

            var messages = await _db.ChatMessages
                .Where(m => m.OrderId == orderId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var vm = new ChatViewModel
            {
                OrderId         = orderId,
                OrderCode       = $"YY-{orderId:D6}",
                CurrentUserId   = user.Id,
                ChatPartnerName = chatPartnerName,
                Messages        = messages
            };

            return View(vm);
        }
    }
}
