using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    public interface ICacheService
    {
        Task<WeatherCache?> LoadCacheAsync();
        Task SaveCacheAsync(WeatherCache cache);
        Task<WeatherData?> GetCachedWeatherAsync(string city);
        Task SetCachedWeatherAsync(string city, WeatherData weather);
    }
}