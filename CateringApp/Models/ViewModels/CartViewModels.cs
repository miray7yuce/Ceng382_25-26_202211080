using System.Text.Json.Serialization;

namespace CateringApp.Models.ViewModels
{
    public class CartSelectedOption
    {
        public int OptionId { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public string OptionName { get; set; } = string.Empty;
        public decimal PriceModifier { get; set; }
    }

    public class CartItem
    {
        public string Key { get; set; } = string.Empty;
        public int MenuItemId { get; set; }
        public string MenuItemName { get; set; } = string.Empty;
        public int CatererId { get; set; }
        public string CatererName { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal BasePrice { get; set; }
        public List<CartSelectedOption> SelectedOptions { get; set; } = new();

        [JsonIgnore]
        public decimal UnitPrice => BasePrice + SelectedOptions.Sum(o => o.PriceModifier);

        [JsonIgnore]
        public decimal SubTotal => UnitPrice * Quantity;

        public static string GenerateKey(int menuItemId, IEnumerable<int> optionIds)
        {
            var sorted = optionIds.OrderBy(x => x).Select(x => x.ToString());
            return $"{menuItemId}-{string.Join("-", sorted)}";
        }
    }

    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new();

        [JsonIgnore]
        public decimal TotalAmount => Items.Sum(i => i.SubTotal);

        [JsonIgnore]
        public int TotalItems => Items.Sum(i => i.Quantity);

        [JsonIgnore]
        public bool IsEmpty => !Items.Any();
    }

    public class AddToCartViewModel
    {
        public int MenuItemId { get; set; }
        public string MenuItemName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal BasePrice { get; set; }
        public int CatererId { get; set; }
        public string CatererName { get; set; } = string.Empty;
        public List<CustomizationGroupViewModel> CustomizationGroups { get; set; } = new();
    }

    public class CustomizationGroupViewModel
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public bool IsMultiSelect { get; set; }
        public List<CustomizationOptionViewModel> Options { get; set; } = new();
    }

    public class CustomizationOptionViewModel
    {
        public int OptionId { get; set; }
        public string OptionName { get; set; } = string.Empty;
        public decimal PriceModifier { get; set; }
        public bool IsRemovable { get; set; }
    }
}
