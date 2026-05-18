using CateringApp.Models.Entities;

namespace CateringApp.Models.ViewModels
{
    public class HomeIndexViewModel
    {
        public List<CatererWithDistance> Caterers { get; set; } = new();
        public List<CatererWithDistance> NearMeCaterers { get; set; } = new();
        public double? UserLat { get; set; }
        public double? UserLng { get; set; }
        public double RadiusKm { get; set; } = 10;
        public bool IsFiltered { get; set; }
        public bool HasUserLocation { get; set; }
        public string BrowserApiKey { get; set; } = string.Empty;
        public List<TopRatedDishViewModel> TopRatedDishes { get; set; } = new();
    }

    public class HomeBrowseViewModel
    {
        public List<CatererWithDistance> Caterers { get; set; } = new();
        public List<CatererWithDistance> NearMeCaterers { get; set; } = new();
        public string? SearchQuery { get; set; }
        public string? City { get; set; }
        public double? UserLat { get; set; }
        public double? UserLng { get; set; }
        public double RadiusKm { get; set; } = 10;
        public bool IsFiltered { get; set; }
        public bool HasUserLocation { get; set; }
        public string BrowserApiKey { get; set; } = string.Empty;
    }

    public class CatererWithDistance
    {
        public Caterer Caterer { get; set; } = null!;
        public double? DistanceKm { get; set; }
        public string? Duration { get; set; }
        public double AverageRating { get; set; }
    }

    public class TopRatedDishViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string CatererName { get; set; } = string.Empty;
        public int CatererId { get; set; }
        public string? CatererCategory { get; set; }
        public decimal BasePrice { get; set; }
        public double AverageRating { get; set; }
    }

    public class CatererPageViewModel
    {
        public Caterer Caterer { get; set; } = null!;
        public double AverageRating { get; set; }
        public int RatingCount { get; set; }
    }

    public class OrderListItemViewModel
    {
        public Order Order { get; set; } = null!;
        public bool HasCatererRating { get; set; }
        public int? ExistingScore { get; set; }
    }
}
