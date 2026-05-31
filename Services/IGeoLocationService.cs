using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    public interface IGeoLocationService
    {
        Task<GeoLocation> GetLocationAsync();
    }
}