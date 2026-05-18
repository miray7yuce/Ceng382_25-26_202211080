using CateringApp.Models.Entities;

namespace CateringApp.Models.ViewModels
{
    public class ChatViewModel
    {
        public int OrderId { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public string CurrentUserId { get; set; } = string.Empty;
        public string ChatPartnerName { get; set; } = string.Empty;
        public List<ChatMessage> Messages { get; set; } = new();
    }
}
