using System;
using System.Windows;

namespace OneMoreClick.Core
{
    public static class ThemeManager
    {
        private static readonly string[] AccentFiles =
            { "TealTheme", "BlueTheme", "RedTheme", "PurpleTheme" };

        private static bool _isDark = false;
        public static bool IsDark => _isDark;

        /// <summary>เปลี่ยน accent color — "Teal" | "Blue" | "Red" | "Purple"</summary>
        public static void SetAccent(string themeName)
        {
            var dicts = Application.Current.Resources.MergedDictionaries;
            // ลบ accent dict เดิม (index 0)
            if (dicts.Count > 0) dicts.RemoveAt(0);

            var uri = new Uri($"Resources/{themeName}Theme.xaml", UriKind.Relative);
            dicts.Insert(0, new ResourceDictionary { Source = uri });
        }

        /// <summary>toggle Dark/Light mode</summary>
        public static void ToggleDarkMode()
        {
            _isDark = !_isDark;
            SetMode(_isDark);
        }

        public static void SetMode(bool dark)
        {
            _isDark = dark;
            var dicts = Application.Current.Resources.MergedDictionaries;
            // mode dict อยู่ที่ index 1
            if (dicts.Count > 1) dicts.RemoveAt(1);
            var file = dark ? "DarkMode" : "LightMode";
            var uri = new Uri($"Resources/{file}.xaml", UriKind.Relative);
            dicts.Insert(1, new ResourceDictionary { Source = uri });
        }
    }
}