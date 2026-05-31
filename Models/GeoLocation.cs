using System;

namespace WeatherApp.Models
{
    public class GeoLocation
    {
        public string Status { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string CountryCode { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string RegionName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Zip { get; set; } = string.Empty;
        public double Lat { get; set; }
        public double Lon { get; set; }
        public string Timezone { get; set; } = string.Empty;
        public string ISP { get; set; } = string.Empty;
        public string Org { get; set; } = string.Empty;
        public string AS { get; set; } = string.Empty;
        public string Query { get; set; } = string.Empty;
    }
}