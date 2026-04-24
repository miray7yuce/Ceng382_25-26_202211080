using CateringApp.Data;
using CateringApp.Models.ViewModels;
using CateringApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CateringApp.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly AppDbContext _db;
        private readonly CartService _cartService;

        public CartController(AppDbContext db, CartService cartService)
        {
            _db = db;
            _cartService = cartService;
        }

        public IActionResult Index()
        {
            var cart = _cartService.GetCart();
            return View(cart);
        }

        // GET: /Cart/Add/5
        public async Task<IActionResult> Add(int id)
        {
            var item = await _db.MenuItems
                .Include(m => m.Caterer)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.Options)
                .FirstOrDefaultAsync(m => m.Id == id && m.IsAvailable);

            if (item == null) return NotFound();

            var vm = new AddToCartViewModel
            {
                MenuItemId = item.Id,
                MenuItemName = item.Name,
                Description = item.Description,
                BasePrice = item.BasePrice,
                CatererId = item.CatererId,
                CatererName = item.Caterer?.BusinessName ?? "Bilinmiyor",
                CustomizationGroups = item.CustomizationGroups.Select(g => new CustomizationGroupViewModel
                {
                    GroupId = g.Id,
                    GroupName = g.GroupName,
                    IsRequired = g.IsRequired,
                    IsMultiSelect = g.IsMultiSelect,
                    Options = g.Options.Select(o => new CustomizationOptionViewModel
                    {
                        OptionId = o.Id,
                        OptionName = o.OptionName,
                        PriceModifier = o.PriceModifier,
                        IsRemovable = o.IsRemovable
                    }).ToList()
                }).ToList()
            };

            return View(vm);
        }

        // POST: /Cart/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int menuItemId, int quantity, int[]? selectedOptionIds)
        {
            if (quantity < 1) quantity = 1;

            var item = await _db.MenuItems
                .Include(m => m.Caterer)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.Options)
                .FirstOrDefaultAsync(m => m.Id == menuItemId && m.IsAvailable);

            if (item == null) return NotFound();

            selectedOptionIds ??= Array.Empty<int>();

            // Enforce single caterer per cart
            var cart = _cartService.GetCart();
            if (!cart.IsEmpty && cart.Items[0].CatererId != item.CatererId)
            {
                TempData["CartWarning"] = $"Sepetinizde {cart.Items[0].CatererName} işletmesine ait ürünler var. " +
                    "Farklı bir işletmeden ürün eklemek için sepeti temizleyin.";
                return RedirectToAction(nameof(Index));
            }

            // Build selected options list
            var allOptions = item.CustomizationGroups.SelectMany(g => g.Options).ToList();
            var selectedOptions = allOptions
                .Where(o => selectedOptionIds.Contains(o.Id))
                .Select(o => new CartSelectedOption
                {
                    OptionId = o.Id,
                    GroupName = o.Group.GroupName,
                    OptionName = o.OptionName,
                    PriceModifier = o.PriceModifier
                }).ToList();

            var cartItem = new CartItem
            {
                Key = CartItem.GenerateKey(menuItemId, selectedOptionIds),
                MenuItemId = item.Id,
                MenuItemName = item.Name,
                CatererId = item.CatererId,
                CatererName = item.Caterer?.BusinessName ?? "Bilinmiyor",
                Quantity = quantity,
                BasePrice = item.BasePrice,
                SelectedOptions = selectedOptions
            };

            _cartService.AddItem(cartItem);

            TempData["CartSuccess"] = $"\"{item.Name}\" sepete eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(string key, int quantity)
        {
            _cartService.UpdateQuantity(key, quantity);
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(string key)
        {
            _cartService.RemoveItem(key);
            TempData["CartSuccess"] = "Ürün sepetten kaldırıldı.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            _cartService.ClearCart();
            TempData["CartSuccess"] = "Sepet temizlendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Cart/Checkout
        public IActionResult Checkout()
        {
            var cart = _cartService.GetCart();
            if (cart.IsEmpty)
            {
                TempData["CartWarning"] = "Ödemeye geçmek için sepetinizde ürün olmalıdır.";
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction("Index", "Payment");
        }
    }
}
