using System.ComponentModel.DataAnnotations;

namespace CateringApp.Models.ViewModels
{
    public class PaymentViewModel
    {
        [Required(ErrorMessage = "Kart sahibi adı zorunludur.")]
        [Display(Name = "Kart Sahibi Adı")]
        public string CardHolderName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kart numarası zorunludur.")]
        [RegularExpression(@"^\d{4}[\s\-]?\d{4}[\s\-]?\d{4}[\s\-]?\d{4}$",
            ErrorMessage = "Geçerli bir 16 haneli kart numarası girin.")]
        [Display(Name = "Kart Numarası")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Son kullanma tarihi zorunludur.")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "AA/YY formatında girin.")]
        [Display(Name = "Son Kullanma (AA/YY)")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV zorunludur.")]
        [RegularExpression(@"^\d{3,4}$", ErrorMessage = "3 veya 4 haneli CVV girin.")]
        [Display(Name = "CVV")]
        public string Cvv { get; set; } = string.Empty;

        [Required(ErrorMessage = "Teslimat adresi zorunludur.")]
        [MinLength(10, ErrorMessage = "Lütfen tam adresi girin.")]
        [Display(Name = "Teslimat Adresi")]
        public string DeliveryAddress { get; set; } = string.Empty;

        public CartViewModel Cart { get; set; } = new();

        // Populated when both customer and caterer coordinates are known
        public double? DistanceKm { get; set; }
        public string? DurationText { get; set; }
        public bool IsDistanceWarning { get; set; }
    }

    public class ReceiptViewModel
    {
        public int OrderId { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string DeliveryAddress { get; set; } = string.Empty;
        public string CatererName { get; set; } = string.Empty;
        public List<ReceiptItemViewModel> Items { get; set; } = new();
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; } = "Ödeme Onaylandı";
        public string MaskedCardNumber { get; set; } = string.Empty;
    }

    public class ReceiptItemViewModel
    {
        public string MenuItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
        public List<string> SelectedOptionLabels { get; set; } = new();
    }
}
