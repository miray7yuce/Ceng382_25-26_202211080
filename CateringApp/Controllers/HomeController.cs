using System.Diagnostics;
using CateringApp.Data;
using CateringApp.Models;
using CateringApp.Models.Entities;
using CateringApp.Models.Settings;
using CateringApp.Models.ViewModels;
using CateringApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CateringApp.Controllers
{
    public class HomeController : Controller
    {
        private const string SessionLatKey = "UserLat";
        private const string SessionLngKey = "UserLng";

        private readonly AppDbContext _context;
        private readonly GoogleMapsService _mapsService;
        private readonly GoogleMapsSettings _mapsSettings;

        public HomeController(AppDbContext context, GoogleMapsService mapsService, IOptions<GoogleMapsSettings> mapsSettings)
        {
            _context = context;
            _mapsService = mapsService;
            _mapsSettings = mapsSettings.Value;
        }

        public async Task<IActionResult> Index(double? lat, double? lng, double radiusKm = 10)
        {
            var (userLat, userLng) = ResolveUserLocation(lat, lng);
            var caterers = await LoadApprovedCaterersAsync();
            var results = await BuildCatererResultsAsync(caterers, userLat, userLng, radiusKm, filterByRadius: userLat.HasValue && userLng.HasValue);

            var topRatedDishes = await _context.MenuItems
                .Where(m => m.IsAvailable)
                .Select(m => new TopRatedDishViewModel
                {
                    Name = m.Name,
                    CatererName = m.Caterer.BusinessName,
                    CatererId = m.CatererId,
                    CatererCategory = m.Caterer.Category,
                    BasePrice = m.BasePrice,
                    AverageRating = m.Ratings.Any() ? m.Ratings.Average(r => (double)r.Score) : 0
                })
                .OrderByDescending(m => m.AverageRating)
                .ThenByDescending(m => m.BasePrice)
                .Take(10)
                .ToListAsync();

            var vm = new HomeIndexViewModel
            {
                Caterers = results,
                NearMeCaterers = GetNearestCaterers(results, 3),
                UserLat = userLat,
                UserLng = userLng,
                RadiusKm = radiusKm,
                IsFiltered = userLat.HasValue && userLng.HasValue,
                HasUserLocation = userLat.HasValue && userLng.HasValue,
                BrowserApiKey = _mapsSettings.BrowserApiKey,
                TopRatedDishes = topRatedDishes
            };

            return View(vm);
        }

        public async Task<IActionResult> Browse(string? q, string? city, double? lat, double? lng, double radiusKm = 50)
        {
            var (userLat, userLng) = ResolveUserLocation(lat, lng);
            var caterers = await LoadApprovedCaterersAsync();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLower();
                caterers = caterers.Where(c =>
                    c.BusinessName.ToLower().Contains(term) ||
                    (c.Category != null && c.Category.ToLower().Contains(term))
                ).ToList();
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                var cityTerm = city.Trim();
                caterers = caterers.Where(c =>
                    c.Address != null && c.Address.Contains(cityTerm, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            var results = await BuildCatererResultsAsync(
                caterers, userLat, userLng, radiusKm,
                filterByRadius: false);

            // Search with no location → alphabetical; with location → already sorted by distance
            if (!string.IsNullOrWhiteSpace(q) && !userLat.HasValue)
                results = results.OrderBy(r => r.Caterer.BusinessName).ToList();

            var vm = new HomeBrowseViewModel
            {
                Caterers = results,
                NearMeCaterers = GetNearestCaterers(results, 3),
                SearchQuery = q,
                City = city,
                UserLat = userLat,
                UserLng = userLng,
                RadiusKm = radiusKm,
                IsFiltered = userLat.HasValue && userLng.HasValue,
                HasUserLocation = userLat.HasValue && userLng.HasValue,
                BrowserApiKey = _mapsSettings.BrowserApiKey
            };

            return View(vm);
        }

        public async Task<IActionResult> CatererPage(int id)
        {
            var caterer = await _context.Caterers
                .Include(c => c.MenuItems.Where(m => m.IsAvailable))
                .Include(c => c.Ratings.OrderByDescending(r => r.CreatedAt))
                    .ThenInclude(r => r.User)
                .FirstOrDefaultAsync(c => c.Id == id && c.IsApproved);

            if (caterer == null) return NotFound();

            var catererLevelRatings = caterer.Ratings.Where(r => r.MenuItemId == null).ToList();
            var vm = new CatererPageViewModel
            {
                Caterer = caterer,
                AverageRating = catererLevelRatings.Any() ? catererLevelRatings.Average(r => (double)r.Score) : 0,
                RatingCount = catererLevelRatings.Count
            };

            return View(vm);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private (double? Lat, double? Lng) ResolveUserLocation(double? lat, double? lng)
        {
            if (lat.HasValue && lng.HasValue)
            {
                HttpContext.Session.SetString(SessionLatKey, lat.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                HttpContext.Session.SetString(SessionLngKey, lng.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return (lat, lng);
            }

            var sessionLat = HttpContext.Session.GetString(SessionLatKey);
            var sessionLng = HttpContext.Session.GetString(SessionLngKey);
            if (double.TryParse(sessionLat, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sLat) &&
                double.TryParse(sessionLng, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sLng))
            {
                return (sLat, sLng);
            }

            return (null, null);
        }

        private async Task<List<Caterer>> LoadApprovedCaterersAsync()
        {
            return await _context.Caterers
                .Include(c => c.MenuItems.Where(m => m.IsAvailable))
                .Include(c => c.Ratings)
                .Where(c => c.IsApproved)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        private async Task<List<CatererWithDistance>> BuildCatererResultsAsync(
            List<Caterer> caterers,
            double? userLat,
            double? userLng,
            double radiusKm,
            bool filterByRadius)
        {
            bool hasLocation = userLat.HasValue && userLng.HasValue;

            // One batch API call for all caterers that have coordinates.
            var distanceById = new Dictionary<int, (double DistanceKm, string Duration)?>();
            if (hasLocation)
            {
                var withCoords = caterers
                    .Where(c => c.Latitude != 0 || c.Longitude != 0)
                    .ToList();

                if (withCoords.Count > 0)
                {
                    var destinations = withCoords
                        .Select(c => (c.Latitude, c.Longitude))
                        .ToList();

                    var batchResults = await _mapsService.GetDistancesBatchAsync(
                        userLat!.Value, userLng!.Value, destinations);

                    for (int i = 0; i < withCoords.Count; i++)
                        distanceById[withCoords[i].Id] = batchResults[i];
                }
            }

            var results = new List<CatererWithDistance>();
            foreach (var caterer in caterers)
            {
                var clRatings = caterer.Ratings.Where(r => r.MenuItemId == null).ToList();
                double avgRating = clRatings.Any() ? clRatings.Average(r => (double)r.Score) : 0;

                double? distanceKm = null;
                string? duration   = null;

                if (hasLocation &&
                    distanceById.TryGetValue(caterer.Id, out var dist) &&
                    dist != null)
                {
                    distanceKm = dist.Value.DistanceKm; // raw value; view formats with F1
                    duration   = dist.Value.Duration;

                    if (filterByRadius && dist.Value.DistanceKm > radiusKm)
                        continue;
                }

                results.Add(new CatererWithDistance
                {
                    Caterer    = caterer,
                    DistanceKm = distanceKm,
                    Duration   = duration,
                    AverageRating = avgRating
                });
            }

            if (hasLocation)
            {
                results = results
                    .OrderBy(r => r.DistanceKm ?? double.MaxValue)
                    .ToList();
            }

            return results;
        }

        private static List<CatererWithDistance> GetNearestCaterers(List<CatererWithDistance> results, int count)
        {
            return results
                .Where(r => r.DistanceKm.HasValue)
                .OrderBy(r => r.DistanceKm)
                .Take(count)
                .ToList();
        }
    }
}
