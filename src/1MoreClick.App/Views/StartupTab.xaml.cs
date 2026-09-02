using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Theme;

namespace OneMoreClick.Views
{
    public partial class StartupTab : UserControl
    {
        private readonly MainWindow _main;
        private string _currentThemeMode = "Light";

        // T2 — mood/tone selector state (ยังไม่ apply palette — รอ T3)
        private string _currentMood = "smooth";
        private int _currentToneIndex = 0;

        public StartupTab(MainWindow main)
        {
            _main = main;
            InitializeComponent();

            // ตรวจจับธีม Windows ปัจจุบันตอนโหลด และเซ็ต mode ให้ตรง
            _currentThemeMode = DetectWindowsSystemTheme();
            ApplyThemeMode(_currentThemeMode);
            UpdateThemeButtonStates();

            // T2 — render tone swatches ครั้งแรก (mood="smooth", toneIndex=0)
            RefreshToneSwatches();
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
                RefreshToneSwatches();  // ขอบ selected ใช้ AccentBrush → ต้อง refresh สีขอบ
            }
        }

        // ── T2 — Mood / Tone selectors ──────────────────────────────────

        /// <summary>ผู้ใช้เปลี่ยน mood → เก็บ state แล้ว render swatches ของ mood ใหม่</summary>
        private void Mood_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string mood)
            {
                _currentMood = mood;
                RefreshToneSwatches();
            }
        }

        /// <summary>ผู้ใช้คลิก tone swatch → ย้ายขอบ selected ไปที่ swatch นั้น</summary>
        private void ToneSwatch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx))
            {
                _currentToneIndex = idx;
                RefreshToneSwatches();
            }
        }

        /// <summary>
        /// T2 — render row 4 swatches จาก ThemeLibrary.GetPalette(mood, toneIdx, isDark)
        /// selected = ขอบ accent 2px, อื่น = ไม่มีขอบ (แค่ render ยังไม่ apply ธีมจริง)
        /// </summary>
        private void RefreshToneSwatches()
        {
            // Mood_Checked ยิงระหว่าง InitializeComponent (IsChecked="True" ใน markup)
            // ก่อน ToneSwatch0..3 ถูกสร้าง → ข้ามไปก่อน constructor จะเรียกซ้ำเอง
            if (ToneSwatch0 == null) return;

            bool isDark = ThemeManager.IsDark;
            Button[] swatches = { ToneSwatch0, ToneSwatch1, ToneSwatch2, ToneSwatch3 };
            var accentBrush = (SolidColorBrush)Application.Current.Resources["AccentBrush"];

            for (int i = 0; i < swatches.Length; i++)
            {
                var palette = ThemeLibrary.GetPalette(_currentMood, i, isDark);
                var color = (Color)ColorConverter.ConvertFromString(palette.Accent);
                swatches[i].Background = new SolidColorBrush(color);

                if (i == _currentToneIndex)
                {
                    swatches[i].BorderBrush = accentBrush;
                    swatches[i].BorderThickness = new System.Windows.Thickness(2);
                }
                else
                {
                    swatches[i].BorderThickness = new System.Windows.Thickness(0);
                }
            }
        }
    }
}
