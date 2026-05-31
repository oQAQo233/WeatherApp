using System;

namespace WeatherApp.Models
{
    public class WeatherData
    {
        public string CityName { get; set; } = string.Empty;
        public double TemperatureKelvin { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string ConditionIcon { get; set; } = string.Empty;
        public int Humidity { get; set; }
        public double WindSpeed { get; set; }
        public string AlertLevel { get; set; } = "Green"; // Green, Yellow, Orange, Red
        public DateTime LastUpdated { get; set; }
        public string Description { get; set; } = string.Empty;
        public double FeelsLike { get; set; }
        public int Pressure { get; set; }
        public int Visibility { get; set; }
        public List<HourlyForecast> HourlyForecasts { get; set; } = new();
    }
}