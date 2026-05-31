using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace WeatherApp.Converters
{
    public class KelvinToCelsiusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double kelvin)
            {
                return kelvin - 273.15; // Kelvin to Celsius
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class KelvinToDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double kelvin)
            {
                double celsius = kelvin - 273.15;
                return $"{kelvin:F1}K  {celsius:F1}°C";
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class AlertLevelToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var alertLevel = value as string ?? "Green";

            return alertLevel switch
            {
                "Red" => new SolidColorBrush(Color.FromRgb(220, 50, 50)),
                "Orange" => new SolidColorBrush(Color.FromRgb(255, 140, 0)),
                "Yellow" => new SolidColorBrush(Color.FromRgb(255, 215, 0)),
                _ => new SolidColorBrush(Color.FromRgb(70, 130, 180)) // SteelBlue - default nice blue
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class AlertLevelToBackgroundConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue)
                return new SolidColorBrush(Color.FromRgb(70, 130, 180));

            var alertLevel = values[0] as string ?? "Green";
            var isNight = values.Length > 1 && values[1] is bool b && b;

            var (c1, c2) = alertLevel switch
            {
                "Red" => isNight ? (Color.FromRgb(80, 20, 20), Color.FromRgb(40, 10, 10))
                        : (Color.FromRgb(180, 50, 50), Color.FromRgb(220, 80, 80)),
                "Orange" => isNight ? (Color.FromRgb(100, 60, 20), Color.FromRgb(60, 30, 10))
                        : (Color.FromRgb(255, 140, 0), Color.FromRgb(255, 180, 80)),
                "Yellow" => isNight ? (Color.FromRgb(100, 90, 30), Color.FromRgb(60, 50, 10))
                        : (Color.FromRgb(255, 215, 0), Color.FromRgb(255, 240, 150)),
                _ => isNight ? (Color.FromRgb(25, 25, 60), Color.FromRgb(15, 15, 40))
                        : (Color.FromRgb(70, 130, 180), Color.FromRgb(100, 170, 220))
            };

            return new LinearGradientBrush(c1, c2, 90);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                var invert = parameter as string == "Invert";
                return (b ^ invert) ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class WeatherIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var iconCode = value as string ?? "";
            return $"http://openweathermap.org/img/wn/{iconCode}@2x.png";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class DateTimeToTimeStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DateTime dt)
            {
                return dt.ToString("HH:mm");
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var isInvert = parameter as string == "Invert";
            var isNull = value == null;
            return (isNull ^ isInvert) ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}