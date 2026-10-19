using System;
using System.Globalization;
using System.Windows.Data;

namespace OneMoreClick.Converters
{
    /// <summary>bool IsCompatible -> Opacity (1.0 = full, 0.35 = grayed-out)</summary>
    public class BoolToOpacityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool b && b) ? 1.0 : 0.35;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}