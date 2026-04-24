using System.Text.Json;
using CateringApp.Models.ViewModels;

namespace CateringApp.Services
{
    public class CartService
    {
        private const string CartSessionKey = "Cart";
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CartService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ISession Session => _httpContextAccessor.HttpContext!.Session;

        public CartViewModel GetCart()
        {
            var json = Session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(json))
                return new CartViewModel();
            return JsonSerializer.Deserialize<CartViewModel>(json) ?? new CartViewModel();
        }

        public void SaveCart(CartViewModel cart)
        {
            Session.SetString(CartSessionKey, JsonSerializer.Serialize(cart));
        }

        public void AddItem(CartItem item)
        {
            var cart = GetCart();
            var existing = cart.Items.FirstOrDefault(i => i.Key == item.Key);
            if (existing != null)
                existing.Quantity += item.Quantity;
            else
                cart.Items.Add(item);
            SaveCart(cart);
        }

        public void UpdateQuantity(string key, int quantity)
        {
            var cart = GetCart();
            var item = cart.Items.FirstOrDefault(i => i.Key == key);
            if (item == null) return;
            if (quantity <= 0)
                cart.Items.Remove(item);
            else
                item.Quantity = quantity;
            SaveCart(cart);
        }

        public void RemoveItem(string key)
        {
            var cart = GetCart();
            cart.Items.RemoveAll(i => i.Key == key);
            SaveCart(cart);
        }

        public void ClearCart() => Session.Remove(CartSessionKey);

        public int GetTotalItems() => GetCart().TotalItems;
    }
}
