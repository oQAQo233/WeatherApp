using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Serialization;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    public class CacheService : ICacheService
    {
        private readonly string _cacheFilePath;
        private readonly XmlSerializer _serializer;

        public CacheService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var weatherAppFolder = Path.Combine(appDataPath, "WeatherApp");

            if (!Directory.Exists(weatherAppFolder))
            {
                Directory.CreateDirectory(weatherAppFolder);
            }

            _cacheFilePath = Path.Combine(weatherAppFolder, "cache.xml");
            _serializer = new XmlSerializer(typeof(WeatherCache));
        }

        public async Task<WeatherCache?> LoadCacheAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(_cacheFilePath))
                        return null;

                    using var reader = new FileStream(_cacheFilePath, FileMode.Open);
                    return _serializer.Deserialize(reader) as WeatherCache;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Cache load error: {ex.Message}");
                    // If cache is corrupted, delete it
                    try { File.Delete(_cacheFilePath); } catch { }
                    return null;
                }
            });
        }

        public async Task SaveCacheAsync(WeatherCache cache)
        {
            await Task.Run(() =>
            {
                try
                {
                    using var writer = new FileStream(_cacheFilePath, FileMode.Create);
                    _serializer.Serialize(writer, cache);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Cache save error: {ex.Message}");
                }
            });
        }

        public async Task<WeatherData?> GetCachedWeatherAsync(string city)
        {
            var cache = await LoadCacheAsync();
            return cache?.Cities.FirstOrDefault(c =>
                c.CityName.Equals(city, StringComparison.OrdinalIgnoreCase))?.Weather;
        }

        public async Task SetCachedWeatherAsync(string city, WeatherData weather)
        {
            var cache = await LoadCacheAsync() ?? new WeatherCache();

            var existing = cache.Cities.FirstOrDefault(c =>
                c.CityName.Equals(city, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.Weather = weather;
            }
            else
            {
                cache.Cities.Add(new CityWeatherData { CityName = city, Weather = weather });
            }

            cache.LastCity = city;
            await SaveCacheAsync(cache);
        }
    }
}