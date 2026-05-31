using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    public class GeoLocationService : IGeoLocationService
    {
        private readonly HttpClient _httpClient;
        private const string ApiUrl = "http://ip-api.com/json/";
        private const string CacheFilePath = "location_cache.json";
        private static readonly TimeSpan CacheValidDuration = TimeSpan.FromHours(24);

        public GeoLocationService()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        }

        public async Task<GeoLocation> GetLocationAsync()
        {
            try
            {
                // Try to get fresh location
                var response = await _httpClient.GetStringAsync(ApiUrl);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<GeoLocation>(response, options);

                if (result == null || result.Status != "success")
                {
                    throw new Exception("Failed to get location - status not success");
                }

                // Cache the successful result
                await CacheLocationAsync(result);
                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GeoLocation error: {ex.Message}");

                // Try to use cached location
                var cached = await LoadCachedLocationAsync();
                if (cached != null)
                {
                    System.Diagnostics.Debug.WriteLine("Using cached location");
                    return cached;
                }

                // No cache available - return fail status (let caller handle)
                return new GeoLocation
                {
                    Status = "fail",
                    City = "",
                    RegionName = "",
                    Country = "",
                    CountryCode = ""
                };
            }
        }

        private async Task CacheLocationAsync(GeoLocation location)
        {
            try
            {
                var cacheData = new LocationCache
                {
                    Location = location,
                    CachedAt = DateTime.Now
                };
                var json = JsonSerializer.Serialize(cacheData);
                await File.WriteAllTextAsync(CacheFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to cache location: {ex.Message}");
            }
        }

        private async Task<GeoLocation?> LoadCachedLocationAsync()
        {
            try
            {
                if (!File.Exists(CacheFilePath))
                    return null;

                var json = await File.ReadAllTextAsync(CacheFilePath);
                var cacheData = JsonSerializer.Deserialize<LocationCache>(json);

                if (cacheData == null || cacheData.Location == null)
                    return null;

                // Check if cache is still valid
                if (DateTime.Now - cacheData.CachedAt > CacheValidDuration)
                    return null;

                return cacheData.Location;
            }
            catch
            {
                return null;
            }
        }

        private class LocationCache
        {
            public GeoLocation? Location { get; set; }
            public DateTime CachedAt { get; set; }
        }
    }
}