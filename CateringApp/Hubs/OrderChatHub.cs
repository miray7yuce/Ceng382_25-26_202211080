using CateringApp.Data;
using CateringApp.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CateringApp.Hubs
{
    [Authorize]
    public class OrderChatHub : Hub
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderChatHub(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task JoinOrder(int orderId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
        }

        public async Task SendMessage(int orderId, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            var user = await _userManager.GetUserAsync(Context.User!);
            if (user == null) return;

            var order = await _db.Orders
                .Include(o => o.Caterer)
                .FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null) return;

            if (order.UserId != user.Id && order.Caterer?.UserId != user.Id) return;

            var chatMessage = new ChatMessage
            {
                OrderId    = orderId,
                SenderId   = user.Id,
                SenderName = user.FullName ?? user.UserName ?? "User",
                Message    = message.Trim(),
                SentAt     = DateTime.UtcNow
            };
            _db.ChatMessages.Add(chatMessage);
            await _db.SaveChangesAsync();

            await Clients.Group($"order-{orderId}").SendAsync(
                "ReceiveMessage",
                chatMessage.SenderName,
                chatMessage.Message,
                chatMessage.SentAt.ToString("HH:mm"),
                chatMessage.SenderId);
        }
    }
}
