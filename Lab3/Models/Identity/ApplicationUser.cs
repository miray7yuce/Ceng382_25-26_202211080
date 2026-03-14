using Microsoft.AspNetCore.Identity;

namespace Lab3.Models.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }

        public byte[] ProfilePhoto { get; set; }

        public string ProfilePhotoContentType { get; set; }
    }
}