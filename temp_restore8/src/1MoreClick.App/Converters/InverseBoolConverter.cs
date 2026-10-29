using System;
using System.Globalization;
using System.Windows.Data;

namespace OneMoreClick.Converters
{
    /// <summary>bool -> inverted bool (for ToggleButton IsEnabled bound to IsLocked).</summary>
    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => !(value is bool b && b);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => !(value is bool b && b);
    }
}
