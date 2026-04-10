namespace CateringApp.Models.Entities
{
    public class Rating
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int OrderId { get; set; }

        public int? MenuItemId { get; set; }
        public int? CatererId { get; set; }

        public int Score { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationUser User { get; set; } = null!;
        public Order Order { get; set; } = null!;
        public MenuItem? MenuItem { get; set; }
        public Caterer? Caterer { get; set; }
    }
}