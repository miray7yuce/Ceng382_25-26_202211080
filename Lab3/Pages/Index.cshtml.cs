using Microsoft.AspNetCore.Mvc.RazorPages;
using Lab3.Data;
using Lab3.Models.Identity;
using Lab3.Models.Media;
using System.Collections.Generic;
using System.Linq;

namespace Lab3.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public List<ApplicationUser> Users { get; set; } = new();
        public List<ImageModel> Images { get; set; } = new();

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public void OnGet()
        {
            Users = _context.Users.ToList();
            Images = _context.Images.ToList();
        }
    }
}