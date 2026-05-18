namespace CateringApp.Models.Settings
{
    public class GoogleMapsSettings
    {
        public string ServerApiKey { get; set; } = string.Empty;
        public string BrowserApiKey { get; set; } = string.Empty;
        public double MaxDeliveryDistanceKm { get; set; } = 50.0;
    }
}
