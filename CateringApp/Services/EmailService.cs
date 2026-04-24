using CateringApp.Data;
using CateringApp.Models.Entities;

namespace CateringApp.Services
{
    public class EmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly AppDbContext _db;

        public EmailService(ILogger<EmailService> logger, AppDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task SendOrderConfirmationAsync(
            string toEmail, string customerName, int orderId, decimal totalAmount, string catererName)
        {
            var subject = $"Sipariş Onayı — #{orderId:D6}";
            var body = $"Sayın {customerName}, {catererName} işletmesine verdiğiniz " +
                       $"#{orderId:D6} numaralı siparişiniz alındı. " +
                       $"Toplam tutar: ₺{totalAmount:N2}. " +
                       $"Siparişiniz en kısa sürede hazırlanacaktır. " +
                       $"İyi yemekler dileriz! — yummy-yey";

            // SIMULATION: log instead of sending real email
            _logger.LogInformation(
                "[EMAIL SİMÜLASYONU] To: {Email} | Subject: {Subject} | Body: {Body}",
                toEmail, subject, body);

            _db.Logs.Add(new Log
            {
                Action = "EmailSimulated",
                Details = $"To: {toEmail} | Subject: {subject} | OrderId: {orderId}",
                Level = "Info",
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
    }
}
