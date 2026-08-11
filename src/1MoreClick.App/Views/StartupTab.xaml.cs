using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using OneMoreClick.Core;

namespace OneMoreClick.Views
{
    public partial class StartupTab : UserControl
    {
        private readonly MainWindow _main;
        private string _currentThemeMode = "Light";

        public StartupTab(MainWindow main)
        {
            _main = main;
            InitializeComponent();

            // ตรวจจับธีม Windows ปัจจุบันตอนโหลด และเซ็ต mode ให้ตรง
            _currentThemeMode = DetectWindowsSystemTheme();
            ApplyThemeMode(_currentThemeMode);
            UpdateThemeButtonStates();
        }

        /// <summary>อ่าน Registry เพื่อดูว่า Windows กำลังใช้ธีมอะไร</summary>
        private static string DetectWindowsSystemTheme()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                if (key == null) return "Light";

                var val = key.GetValue("AppsUseLightTheme");
                if (val is int intVal && intVal == 0)
                    return "Dark";
            }
            catch { }
            return "Light";
        }

        private void ApplyThemeMode(string theme)
        {
            switch (theme)
            {
                case "Light": ThemeManager.SetMode(false); break;
                case "Dark":  ThemeManager.SetMode(true);  break;
                default:      ThemeManager.SetMode(false); break;
            }
        }

        private void JustRunIt_Click(object sender, RoutedEventArgs e)
            => _main.ShowTab(1);

        private void ThemeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                string theme = btn.Tag?.ToString() ?? "Light";
                _currentThemeMode = theme;

                if (theme == "System")
                {
                    // ระบบ: อ่านค่าจาก Windows ว่าตอนนี้ใช้อะไร แล้ว apply
                    var detected = DetectWindowsSystemTheme();
                    ApplyThemeMode(detected);
                }
                else
                {
                    ApplyThemeMode(theme);
                }

                UpdateThemeButtonStates();
            }
        }

        private void UpdateThemeButtonStates()
        {
            var accentBrush = (SolidColorBrush)Application.Current.Resources["AccentBrush"];
            var bgMainBrush = (SolidColorBrush)Application.Current.Resources["BgMainBrush"];
            var textBrush   = (SolidColorBrush)Application.Current.Resources["TextPrimaryBrush"];

            // Reset all buttons to unselected style
            LightThemeBtn.Background   = bgMainBrush;
            LightThemeBtn.Foreground   = textBrush;
            DarkThemeBtn.Background    = bgMainBrush;
            DarkThemeBtn.Foreground    = textBrush;
            SystemThemeBtn.Background  = bgMainBrush;
            SystemThemeBtn.Foreground  = textBrush;

            // Highlight selected button with accent fill + white text
            if (_currentThemeMode == "Light")
            {
                LightThemeBtn.Background = accentBrush;
                LightThemeBtn.Foreground = Brushes.White;
            }
            else if (_currentThemeMode == "Dark")
            {
                DarkThemeBtn.Background = accentBrush;
                DarkThemeBtn.Foreground = Brushes.White;
            }
            else if (_currentThemeMode == "System")
            {
                SystemThemeBtn.Background = accentBrush;
                SystemThemeBtn.Foreground = Brushes.White;
            }
        }

        private void Accent_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                ThemeManager.SetAccent(btn.Tag?.ToString() ?? "Teal");
                UpdateThemeButtonStates();
            }
        }
    }
}
