namespace CateringApp.Models.Entities
{
    public class ChatMessage
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string SenderId { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public Order? Order { get; set; }
    }
}
