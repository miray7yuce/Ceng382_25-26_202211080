namespace CateringApp.Models.Entities
{
    public class Log
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public string Level { get; set; } = "Info"; // Info, Warning, Error
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}