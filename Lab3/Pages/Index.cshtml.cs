using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Lab3.Data;
using Lab3.Models.Identity;
using Lab3.Models.Media;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Lab3.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        // Max 5MB
        private const long MaxFileSize = 5 * 1024 * 1024;

        // İzin verilen MIME türleri
        private static readonly string[] AllowedContentTypes =
        {
            "image/jpeg",
            "image/png",
            "image/gif",
            "image/webp"
        };

        public List<ApplicationUser> Users { get; set; } = new();
        public List<ImageModel> Images { get; set; } = new();
        public List<ImageModel> CarouselImages { get; set; } = new();

        [BindProperty]
        public IFormFile? UploadFile { get; set; }

        public string? UploadError { get; set; }

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public void OnGet()
        {
            LoadData();
        }

        public async Task<IActionResult> OnPostUploadAsync()
        {
            // 1. Dosya var mı?
            if (UploadFile == null || UploadFile.Length == 0)
            {
                TempData["UploadError"] = "Please select a file.";
                return RedirectToPage();
            }

            // 2. Boyut kontrolü
            if (UploadFile.Length > MaxFileSize)
            {
                TempData["UploadError"] = "File size cannot exceed 5MB.";
                return RedirectToPage();
            }

            // 3. MIME türü whitelist kontrolü
            if (!AllowedContentTypes.Contains(UploadFile.ContentType.ToLower()))
            {
                TempData["UploadError"] = "Only JPEG, PNG, GIF and WebP images are allowed.";
                return RedirectToPage();
            }

            // 4. Magic byte kontrolü (gerçek dosya türü doğrulama)
            using var ms = new MemoryStream();
            await UploadFile.CopyToAsync(ms);
            var bytes = ms.ToArray();

            if (!IsValidImageBytes(bytes))
            {
                TempData["UploadError"] = "File content does not match a valid image format.";
                return RedirectToPage();
            }

            // 5. Dosya adı temizliği (path traversal engelleme)
            var rawName    = Path.GetFileNameWithoutExtension(UploadFile.FileName) ?? "upload";
            var extension  = Path.GetExtension(UploadFile.FileName) ?? "";
            var safeName   = string.Concat(
                rawName.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
            );
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "upload";
            var safeFileName = safeName + extension.ToLower();

            // 6. Kaydet
            var image = new ImageModel
            {
                FileName    = safeFileName,
                ContentType = UploadFile.ContentType,
                Data        = bytes
            };

            _context.Images.Add(image);
            await _context.SaveChangesAsync();

            return RedirectToPage();
        }

        // ── Magic byte doğrulaması ────────────────────────
        private static bool IsValidImageBytes(byte[] b)
        {
            if (b.Length < 4) return false;

            // JPEG: FF D8 FF
            if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
                return true;

            // PNG: 89 50 4E 47
            if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47)
                return true;

            // GIF: 47 49 46 38
            if (b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38)
                return true;

            // WebP: 52 49 46 46 .. .. .. .. 57 45 42 50
            if (b.Length >= 12 &&
                b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 &&
                b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50)
                return true;

            return false;
        }

        // ── Veri yükleme ──────────────────────────────────
        private void LoadData()
        {
            Users          = _context.Users.ToList();
            Images         = _context.Images.ToList();
            CarouselImages = GetCarouselImages();
        }

        private List<ImageModel> GetCarouselImages()
        {
            return _context.Images
                .OrderByDescending(x => x.Id)
                .Take(6)
                .ToList();
        }
    }
}