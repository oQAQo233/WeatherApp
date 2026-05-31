using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WeatherApp.Models;
using WeatherApp.Services;
using WeatherApp.Views;

namespace WeatherApp.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IGeoLocationService _geoService;
        private readonly IWeatherService _weatherService;
        private readonly ICacheService _cacheService;

        private string _currentCity = "Loading...";
        private double _temperature;
        private string _condition = "";
        private string _description = "";
        private string _conditionIcon = "";
        private int _humidity;
        private double _windSpeed;
        private string _alertLevel = "Green";
        private DateTime _lastUpdated;
        private string _statusMessage = "正在获取位置...";
        private bool _isLoading = true;
        private bool _isOffline;
        private string _newCityName = "";
        private double _feelsLike;
        private int _pressure;
        private int _visibility;
        private int _selectedCityIndex;
        private string _userLocationCity = "";

        public MainViewModel()
            : this(new GeoLocationService(), new WeatherService(), new CacheService())
        {
        }

        public MainViewModel(IGeoLocationService geoService, IWeatherService weatherService, ICacheService cacheService)
        {
            _geoService = geoService;
            _weatherService = weatherService;
            _cacheService = cacheService;

            HourlyForecasts = new ObservableCollection<HourlyForecast>();
            Cities = new ObservableCollection<CityItem>();

            RefreshCommand = new AsyncRelayCommand(RefreshWeatherAsync);
            AddCityCommand = new AsyncRelayCommand(AddCityAsync, () => !string.IsNullOrWhiteSpace(NewCityName));
            RemoveCityCommand = new RelayCommand(RemoveCity);
            OpenCityManageCommand = new RelayCommand(OpenCityManage);
            LoadCacheAndWeatherAsync().ConfigureAwait(false);
        }

        public string CurrentCity
        {
            get => _currentCity;
            set => SetProperty(ref _currentCity, value);
        }

        public double Temperature
        {
            get => _temperature;
            set => SetProperty(ref _temperature, value);
        }

        public string Condition
        {
            get => _condition;
            set => SetProperty(ref _condition, value);
        }

        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        public string ConditionIcon
        {
            get => _conditionIcon;
            set => SetProperty(ref _conditionIcon, value);
        }

        public int Humidity
        {
            get => _humidity;
            set => SetProperty(ref _humidity, value);
        }

        public double WindSpeed
        {
            get => _windSpeed;
            set => SetProperty(ref _windSpeed, value);
        }

        public string AlertLevel
        {
            get => _alertLevel;
            set => SetProperty(ref _alertLevel, value);
        }

        public DateTime LastUpdated
        {
            get => _lastUpdated;
            set => SetProperty(ref _lastUpdated, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public bool IsOffline
        {
            get => _isOffline;
            set => SetProperty(ref _isOffline, value);
        }

        public string NewCityName
        {
            get => _newCityName;
            set => SetProperty(ref _newCityName, value);
        }

        public int SelectedCityIndex
        {
            get => _selectedCityIndex;
            set
            {
                if (SetProperty(ref _selectedCityIndex, value) && value >= 0 && value < Cities.Count)
                {
                    _ = LoadCityWeatherAsync(Cities[value].CityName);
                }
            }
        }

        public double FeelsLike
        {
            get => _feelsLike;
            set => SetProperty(ref _feelsLike, value);
        }

        public int Pressure
        {
            get => _pressure;
            set => SetProperty(ref _pressure, value);
        }

        public int Visibility
        {
            get => _visibility;
            set => SetProperty(ref _visibility, value);
        }

        public ObservableCollection<HourlyForecast> HourlyForecasts { get; }
        public ObservableCollection<CityItem> Cities { get; }

        public string UserLocationCity
        {
            get => _userLocationCity;
            set => SetProperty(ref _userLocationCity, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand AddCityCommand { get; }
        public ICommand RemoveCityCommand { get; }
        public ICommand OpenCityManageCommand { get; }

        private async Task LoadCacheAndWeatherAsync()
        {
            try
            {
                var cache = await _cacheService.LoadCacheAsync();
                if (cache != null && cache.Cities.Any())
                {
                    // Load cities from cache
                    foreach (var city in cache.Cities)
                    {
                        if (city.Weather != null)
                        {
                            Cities.Add(new CityItem { CityName = city.CityName, Weather = city.Weather });
                        }
                    }

                    // Load last viewed city
                    if (!string.IsNullOrEmpty(cache.LastCity))
                    {
                        var lastCity = Cities.FirstOrDefault(c =>
                            c.CityName.Equals(cache.LastCity, StringComparison.OrdinalIgnoreCase));
                        if (lastCity != null)
                        {
                            _selectedCityIndex = Cities.IndexOf(lastCity);
                            LoadWeatherData(lastCity.Weather);
                            StatusMessage = "已加载缓存数据";
                        }
                    }
                }

                // Now fetch fresh data
                await FetchWeatherWithLocationAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = $"初始化错误: {ex.Message}";
                IsLoading = false;
            }
        }

        private async Task FetchWeatherWithLocationAsync()
        {
            IsLoading = true;
            StatusMessage = "正在获取位置信息...";

            try
            {
                var location = await _geoService.GetLocationAsync();
                var city = location.City;

                if (string.IsNullOrEmpty(city) || city == "fail")
                {
                    // Cannot determine location - user must manually add a city
                    StatusMessage = "无法获取您的位置，请手动添加城市";
                    IsLoading = false;
                    return;
                }

                UserLocationCity = city;
                await LoadOrAddCityAsync(city);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Location error: {ex.Message}");
                // Try to use cached data
                if (Cities.Any())
                {
                    StatusMessage = "离线模式";
                    IsOffline = true;
                }
                else
                {
                    // Cannot get location and no cache - user must manually add a city
                    StatusMessage = "无法获取您的位置，请手动添加城市";
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadOrAddCityAsync(string city)
        {
            var existingCity = Cities.FirstOrDefault(c =>
                c.CityName.Equals(city, StringComparison.OrdinalIgnoreCase));

            if (existingCity != null)
            {
                SelectedCityIndex = Cities.IndexOf(existingCity);
                await LoadCityWeatherAsync(city);
            }
            else
            {
                await AddCityInternalAsync(city);
            }
        }

        private async Task LoadCityWeatherAsync(string city)
        {
            StatusMessage = $"正在获取 {city} 的天气...";
            try
            {
                var weather = await _weatherService.GetWeatherByCityAsync(city);
                await _cacheService.SetCachedWeatherAsync(city, weather);

                var cityItem = Cities.FirstOrDefault(c =>
                    c.CityName.Equals(city, StringComparison.OrdinalIgnoreCase));
                if (cityItem != null)
                {
                    cityItem.Weather = weather;
                }

                LoadWeatherData(weather);
                StatusMessage = IsOffline ? "离线模式 - 数据可能不是最新" : "数据已更新";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Weather fetch error: {ex.Message}");
                StatusMessage = $"获取天气失败: {ex.Message}";

                // Try to use cached data
                var cached = await _cacheService.GetCachedWeatherAsync(city);
                if (cached != null)
                {
                    LoadWeatherData(cached);
                    IsOffline = true;
                    StatusMessage = "离线模式";
                }
            }
        }

        private void LoadWeatherData(WeatherData? weather)
        {
            if (weather == null) return;

            CurrentCity = weather.CityName;
            Temperature = weather.TemperatureKelvin;
            Condition = weather.Condition;
            Description = weather.Description;
            ConditionIcon = weather.ConditionIcon;
            Humidity = weather.Humidity;
            WindSpeed = weather.WindSpeed;
            AlertLevel = weather.AlertLevel;
            LastUpdated = weather.LastUpdated;
            FeelsLike = weather.FeelsLike;
            Pressure = weather.Pressure;
            Visibility = weather.Visibility;

            HourlyForecasts.Clear();
            foreach (var forecast in weather.HourlyForecasts)
            {
                HourlyForecasts.Add(forecast);
            }
        }

        private async Task RefreshWeatherAsync()
        {
            if (string.IsNullOrEmpty(CurrentCity) || CurrentCity == "Loading...")
                return;

            IsLoading = true;
            StatusMessage = "正在刷新...";
            IsOffline = false;

            await LoadCityWeatherAsync(CurrentCity);
            IsLoading = false;
        }

        private async Task AddCityAsync()
        {
            if (string.IsNullOrWhiteSpace(NewCityName)) return;

            var cityName = NewCityName.Trim();
            NewCityName = "";

            await AddCityInternalAsync(cityName);
        }

        private async Task AddCityInternalAsync(string cityName)
        {
            // Check if already exists
            if (Cities.Any(c => c.CityName.Equals(cityName, StringComparison.OrdinalIgnoreCase)))
            {
                SelectedCityIndex = Cities.ToList().FindIndex(c =>
                    c.CityName.Equals(cityName, StringComparison.OrdinalIgnoreCase));
                return;
            }

            var cityItem = new CityItem { CityName = cityName };
            Cities.Add(cityItem);
            SelectedCityIndex = Cities.Count - 1;

            await LoadCityWeatherAsync(cityName);
        }

        private void RemoveCity(object? parameter)
        {
            if (parameter is not CityItem city) return;

            // Cannot delete user location city
            if (city.CityName.Equals(UserLocationCity, StringComparison.OrdinalIgnoreCase)) return;

            var index = Cities.IndexOf(city);
            Cities.Remove(city);

            if (Cities.Any())
            {
                SelectedCityIndex = Math.Min(index, Cities.Count - 1);
            }
            else
            {
                CurrentCity = "";
                Temperature = 0;
                Condition = "";
                HourlyForecasts.Clear();
            }
        }

        private void OpenCityManage(object? parameter)
        {
            var manageWindow = new CityManageWindow(this);
            manageWindow.ShowDialog();
        }

        public void OnCitySelectedFromManage(string cityName)
        {
            var city = Cities.FirstOrDefault(c =>
                c.CityName.Equals(cityName, StringComparison.OrdinalIgnoreCase));
            if (city != null)
            {
                SelectedCityIndex = Cities.IndexOf(city);
            }
        }

        public void AddCityFromManage(string cityName)
        {
            if (Cities.Any(c => c.CityName.Equals(cityName, StringComparison.OrdinalIgnoreCase)))
            {
                OnCitySelectedFromManage(cityName);
                return;
            }

            var cityItem = new CityItem { CityName = cityName };
            Cities.Add(cityItem);
            SelectedCityIndex = Cities.Count - 1;
        }
    }

    public class CityItem : ViewModelBase
    {
        private string _cityName = "";
        private WeatherData? _weather;
        private bool _isUserLocation;

        public string CityName
        {
            get => _cityName;
            set => SetProperty(ref _cityName, value);
        }

        public WeatherData? Weather
        {
            get => _weather;
            set => SetProperty(ref _weather, value);
        }

        public bool IsUserLocation
        {
            get => _isUserLocation;
            set => SetProperty(ref _isUserLocation, value);
        }
    }
}