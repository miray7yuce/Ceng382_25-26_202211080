using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Lab3.Models.ViewModels.Account
{
    public class RegisterInputModel
    {
        [Required]
        public string FullName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required, DataType(DataType.Password)]
        public string Password { get; set; }

        [Required, DataType(DataType.Password), Compare("Password")]
        public string ConfirmPassword { get; set; }

        public IFormFile? ProfilePhoto { get; set; }
    }
}