using System.Net;
using System.Net.Mail;

namespace CateringApp.Services
{
    public record OrderItemInfo(string ItemName, int Quantity, decimal UnitPrice, decimal SubTotal);

    public class EmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly IConfiguration _config;
        private readonly LogService _logService;

        public EmailService(ILogger<EmailService> logger, IConfiguration config, LogService logService)
        {
            _logger = logger;
            _config = config;
            _logService = logService;
        }

        private async Task SendEmailAsync(string toEmail, string subject, string body, bool isHtml = false)
        {
            var host     = _config["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
            var port     = int.Parse(_config["EmailSettings:SmtpPort"] ?? "587");
            var sender   = _config["EmailSettings:SenderEmail"]!;
            var password = _config["EmailSettings:SenderPassword"]!;
            var name     = _config["EmailSettings:SenderName"] ?? "Yummy-Yey";

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(sender, password),
                EnableSsl   = true
            };

            var message = new MailMessage
            {
                From       = new MailAddress(sender, name),
                Subject    = subject,
                Body       = body,
                IsBodyHtml = isHtml
            };
            message.To.Add(toEmail);

            await client.SendMailAsync(message);
        }

        public async Task Send2faCodeAsync(string toEmail, string code)
        {
            var subject = "Yummy-Yey Giriş Doğrulama Kodu";
            var body    = $"Giriş doğrulama kodunuz: {code}\n\n" +
                          $"Bu kod 10 dakika geçerlidir.\n" +
                          $"Bu kodu kimseyle paylaşmayın.\n\n" +
                          $"— Yummy-Yey";
            try
            {
                await SendEmailAsync(toEmail, subject, body);
                _logger.LogInformation("[EMAIL] 2FA kodu gönderildi → {Email}", toEmail);
                try { await _logService.LogAsync("EmailSent", $"Email sent to {toEmail} — {subject}"); } catch { }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[EMAIL] 2FA kodu gönderilemedi → {Email}", toEmail);
                try { await _logService.LogAsync("EmailFailed", $"Email failed to {toEmail}: {ex.Message}", "Error"); } catch { }
            }
        }

        public async Task SendOrderConfirmationAsync(
            string toEmail, string customerName, int orderId, decimal totalAmount, string catererName)
        {
            var subject = $"Sipariş Onayı — #{orderId:D6}";
            var body    = $"Sayın {customerName},\n\n" +
                          $"{catererName} işletmesine verdiğiniz #{orderId:D6} numaralı " +
                          $"siparişiniz alındı.\n" +
                          $"Toplam tutar: ₺{totalAmount:N2}\n\n" +
                          $"Siparişiniz en kısa sürede hazırlanacaktır.\n" +
                          $"İyi yemekler dileriz!\n\n" +
                          $"— Yummy-Yey";
            try
            {
                await SendEmailAsync(toEmail, subject, body);
                _logger.LogInformation("[EMAIL] Sipariş onayı gönderildi → {Email}", toEmail);
                try { await _logService.LogAsync("EmailSent", $"Email sent to {toEmail} — {subject}"); } catch { }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[EMAIL] Sipariş onayı gönderilemedi → {Email}", toEmail);
                try { await _logService.LogAsync("EmailFailed", $"Email failed to {toEmail}: {ex.Message}", "Error"); } catch { }
            }
        }

        public async Task SendOrderNotificationsAsync(
            string customerEmail, string customerName,
            string catererEmail, string catererName,
            int orderId, DateTime orderDate, decimal totalAmount,
            IReadOnlyList<OrderItemInfo> items)
        {
            var orderCode = $"YY-{orderId:D6}";
            var dateStr   = orderDate.ToString("dd MMM yyyy HH:mm");

            // Build shared items table rows
            var rows = new System.Text.StringBuilder();
            foreach (var item in items)
            {
                rows.Append($@"
                <tr>
                  <td style='padding:10px 16px;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;border-bottom:1px solid #e8e4dc;'>{System.Net.WebUtility.HtmlEncode(item.ItemName)}</td>
                  <td style='padding:10px 16px;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;border-bottom:1px solid #e8e4dc;text-align:center;'>×{item.Quantity}</td>
                  <td style='padding:10px 16px;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;border-bottom:1px solid #e8e4dc;text-align:right;'>₺{item.UnitPrice:N2}</td>
                  <td style='padding:10px 16px;font-family:Georgia,serif;font-size:14px;font-weight:700;color:#1a1a1a;border-bottom:1px solid #e8e4dc;text-align:right;'>₺{item.SubTotal:N2}</td>
                </tr>");
            }

            string BuildTable(string rows) => $@"
<table style='width:100%;border-collapse:collapse;margin:20px 0;'>
  <thead>
    <tr style='background:#1a1a1a;'>
      <th style='padding:10px 16px;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#f8f6f1;text-align:left;'>Item</th>
      <th style='padding:10px 16px;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#f8f6f1;text-align:center;'>Qty</th>
      <th style='padding:10px 16px;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#f8f6f1;text-align:right;'>Unit Price</th>
      <th style='padding:10px 16px;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#f8f6f1;text-align:right;'>Subtotal</th>
    </tr>
  </thead>
  <tbody>{rows}</tbody>
  <tfoot>
    <tr style='background:#f0ede6;border-top:3px double #0a0a0a;'>
      <td colspan='3' style='padding:12px 16px;font-family:Georgia,serif;font-size:12px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#1a1a1a;'>Total</td>
      <td style='padding:12px 16px;font-family:Georgia,serif;font-size:16px;font-weight:700;color:#1a1a1a;text-align:right;'>₺{totalAmount:N2}</td>
    </tr>
  </tfoot>
</table>";

            string Wrap(string inner) => $@"<!DOCTYPE html><html><body style='margin:0;padding:0;background:#f0ede6;font-family:Georgia,serif;'>
<div style='max-width:620px;margin:32px auto;background:#ffffff;border:2px solid #0a0a0a;'>
  <div style='background:#0a0a0a;padding:20px 32px;text-align:center;'>
    <div style='font-family:Georgia,serif;font-size:22px;font-weight:700;color:#f8f6f1;letter-spacing:0.05em;'>Yummy-Yey</div>
    <div style='font-family:Georgia,serif;font-size:9px;font-weight:700;letter-spacing:0.2em;text-transform:uppercase;color:#c8c8c8;margin-top:4px;'>Premium Catering Marketplace</div>
  </div>
  <div style='padding:32px;'>
    {inner}
  </div>
  <div style='padding:16px 32px;border-top:1px solid #c8c8c8;text-align:center;'>
    <p style='font-family:Georgia,serif;font-size:11px;font-style:italic;color:#c8c8c8;margin:0;'>This is an automated notification from Yummy-Yey. No reply needed.</p>
  </div>
</div>
</body></html>";

            // ── CUSTOMER EMAIL ──────────────────────────────────────────
            var customerSubject = $"Order Confirmed — {orderCode}";
            var customerInner   = $@"
<p style='font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.15em;text-transform:uppercase;color:#6a6a6a;margin:0 0 6px;'>Order Confirmation</p>
<h2 style='font-family:Georgia,serif;font-size:22px;font-weight:700;color:#1a1a1a;margin:0 0 20px;'>Your order is confirmed, {System.Net.WebUtility.HtmlEncode(customerName)}!</h2>
<table style='width:100%;border-collapse:collapse;margin-bottom:20px;'>
  <tr>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;width:40%;'>Order Code</td>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:14px;font-weight:700;color:#1a1a1a;'>{orderCode}</td>
  </tr>
  <tr>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;'>Date</td>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;'>{dateStr}</td>
  </tr>
  <tr>
    <td style='padding:10px 0;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;'>Caterer</td>
    <td style='padding:10px 0;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;'>{System.Net.WebUtility.HtmlEncode(catererName)}</td>
  </tr>
</table>
<p style='font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#1a1a1a;margin:0 0 8px;'>Order Items</p>
{BuildTable(rows.ToString())}
<p style='font-family:Georgia,serif;font-size:14px;font-style:italic;color:#3a3a3a;margin:20px 0 0;line-height:1.7;'>Your order is being prepared. Thank you for choosing Yummy-Yey!</p>";

            try
            {
                await SendEmailAsync(customerEmail, customerSubject, Wrap(customerInner), isHtml: true);
                _logger.LogInformation("[EMAIL] Order notification sent to customer → {Email}", customerEmail);
                try { await _logService.LogAsync("EmailSent", $"Email sent to {customerEmail} — {customerSubject}"); } catch { }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[EMAIL] Customer order notification failed → {Email}", customerEmail);
                try { await _logService.LogAsync("EmailFailed", $"Email failed to {customerEmail}: {ex.Message}", "Error"); } catch { }
            }

            // ── CATERER EMAIL ───────────────────────────────────────────
            if (!string.IsNullOrEmpty(catererEmail))
            {
                var catererSubject = $"New Order Received — {orderCode}";
                var catererInner   = $@"
<p style='font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.15em;text-transform:uppercase;color:#6a6a6a;margin:0 0 6px;'>New Order</p>
<h2 style='font-family:Georgia,serif;font-size:22px;font-weight:700;color:#1a1a1a;margin:0 0 20px;'>You have a new order!</h2>
<table style='width:100%;border-collapse:collapse;margin-bottom:20px;'>
  <tr>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;width:40%;'>Order Code</td>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:14px;font-weight:700;color:#1a1a1a;'>{orderCode}</td>
  </tr>
  <tr>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;'>Date</td>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;'>{dateStr}</td>
  </tr>
  <tr>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;'>Customer</td>
    <td style='padding:10px 0;border-bottom:1px solid #e8e4dc;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;'>{System.Net.WebUtility.HtmlEncode(customerName)}</td>
  </tr>
  <tr>
    <td style='padding:10px 0;font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#6a6a6a;'>Customer Email</td>
    <td style='padding:10px 0;font-family:Georgia,serif;font-size:14px;color:#1a1a1a;'>{System.Net.WebUtility.HtmlEncode(customerEmail)}</td>
  </tr>
</table>
<p style='font-family:Georgia,serif;font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#1a1a1a;margin:0 0 8px;'>Order Items</p>
{BuildTable(rows.ToString())}
<p style='font-family:Georgia,serif;font-size:14px;font-style:italic;color:#3a3a3a;margin:20px 0 0;line-height:1.7;'>Please prepare this order and update the status in your dashboard.</p>";

                try
                {
                    await SendEmailAsync(catererEmail, catererSubject, Wrap(catererInner), isHtml: true);
                    _logger.LogInformation("[EMAIL] Order notification sent to caterer → {Email}", catererEmail);
                    try { await _logService.LogAsync("EmailSent", $"Email sent to {catererEmail} — {catererSubject}"); } catch { }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[EMAIL] Caterer order notification failed → {Email}", catererEmail);
                    try { await _logService.LogAsync("EmailFailed", $"Email failed to {catererEmail}: {ex.Message}", "Error"); } catch { }
                }
            }
        }
    }
}