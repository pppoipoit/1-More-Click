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
            UpdateMoodButtonStates();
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
            var textBrush   = (SolidColorBrush)Application.Current.Resources["TextPrimaryBrush"];

            // Reset all buttons to unselected style (T2-redo: ไม่มีพื้นหลัง + icon TextPrimary)
            LightThemeBtn.Background   = Brushes.Transparent;
            LightThemeBtn.Foreground   = textBrush;
            DarkThemeBtn.Background    = Brushes.Transparent;
            DarkThemeBtn.Foreground    = textBrush;
            SystemThemeBtn.Background  = Brushes.Transparent;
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
        private void Mood_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string mood)
            {
                _currentMood = mood;
                UpdateMoodButtonStates();
                RefreshToneSwatches();
            }
        }

        /// <summary>ผู้ใช้คลิก tone swatch → ย้ายขอบ selected ไปที่ swatch นั้น</summary>
        /// <summary>selected mood ภาพปุ่ม = opacity 1.0, ที่เหลือ=  ⁠0.55</summary>
        private void UpdateMoodButtonStates()
        {
            MoodSmoothBtn.Opacity = _currentMood == "smooth" ? 1.0 :  0.55;
            MoodNeonBtn.Opacity   = _currentMood == "neon"    ? 1.0 :  0.55;
            MoodEarthBtn.Opacity  = _currentMood == "earth"    ? 1.0 :  0.55;
            MoodOceanBtn.Opacity  = _currentMood == "ocean"    ? 1.0 :  0.55;
        }

        private void ToneSwatch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx))
            {
                _currentToneIndex = idx;
                RefreshToneSwatches();
            }
        }

        /// <summary>
        /// T2-redo — render row 4 swatches จาก ThemeLibrary.GetPalette(mood, toneIdx, isDark)
        /// วงแหวน 2px = Base (Background) / วงใน = gradient ผ่าครึ่งทแยง Base→tone (hard stops @0.5)
        /// selected = วงแหวนนอกเพิ่มอีกชั้น 1.5px TextPrimary (SelRing ใน template)
        /// </summary>
        private void RefreshToneSwatches()
        {
            // ToneSwatch0 ยังไม่ถูกสร้างระหว่าง InitializeComponent → ข้าม
            // (constructor จะเรียกซ้ำอีกครั้งหลัง InitializeComponent เสร็จ)
            if (ToneSwatch0 == null) return;

            bool isDark = ThemeManager.IsDark;
            Button[] swatches = { ToneSwatch0, ToneSwatch1, ToneSwatch2, ToneSwatch3 };

            for (int i = 0; i < swatches.Length; i++)
            {
                var palette = ThemeLibrary.GetPalette(_currentMood, i, isDark);
                var baseColor = (Color)ColorConverter.ConvertFromString(palette.Base);
                var toneColor = (Color)ColorConverter.ConvertFromString(palette.Accent);

                // วงแหวนรอบนอก 2px = Base (template: Stroke="{TemplateBinding Background}")
                swatches[i].Background = new SolidColorBrush(baseColor);

                // วงใน = LinearGradientBrush ผ่าครึ่งทแยง Base→tone (hard stop @0.5)
                var grad = new LinearGradientBrush
                {
                    StartPoint = new System.Windows.Point(0, 1),
                    EndPoint   = new System.Windows.Point(1, 0)
                };
                grad.GradientStops.Add(new GradientStop(baseColor, 0.5));
                grad.GradientStops.Add(new GradientStop(toneColor, 0.5));
                swatches[i].Foreground = grad;

                // วงแหวน selected 1.5px = TextPrimary (template: Stroke="{TemplateBinding BorderBrush}")
                swatches[i].BorderBrush = (Brush)Application.Current.Resources["TextPrimaryBrush"];

                swatches[i].ApplyTemplate();
                var ring = swatches[i].Template.FindName("SelRing", swatches[i])
                           as System.Windows.Shapes.Ellipse;
                if (ring != null)
                    ring.Visibility = (i == _currentToneIndex)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }
        }
    }
}
