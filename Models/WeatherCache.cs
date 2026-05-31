using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace WeatherApp.Models
{
    [XmlRoot("WeatherCache")]
    public class WeatherCache
    {
        public string LastCity { get; set; } = string.Empty;
        public List<CityWeatherData> Cities { get; set; } = new();
    }

    public class CityWeatherData
    {
        public string CityName { get; set; } = string.Empty;
        public WeatherData? Weather { get; set; }
    }
}