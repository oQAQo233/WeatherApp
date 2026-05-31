using System;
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

        public GeoLocationService()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        }

        public async Task<GeoLocation> GetLocationAsync()
        {
            try
            {
                var response = await _httpClient.GetStringAsync(ApiUrl);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<GeoLocation>(response, options);

                if (result == null || result.Status != "success")
                {
                    throw new Exception("Failed to get location");
                }

                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GeoLocation error: {ex.Message}");
                // Return a default location (Beijing) when offline
                return new GeoLocation
                {
                    Status = "fail",
                    City = "Beijing",
                    RegionName = "Beijing",
                    Country = "China",
                    CountryCode = "CN"
                };
            }
        }
    }
}