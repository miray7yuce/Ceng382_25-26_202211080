using CateringApp.Data;
using CateringApp.Models.Entities;

namespace CateringApp.Services
{
    public class LogService
    {
        private readonly AppDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LogService(AppDbContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogAsync(string action, string? details = null, string? userId = null, string level = "Info")
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
            _db.Logs.Add(new Log
            {
                UserId = userId,
                Action = action,
                Details = details,
                IpAddress = ip,
                Level = level,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
    }
}
