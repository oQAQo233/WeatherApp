using System;

namespace WeatherApp.Models
{
    public class HourlyForecast
    {
        public DateTime DateTime { get; set; }
        public double TemperatureKelvin { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string ConditionIcon { get; set; } = string.Empty;
        public int Humidity { get; set; }
        public double WindSpeed { get; set; }
        public int Pop { get; set; } // Probability of precipitation
    }
}