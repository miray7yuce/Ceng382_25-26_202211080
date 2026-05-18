using System.ComponentModel.DataAnnotations;

namespace CateringApp.Models.ViewModels
{
    public class RatingSubmitViewModel
    {
        [Required]
        public int OrderId { get; set; }

        [Required]
        public int CatererId { get; set; }

        [Required, Range(1, 5, ErrorMessage = "Please select 1 to 5 stars.")]
        public int Score { get; set; }

        [MaxLength(500, ErrorMessage = "Comment cannot exceed 500 characters.")]
        public string? Comment { get; set; }
    }
}
