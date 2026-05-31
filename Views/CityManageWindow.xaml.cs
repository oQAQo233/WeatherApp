using System.Windows;
using WeatherApp.ViewModels;

namespace WeatherApp.Views
{
    public partial class CityManageWindow : Window
    {
        private readonly MainViewModel _mainViewModel;

        public CityManageWindow(MainViewModel mainViewModel)
        {
            InitializeComponent();

            _mainViewModel = mainViewModel;

            var viewModel = new CityManageViewModel(
                mainViewModel.UserLocationCity,
                mainViewModel.Cities);

            viewModel.CitySelected += OnCitySelected;
            viewModel.CityAdded += OnCityAdded;

            DataContext = viewModel;
        }

        private void OnCitySelected(CityItem city)
        {
            _mainViewModel.OnCitySelectedFromManage(city.CityName);
            DialogResult = true;
            Close();
        }

        private void OnCityAdded(string cityName)
        {
            _mainViewModel.AddCityFromManage(cityName);
        }
    }
}