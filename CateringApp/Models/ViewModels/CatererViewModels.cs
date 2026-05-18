using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CateringApp.Models.ViewModels
{
    public class MenuItemCreateViewModel
    {
        [Required(ErrorMessage = "Menü adı zorunludur.")]
        [MaxLength(100)]
        [Display(Name = "Menü Adı")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Fiyat zorunludur.")]
        [Range(0.01, 99999.99, ErrorMessage = "Geçerli bir fiyat giriniz.")]
        [Display(Name = "Fiyat (₺)")]
        public decimal BasePrice { get; set; }

        [Display(Name = "Müsait mi?")]
        public bool IsAvailable { get; set; } = true;

        [Display(Name = "Görsel")]
        public IFormFile? Image { get; set; }
    }

    public class MenuItemEditViewModel : MenuItemCreateViewModel
    {
        public int Id { get; set; }
        public string? ExistingImageUrl { get; set; }
    }

    public class CatererSetupViewModel
    {
        [Required(ErrorMessage = "İşletme adı zorunludur.")]
        [MaxLength(150)]
        [Display(Name = "İşletme Adı")]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "İşletme Açıklaması")]
        public string? Description { get; set; }

        [MaxLength(200)]
        [Display(Name = "Adres")]
        public string? Address { get; set; }
    }
}