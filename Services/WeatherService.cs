using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        // WeatherAPI.com - 国内访问友好
        // 请访问 https://www.weatherapi.com 注册获取免费 API Key
        private const string BaseUrl = "https://api.weatherapi.com/v1";
        private const string DefaultApiKey = "f80ad1a9bd2240cb87f63111263105"; // 请填写您的 API Key

        public WeatherService()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            _apiKey = Environment.GetEnvironmentVariable("WEATHERAPI_API_KEY") ?? DefaultApiKey;
        }

        public async Task<WeatherData> GetWeatherByCityAsync(string city)
        {
            var url = $"{BaseUrl}/current.json?key={_apiKey}&q={Uri.EscapeDataString(city)}&aqi=no";
            return await FetchWeatherAsync(url, city);
        }

        public async Task<WeatherData> GetWeatherByCoordinatesAsync(double lat, double lon)
        {
            var url = $"{BaseUrl}/current.json?key={_apiKey}&q={lat},{lon}&aqi=no";
            return await FetchWeatherAsync(url, $"{lat},{lon}");
        }

        private async Task<WeatherData> FetchWeatherAsync(string url, string city)
        {
            try
            {
                var response = await _httpClient.GetStringAsync(url);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                using var doc = JsonDocument.Parse(response);
                var root = doc.RootElement;

                // WeatherAPI returns error in "error" object
                if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
                {
                    var message = error.TryGetProperty("message", out var msg) ? msg.GetString() : "Unknown error";
                    throw new Exception($"API Error: {message}");
                }

                var current = root.GetProperty("current");
                var location = root.GetProperty("location");

                // WeatherAPI returns Celsius, convert to Kelvin
                var tempCelsius = current.TryGetProperty("temp_c", out var temp) ? temp.GetDouble() : 0;
                var feelsLikeCelsius = current.TryGetProperty("feelslike_c", out var feelsLike) ? feelsLike.GetDouble() : 0;

                var condition = current.TryGetProperty("condition", out var cond) ? cond.GetProperty("text").GetString() ?? "" : "";
                var conditionIcon = current.TryGetProperty("condition", out var cond2) ? cond2.GetProperty("icon").GetString() ?? "" : "";

                var weather = new WeatherData
                {
                    CityName = location.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                    TemperatureKelvin = tempCelsius + 273.15, // Celsius to Kelvin
                    FeelsLike = feelsLikeCelsius + 273.15,
                    Humidity = current.TryGetProperty("humidity", out var humidity) ? humidity.GetInt32() : 0,
                    Pressure = current.TryGetProperty("pressure_mb", out var pressure) ? (int)pressure.GetDouble() : 0,
                    Condition = condition,
                    Description = condition,
                    ConditionIcon = conditionIcon.Replace("//cdn.weatherapi.com", "https://cdn.weatherapi.com"), // Fix protocol
                    WindSpeed = current.TryGetProperty("wind_kph", out var windKph) ? windKph.GetDouble() / 3.6 : 0, // kph to m/s
                    Visibility = current.TryGetProperty("vis_km", out var visKm) ? (int)visKm.GetDouble() : 0, // km to m
                    LastUpdated = current.TryGetProperty("last_updated_epoch", out var epoch) && epoch.ValueKind == JsonValueKind.Number
                        ? DateTimeOffset.FromUnixTimeSeconds(epoch.GetInt64()).LocalDateTime
                        : DateTime.Now
                };

                weather.AlertLevel = DetermineAlertLevel(weather.Condition, "");

                // Get hourly forecast
                weather.HourlyForecasts = await GetHourlyForecastAsync(city);

                return weather;
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Network error: {ex.Message}");
                throw new Exception("网络连接失败，请检查网络设置", ex);
            }
            catch (JsonException ex)
            {
                System.Diagnostics.Debug.WriteLine($"JSON parse error: {ex.Message}");
                throw new Exception("数据解析失败", ex);
            }
        }

        private async Task<List<HourlyForecast>> GetHourlyForecastAsync(string city)
        {
            try
            {
                var url = $"{BaseUrl}/forecast.json?key={_apiKey}&q={Uri.EscapeDataString(city)}&days=1&aqi=no&alerts=no";
                var response = await _httpClient.GetStringAsync(url);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                using var doc = JsonDocument.Parse(response);
                var root = doc.RootElement;

                var forecasts = new List<HourlyForecast>();
                if (root.TryGetProperty("forecast", out var forecast) &&
                    forecast.TryGetProperty("forecastday", out var forecastday) &&
                    forecastday.ValueKind == System.Text.Json.JsonValueKind.Array &&
                    forecastday.GetArrayLength() > 0)
                {
                    var firstDay = forecastday[0];
                    if (firstDay.TryGetProperty("hour", out var hourArray) && hourArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var hour in hourArray.EnumerateArray())
                        {
                            var condition = hour.TryGetProperty("condition", out var cond) ? cond.GetProperty("text").GetString() ?? "" : "";
                            var conditionIcon = hour.TryGetProperty("condition", out var cond2) ? cond2.GetProperty("icon").GetString() ?? "" : "";
                            var tempCelsius = hour.TryGetProperty("temp_c", out var temp) ? temp.GetDouble() : 0;

                            var forecastItem = new HourlyForecast
                            {
                                DateTime = hour.TryGetProperty("time", out var time)
                                    ? DateTime.Parse(time.GetString() ?? DateTime.Now.ToString())
                                    : DateTime.Now,
                                TemperatureKelvin = tempCelsius + 273.15, // Celsius to Kelvin
                                Condition = condition,
                                ConditionIcon = conditionIcon.Replace("//cdn.weatherapi.com", "https://cdn.weatherapi.com"),
                                Humidity = hour.TryGetProperty("humidity", out var hum) ? hum.GetInt32() : 0,
                                WindSpeed = hour.TryGetProperty("wind_kph", out var windKph) ? windKph.GetDouble() / 3.6 : 0,
                                Pop = hour.TryGetProperty("chance_of_rain", out var pop) ? pop.GetInt32() : 0
                            };
                            forecasts.Add(forecastItem);
                        }
                    }
                }
                return forecasts;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Hourly forecast error: {ex.Message}");
                return new List<HourlyForecast>();
            }
        }

        private string DetermineAlertLevel(string condition, string description)
        {
            var cond = (condition + " " + description).ToLowerInvariant();

            // Red alert: severe conditions
            if (cond.Contains("thunderstorm") || cond.Contains("tornado") || cond.Contains("hurricane") ||
                cond.Contains("cyclone") || cond.Contains("typhoon") || cond.Contains("heavy rain") ||
                cond.Contains("heavy snow"))
                return "Red";

            // Orange alert: moderate severe
            if (cond.Contains("rain") || cond.Contains("snow") || cond.Contains("sleet") ||
                cond.Contains("hail") || cond.Contains("wind"))
                return "Orange";

            // Yellow alert: moderate conditions
            if (cond.Contains("fog") || cond.Contains("mist") || cond.Contains("haze") ||
                cond.Contains("cloudy") || cond.Contains("overcast"))
                return "Yellow";

            // Green: clear/default
            return "Green";
        }
    }
}