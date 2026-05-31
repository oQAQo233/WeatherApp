using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WeatherApp.Models;
using WeatherApp.Services;

namespace WeatherApp.ViewModels
{
    public class CityManageViewModel : ViewModelBase
    {
        private readonly IWeatherService _weatherService;
        private string _userLocationCity;
        private string _newCityName = "";
        private bool _isLoading;

        public CityManageViewModel(string userLocationCity, ObservableCollection<CityItem> existingCities)
        {
            _weatherService = new WeatherService();
            _userLocationCity = userLocationCity;

            // Build the sorted city list (user location first)
            Cities = new ObservableCollection<CityItem>();

            // Add user location first if it exists in cities
            var userCity = existingCities.FirstOrDefault(c =>
                c.CityName.Equals(userLocationCity, StringComparison.OrdinalIgnoreCase));

            if (userCity != null)
            {
                var userCityItem = new CityItem
                {
                    CityName = userCity.CityName,
                    Weather = userCity.Weather,
                    IsUserLocation = true
                };
                Cities.Add(userCityItem);
            }
            else if (!string.IsNullOrEmpty(userLocationCity))
            {
                // Add user location even if not in the list yet
                var newUserCity = new CityItem
                {
                    CityName = userLocationCity,
                    IsUserLocation = true
                };
                Cities.Add(newUserCity);
            }

            // Add other cities (excluding user location)
            foreach (var city in existingCities.Where(c =>
                !c.CityName.Equals(userLocationCity, StringComparison.OrdinalIgnoreCase)))
            {
                Cities.Add(new CityItem
                {
                    CityName = city.CityName,
                    Weather = city.Weather,
                    IsUserLocation = false
                });
            }

            AddCityCommand = new AsyncRelayCommand(AddCityAsync, () => !string.IsNullOrWhiteSpace(NewCityName));
            DeleteCityCommand = new RelayCommand(DeleteCity);
            SelectCityCommand = new RelayCommand(SelectCity);
        }

        public ObservableCollection<CityItem> Cities { get; }

        public string UserLocationCity
        {
            get => _userLocationCity;
            set => SetProperty(ref _userLocationCity, value);
        }

        public string NewCityName
        {
            get => _newCityName;
            set => SetProperty(ref _newCityName, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public event Action<CityItem>? CitySelected;
        public event Action<string>? CityAdded;

        public ICommand AddCityCommand { get; }
        public ICommand DeleteCityCommand { get; }
        public ICommand SelectCityCommand { get; }

        private async Task AddCityAsync()
        {
            if (string.IsNullOrWhiteSpace(NewCityName)) return;

            var cityName = NewCityName.Trim();
            NewCityName = "";

            // Check if already exists
            if (Cities.Any(c => c.CityName.Equals(cityName, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            IsLoading = true;
            try
            {
                var weather = await _weatherService.GetWeatherByCityAsync(cityName);
                var cityItem = new CityItem
                {
                    CityName = cityName,
                    Weather = weather,
                    IsUserLocation = false
                };
                Cities.Add(cityItem);
                CityAdded?.Invoke(cityName);
            }
            catch
            {
                // City not found or network error
                MessageBox.Show($"无法获取 {cityName} 的天气信息，请检查城市名称是否正确。",
                    "添加失败", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void DeleteCity(object? parameter)
        {
            if (parameter is not CityItem city) return;
            if (city.IsUserLocation) return; // Cannot delete user location

            Cities.Remove(city);
        }

        private void SelectCity(object? parameter)
        {
            if (parameter is not CityItem city) return;
            CitySelected?.Invoke(city);
        }
    }
}