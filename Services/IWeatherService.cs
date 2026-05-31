using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    public interface IWeatherService
    {
        Task<WeatherData> GetWeatherByCityAsync(string city);
        Task<WeatherData> GetWeatherByCoordinatesAsync(double lat, double lon);
    }
}