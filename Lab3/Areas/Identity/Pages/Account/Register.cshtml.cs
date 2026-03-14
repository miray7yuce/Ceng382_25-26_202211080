using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using Lab3.Models.Identity;
using System.IO;
using System.Threading.Tasks;
using System.Linq;

namespace Lab3.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public RegisterModel(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty]
        public string FullName { get; set; } = "";

        [BindProperty]
        public string Email { get; set; } = "";

        [BindProperty]
        public string Password { get; set; } = "";

        [BindProperty]
        public string ConfirmPassword { get; set; } = "";

        [BindProperty]
        public IFormFile? ProfilePhoto { get; set; }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            Console.WriteLine("=== OnPostAsync tetiklendi ===");
            Console.WriteLine($"FullName: {FullName}");
            Console.WriteLine($"Email: {Email}");

            if (string.IsNullOrEmpty(FullName) || string.IsNullOrEmpty(Email) ||
                string.IsNullOrEmpty(Password) || string.IsNullOrEmpty(ConfirmPassword))
            {
                ModelState.AddModelError(string.Empty, "Tüm alanları doldurun.");
                return Page();
            }

            if (Password != ConfirmPassword)
            {
                ModelState.AddModelError(string.Empty, "Şifreler eşleşmiyor.");
                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Email,
                Email = Email,
                FullName = FullName
            };

            if (ProfilePhoto != null && ProfilePhoto.Length > 0)
            {
                using var ms = new MemoryStream();
                await ProfilePhoto.CopyToAsync(ms);
                user.ProfilePhoto = ms.ToArray();
                user.ProfilePhotoContentType = ProfilePhoto.ContentType;
            }

            var result = await _userManager.CreateAsync(user, Password);

            Console.WriteLine($"CreateAsync Succeeded: {result.Succeeded}");
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"Identity Hata: {error.Code} - {error.Description}");
            }

            if (result.Succeeded)
            {
                return RedirectToPage("/Index");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }
    }
}