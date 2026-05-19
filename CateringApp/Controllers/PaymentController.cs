using System.Text.Json;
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
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly AppDbContext _db;
        private readonly CartService _cartService;
        private readonly LogService _logService;
        private readonly EmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly GoogleMapsService _mapsService;
        private readonly GoogleMapsSettings _mapsSettings;
        private readonly PdfService _pdfService;

        public PaymentController(
            AppDbContext db,
            CartService cartService,
            LogService logService,
            EmailService emailService,
            UserManager<ApplicationUser> userManager,
            GoogleMapsService mapsService,
            IOptions<GoogleMapsSettings> mapsSettings,
            PdfService pdfService)
        {
            _db = db;
            _cartService = cartService;
            _logService = logService;
            _emailService = emailService;
            _userManager = userManager;
            _mapsService = mapsService;
            _mapsSettings = mapsSettings.Value;
            _pdfService = pdfService;
        }

        // GET: /Payment
        public async Task<IActionResult> Index()
        {
            var cart = _cartService.GetCart();
            if (cart.IsEmpty)
            {
                TempData["CartWarning"] = "Ödemeye geçmek için sepetinizde ürün olmalıdır.";
                return RedirectToAction("Index", "Cart");
            }

            var vm = new PaymentViewModel { Cart = cart };

            // Distance check between customer and caterer (non-blocking)
            var user = await _userManager.GetUserAsync(User);
            if (user?.Latitude.HasValue == true && user.Longitude.HasValue)
            {
                var catererId = cart.Items[0].CatererId;
                var caterer = await _db.Caterers.FindAsync(catererId);
                if (caterer != null && (caterer.Latitude != 0 || caterer.Longitude != 0))
                {
                    var dist = await _mapsService.GetDistanceAsync(
                        user.Latitude.Value, user.Longitude.Value,
                        caterer.Latitude, caterer.Longitude);

                    if (dist.HasValue)
                    {
                        vm.DistanceKm = Math.Round(dist.Value.DistanceKm, 1);
                        vm.DurationText = dist.Value.Duration;
                        vm.IsDistanceWarning = dist.Value.DistanceKm > _mapsSettings.MaxDeliveryDistanceKm;
                    }
                }
            }

            return View(vm);
        }

        // POST: /Payment/Process
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(PaymentViewModel model)
        {
            var cart = _cartService.GetCart();
            model.Cart = cart;

            if (cart.IsEmpty)
            {
                TempData["CartWarning"] = "Sepetiniz boş.";
                return RedirectToAction("Index", "Cart");
            }

            if (!ModelState.IsValid)
                return View("Index", model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // SIMULATION: accept any card
            var maskedCard = MaskCardNumber(model.CardNumber);

            // Determine caterer from cart
            var catererId = cart.Items[0].CatererId;

            // Create order
            var order = new Order
            {
                UserId = user.Id,
                CatererId = catererId,
                Status = OrderStatus.Pending,
                TotalAmount = cart.TotalAmount,
                DeliveryAddress = model.DeliveryAddress,
                CreatedAt = DateTime.UtcNow
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            // Create order items
            foreach (var cartItem in cart.Items)
            {
                var selectedOptionsJson = JsonSerializer.Serialize(
                    cartItem.SelectedOptions.Select(o => new { o.OptionId, o.OptionName, o.PriceModifier }));

                _db.OrderItems.Add(new OrderItem
                {
                    OrderId = order.Id,
                    MenuItemId = cartItem.MenuItemId,
                    Quantity = cartItem.Quantity,
                    UnitPrice = cartItem.UnitPrice,
                    SelectedOptions = selectedOptionsJson
                });
            }
            await _db.SaveChangesAsync();

            // Log the order and payment
            var payIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _logService.LogAsync("OrderCreated",
                $"Order #{order.Id} created by {user.Id}, total: ₺{order.TotalAmount:N2}",
                "Info", user.Id, payIp);
            await _logService.LogAsync("PaymentProcessed",
                $"Payment for Order #{order.Id} completed",
                "Info", user.Id, payIp);

            // Reload order with full data for email notifications
            var fullOrder = await _db.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.MenuItem)
                .Include(o => o.Caterer).ThenInclude(c => c.User)
                .FirstAsync(o => o.Id == order.Id);

            var catererEmail = fullOrder.Caterer?.User?.Email ?? "";
            var emailItems = fullOrder.OrderItems.Select(oi => new Services.OrderItemInfo(
                oi.MenuItem?.Name ?? "Ürün",
                oi.Quantity,
                oi.UnitPrice,
                oi.UnitPrice * oi.Quantity)).ToList();

            await _emailService.SendOrderNotificationsAsync(
                user.Email ?? "",
                user.FullName ?? user.UserName ?? "Müşteri",
                catererEmail,
                fullOrder.Caterer?.BusinessName ?? cart.Items[0].CatererName,
                order.Id,
                order.CreatedAt,
                order.TotalAmount,
                emailItems);

            // Build receipt view model and store in TempData
            var receiptItems = cart.Items.Select(i => new ReceiptItemViewModel
            {
                MenuItemName = i.MenuItemName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                SubTotal = i.SubTotal,
                SelectedOptionLabels = i.SelectedOptions
                    .Select(o => o.PriceModifier != 0
                        ? $"{o.OptionName} (+₺{o.PriceModifier:N2})"
                        : o.OptionName)
                    .ToList()
            }).ToList();

            var receipt = new ReceiptViewModel
            {
                OrderId = order.Id,
                OrderCode = $"YY-{order.Id:D6}",
                OrderDate = order.CreatedAt,
                CustomerName = user.FullName ?? user.UserName ?? "Müşteri",
                CustomerEmail = user.Email ?? "",
                DeliveryAddress = model.DeliveryAddress,
                CatererName = cart.Items[0].CatererName,
                Items = receiptItems,
                TotalAmount = order.TotalAmount,
                MaskedCardNumber = maskedCard
            };

            // Clear cart after successful payment
            _cartService.ClearCart();

            // Store receipt in TempData so Receipt page can access it once
            TempData["ReceiptJson"] = JsonSerializer.Serialize(receipt);

            return RedirectToAction(nameof(Receipt), new { orderId = order.Id });
        }

        // GET: /Payment/Receipt/5
        public async Task<IActionResult> Receipt(int orderId)
        {
            ReceiptViewModel? receipt = null;

            var json = TempData["ReceiptJson"] as string;
            if (!string.IsNullOrEmpty(json))
            {
                receipt = JsonSerializer.Deserialize<ReceiptViewModel>(json);
            }

            // If navigating directly (e.g., back button), rebuild from DB
            if (receipt == null)
            {
                var user = await _userManager.GetUserAsync(User);
                var order = await _db.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.MenuItem)
                    .Include(o => o.Caterer)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user!.Id);

                if (order == null) return NotFound();

                receipt = new ReceiptViewModel
                {
                    OrderId = order.Id,
                    OrderCode = $"YY-{order.Id:D6}",
                    OrderDate = order.CreatedAt,
                    CustomerName = user!.FullName ?? user.UserName ?? "Müşteri",
                    CustomerEmail = user.Email ?? "",
                    DeliveryAddress = order.DeliveryAddress ?? "",
                    CatererName = order.Caterer.BusinessName,
                    TotalAmount = order.TotalAmount,
                    Items = order.OrderItems.Select(oi =>
                    {
                        List<string> optLabels = new();
                        if (!string.IsNullOrEmpty(oi.SelectedOptions))
                        {
                            try
                            {
                                var opts = JsonSerializer.Deserialize<List<JsonElement>>(oi.SelectedOptions);
                                optLabels = opts?.Select(e =>
                                {
                                    var name = e.GetProperty("OptionName").GetString() ?? "";
                                    var price = e.GetProperty("PriceModifier").GetDecimal();
                                    return price != 0 ? $"{name} (+₺{price:N2})" : name;
                                }).ToList() ?? new();
                            }
                            catch { }
                        }
                        return new ReceiptItemViewModel
                        {
                            MenuItemName = oi.MenuItem?.Name ?? "Ürün",
                            Quantity = oi.Quantity,
                            UnitPrice = oi.UnitPrice,
                            SubTotal = oi.UnitPrice * oi.Quantity,
                            SelectedOptionLabels = optLabels
                        };
                    }).ToList()
                };
            }

            return View(receipt);
        }

        // GET: /Payment/Agreement/5
        public async Task<IActionResult> Agreement(int orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            var order = await _db.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Include(o => o.Caterer)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user!.Id);

            if (order == null) return NotFound();

            var receipt = new ReceiptViewModel
            {
                OrderId = order.Id,
                OrderCode = $"YY-{order.Id:D6}",
                OrderDate = order.CreatedAt,
                CustomerName = user!.FullName ?? user.UserName ?? "Müşteri",
                CustomerEmail = user.Email ?? "",
                DeliveryAddress = order.DeliveryAddress ?? "",
                CatererName = order.Caterer.BusinessName,
                TotalAmount = order.TotalAmount,
                Items = order.OrderItems.Select(oi => new ReceiptItemViewModel
                {
                    MenuItemName = oi.MenuItem?.Name ?? "Ürün",
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    SubTotal = oi.UnitPrice * oi.Quantity
                }).ToList()
            };

            return View(receipt);
        }

        // GET /Payment/ReceiptPdf/{orderId}
        public async Task<IActionResult> ReceiptPdf(int orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var order = await _db.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.MenuItem)
                .Include(o => o.Caterer)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user.Id);

            if (order == null) return NotFound();

            var data = new ReceiptPdfData(
                order.Id,
                $"YY-{order.Id:D6}",
                order.CreatedAt,
                user.FullName ?? user.UserName ?? "Customer",
                user.Email ?? "",
                order.Caterer?.BusinessName ?? "",
                order.Caterer?.Address,
                order.DeliveryAddress ?? "",
                order.Status.ToString(),
                order.TotalAmount,
                order.OrderItems.Select(oi => new PdfItemRow(
                    oi.MenuItem?.Name ?? "Item",
                    oi.Quantity,
                    oi.UnitPrice,
                    oi.UnitPrice * oi.Quantity,
                    ParseSelectedOptions(oi.SelectedOptions)
                )).ToList());

            var pdf = _pdfService.GenerateReceiptPdf(data);
            return File(pdf, "application/pdf", $"receipt-YY-{order.Id:D6}.pdf");
        }

        // GET /Payment/AgreementPdf/{orderId}
        public async Task<IActionResult> AgreementPdf(int orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var order = await _db.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.MenuItem)
                .Include(o => o.Caterer)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user.Id);

            if (order == null) return NotFound();

            var data = new AgreementPdfData(
                order.Id,
                $"YY-{order.Id:D6}",
                order.CreatedAt,
                user.FullName ?? user.UserName ?? "Customer",
                user.Email ?? "",
                order.Caterer?.BusinessName ?? "",
                order.DeliveryAddress ?? "",
                order.TotalAmount,
                order.OrderItems.Select(oi => new PdfItemRow(
                    oi.MenuItem?.Name ?? "Item",
                    oi.Quantity,
                    oi.UnitPrice,
                    oi.UnitPrice * oi.Quantity,
                    ParseSelectedOptions(oi.SelectedOptions)
                )).ToList());

            var pdf = _pdfService.GenerateAgreementPdf(data);
            return File(pdf, "application/pdf", $"agreement-YY-{order.Id:D6}.pdf");
        }

        private static string? ParseSelectedOptions(string? json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var opts = System.Text.Json.JsonSerializer.Deserialize<List<System.Text.Json.JsonElement>>(json);
                if (opts == null || opts.Count == 0) return null;
                return string.Join(", ", opts.Select(e =>
                {
                    var name  = e.GetProperty("OptionName").GetString() ?? "";
                    var price = e.GetProperty("PriceModifier").GetDecimal();
                    return price != 0 ? $"{name} (+₺{price:N2})" : name;
                }));
            }
            catch { return null; }
        }

        private static string MaskCardNumber(string cardNumber)
        {
            var digits = new string(cardNumber.Where(char.IsDigit).ToArray());
            if (digits.Length < 4) return "****";
            return $"**** **** **** {digits[^4..]}";
        }
    }
}
