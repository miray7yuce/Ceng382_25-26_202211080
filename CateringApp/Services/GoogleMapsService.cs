using System.Globalization;
using System.Text.Json;
using CateringApp.Models.Settings;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CateringApp.Services
{
    public class GoogleMapsService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly GoogleMapsSettings _settings;
        private readonly LogService _logService;
        private readonly IMemoryCache _cache;

        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

        public GoogleMapsService(
            IHttpClientFactory httpFactory,
            IOptions<GoogleMapsSettings> settings,
            LogService logService,
            IMemoryCache cache)
        {
            _httpFactory = httpFactory;
            _settings    = settings.Value;
            _logService  = logService;
            _cache       = cache;
        }

        // Batch: one API call for all destinations, each pair cached individually.
        public async Task<IList<(double DistanceKm, string Duration)?>> GetDistancesBatchAsync(
            double originLat, double originLng, IList<(double Lat, double Lng)> destinations)
        {
            if (destinations.Count == 0)
                return Array.Empty<(double, string)?>();

            var results     = new (double DistanceKm, string Duration)?[destinations.Count];
            var missIndices = new List<int>();

            for (int i = 0; i < destinations.Count; i++)
            {
                var key = CacheKey(originLat, originLng, destinations[i].Lat, destinations[i].Lng);
                if (_cache.TryGetValue(key, out (double DistanceKm, string Duration)? hit))
                    results[i] = hit;
                else
                    missIndices.Add(i);
            }

            if (missIndices.Count == 0)
                return results;

            var origin  = Coord(originLat, originLng);
            var destStr = string.Join("|", missIndices.Select(i =>
                Coord(destinations[i].Lat, destinations[i].Lng)));

            var url = "https://maps.googleapis.com/maps/api/distancematrix/json" +
                      $"?origins={Uri.EscapeDataString(origin)}" +
                      $"&destinations={Uri.EscapeDataString(destStr)}" +
                      $"&key={_settings.ServerApiKey}";

            try
            {
                var http     = _httpFactory.CreateClient("GoogleMaps");
                var response = await http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);

                var elements = doc.RootElement
                    .GetProperty("rows")[0]
                    .GetProperty("elements");

                for (int ei = 0; ei < missIndices.Count; ei++)
                {
                    var origIdx = missIndices[ei];
                    var element = elements[ei];

                    (double DistanceKm, string Duration)? result = null;
                    if (element.GetProperty("status").GetString() == "OK")
                    {
                        var meters   = element.GetProperty("distance").GetProperty("value").GetDouble();
                        var duration = element.GetProperty("duration").GetProperty("text").GetString() ?? "";
                        result = (meters / 1000.0, duration);
                    }

                    results[origIdx] = result;
                    var key = CacheKey(originLat, originLng, destinations[origIdx].Lat, destinations[origIdx].Lng);
                    _cache.Set(key, result, CacheTtl);
                }
            }
            catch (Exception ex)
            {
                await TryLogAsync("GoogleMapsDistanceBatchError", ex.Message);
                // missing indices stay null — callers treat null as "no distance"
            }

            return results;
        }

        // Single pair — used by PaymentController. Checks cache first.
        public async Task<(double DistanceKm, string Duration)?> GetDistanceAsync(
            double originLat, double originLng, double destLat, double destLng)
        {
            var key = CacheKey(originLat, originLng, destLat, destLng);
            if (_cache.TryGetValue(key, out (double DistanceKm, string Duration)? cached))
                return cached;

            var origin = Coord(originLat, originLng);
            var dest   = Coord(destLat,   destLng);
            var url    = "https://maps.googleapis.com/maps/api/distancematrix/json" +
                         $"?origins={origin}&destinations={dest}&key={_settings.ServerApiKey}";

            try
            {
                var http     = _httpFactory.CreateClient("GoogleMaps");
                var response = await http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);

                var element = doc.RootElement
                    .GetProperty("rows")[0]
                    .GetProperty("elements")[0];

                if (element.GetProperty("status").GetString() != "OK")
                {
                    _cache.Set(key, ((double DistanceKm, string Duration)?)null, CacheTtl);
                    return null;
                }

                var meters   = element.GetProperty("distance").GetProperty("value").GetDouble();
                var duration = element.GetProperty("duration").GetProperty("text").GetString() ?? "";
                (double DistanceKm, string Duration)? result = (meters / 1000.0, duration);
                _cache.Set(key, result, CacheTtl);
                return result;
            }
            catch (Exception ex)
            {
                await TryLogAsync("GoogleMapsDistanceError", ex.Message);
                return null;
            }
        }

        // Returns geocoded (lat, lng) for an address string, or null on failure.
        public async Task<(double Lat, double Lng)?> GeocodeAsync(string address)
        {
            var encoded = Uri.EscapeDataString(address);
            var url     = "https://maps.googleapis.com/maps/api/geocode/json" +
                          $"?address={encoded}&key={_settings.ServerApiKey}";

            try
            {
                var http     = _httpFactory.CreateClient("GoogleMaps");
                var response = await http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);

                if (doc.RootElement.GetProperty("status").GetString() != "OK")
                    return null;

                var location = doc.RootElement
                    .GetProperty("results")[0]
                    .GetProperty("geometry")
                    .GetProperty("location");

                return (location.GetProperty("lat").GetDouble(),
                        location.GetProperty("lng").GetDouble());
            }
            catch (Exception ex)
            {
                await TryLogAsync("GoogleMapsGeocodeError", ex.Message);
                return null;
            }
        }

        // Cache key rounded to 3 decimal places (~111 m grid).
        private static string CacheKey(double oLat, double oLng, double dLat, double dLng) =>
            string.Format(CultureInfo.InvariantCulture,
                "dist_{0:F3}_{1:F3}_{2:F3}_{3:F3}",
                Math.Round(oLat, 3), Math.Round(oLng, 3),
                Math.Round(dLat, 3), Math.Round(dLng, 3));

        private static string Coord(double lat, double lng) =>
            $"{lat.ToString("G", CultureInfo.InvariantCulture)},{lng.ToString("G", CultureInfo.InvariantCulture)}";

        private async Task TryLogAsync(string action, string message)
        {
            try { await _logService.LogAsync(action, message, level: "Error"); }
            catch { /* never let logging failures surface */ }
        }
    }
}
