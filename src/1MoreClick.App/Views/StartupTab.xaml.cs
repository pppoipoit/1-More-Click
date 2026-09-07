using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Theme;

namespace OneMoreClick.Views
{
    public partial class StartupTab : UserControl
    {
        private readonly MainWindow _main;
        private string _currentThemeMode = "Light";

        // ── T3b5 — shared fade constant: non-selected mood/tone opacity ──
        private const double UnselectedOpacity = 0.2;

        // ── T5i — UNCLIP: negative bottom margin neutralizes the fixed-324 container's arrange cap
        // (slot = 324 - 88 + 16 = 252 ≥ panel content 242) so MoodTonePanel always sizes to content —
        // all 4 rows + 16px bottom padding + bottom border fully inside the panel box. The overflow
        // draws below the container as an overlay (ZIndex 10 + ClipToBounds=False) → zero layout shift. ──
        private const double PanelUnclipBottomMargin = -16;

        // ── T3b — theme state machine ─────────────────────────────────────
        // activeSet = 1 → row1 (mode) / row2 (accent): SET1 palette + accent hex + OnAccentBrush #FFFFFF
        // activeSet = 2 → mood/tone: SET2 palette, isDark = (mood == "neon") — mood defines its own luminance
        private int _activeSet = 1;
        private string _currentMood = "smooth";
        private int _currentToneIndex = 0;
        private bool _toneSelected = false;             // false = ยังไม่มี tone ถูกเลือก (swatch ทุกวง opacity 0.7)
        private string _activeAccentHex = "#FF0D9488";  // first accent (green) — swatch แรกของ row 2

        // ── T3b2 — row-2 accent swatches (XAML เป็น anonymous buttons หาผ่าน visual tree) ──
        private Button[] _accentSwatches = Array.Empty<Button>();
        private Brush[] _accentSwatchBaseFills = Array.Empty<Brush>();

        public StartupTab(MainWindow main)
        {
            _main = main;
            InitializeComponent();

            // ตรวจจับธีม Windows ปัจจุบันตอนโหลด และเซ็ต mode ให้ตรง (row1 highlight logic คงเดิม)
            _currentThemeMode = DetectWindowsSystemTheme();
            ApplyThemeMode(_currentThemeMode);

            // T3b behavior 1 — load: activeSet=set1 → เขียน SET1 palette + first accent + OnAccentBrush #FFFFFF
            ApplySet1Palette();
            UpdateThemeButtonStates();

            // T3b behavior 1 — mood buttons + tone swatches ทุกตัว Opacity=0.7
            RefreshToneSwatches();
            UpdateMoodButtonStates();

            // T3b2 — เก็บ reference ของ row-2 accent swatches ทั้ง 4 (Tag: Teal/Blue/Red/Purple)
            CollectAccentSwatches();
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

        // ── T5e — Mood & Tone pulldown toggle (arrow-only button, in-window overlay panel) ────
        private void MoodToneArrowBtn_Click(object sender, RoutedEventArgs e)
        {
            bool expand = MoodTonePanel.Visibility != Visibility.Visible;

            // T5d/T5e — panel top = collapsed card height (ActualHeight) → sits exactly below the card,
            // no sideways/downward offset; panel is a window child → follows the window when dragged.
            // T5i — bottom = PanelUnclipBottomMargin (-16): keeps the arrange cap neutralized on every
            // toggle (the XAML fallback alone would be overwritten back to a capped 236px slot here).
            MoodTonePanel.Margin = new Thickness(0, MoodToneCard.ActualHeight, 0, PanelUnclipBottomMargin);
            MoodTonePanel.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;

            // T5e — SINGLE-BOX LOOK: expanded → card rounds top corners only, panel rounds bottom
            // corners only → the two NeoCards read as ONE continuous box (gap = 0, margin top = ActualHeight).
            // Collapsed → card fully rounded 16 again (panel hidden). Local value overrides the NeoCard style setter.
            MoodToneCard.CornerRadius  = expand ? new CornerRadius(16, 16, 0, 0) : new CornerRadius(16);
            MoodTonePanel.CornerRadius = expand ? new CornerRadius(0, 0, 16, 16) : new CornerRadius(16);

            if (MoodToneArrow.RenderTransform is RotateTransform rt)
                rt.Angle = expand ? 180 : 0;
        }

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

                // T3b behavior 2 — row1 (mode) click: activeSet=set1 → SET1 palette (resolved isDark) + accent hex
                _activeSet = 1;
                ApplySet1Palette();

                // T3b3 — row1/row2 click (set1): mood + tone rows กลับ 0.8 ทั้งแถว
                _toneSelected = false;
                UpdateMoodButtonStates();
                RefreshToneSwatches();

                UpdateThemeButtonStates();
            }
        }

        private void UpdateThemeButtonStates()
        {
            var accentBrush = (SolidColorBrush)Application.Current.Resources["AccentBrush"];
            var textBrush   = (SolidColorBrush)Application.Current.Resources["TextPrimaryBrush"];
            // T3b3 — selected (on accent) ต้องใช้ OnAccentBrush ไม่ใช่ hard-coded White
            var onAccent    = (Brush)Application.Current.Resources["OnAccentBrush"];

            // Reset all buttons to unselected style (T2-redo: ไม่มีพื้นหลัง + icon TextPrimary)
            LightThemeBtn.Background   = Brushes.Transparent;
            LightThemeBtn.Foreground   = textBrush;
            DarkThemeBtn.Background    = Brushes.Transparent;
            DarkThemeBtn.Foreground    = textBrush;
            SystemThemeBtn.Background  = Brushes.Transparent;
            SystemThemeBtn.Foreground  = textBrush;

            // Highlight selected button with accent fill + on-accent text/icon
            if (_currentThemeMode == "Light")
            {
                LightThemeBtn.Background = accentBrush;
                LightThemeBtn.Foreground = onAccent;
            }
            else if (_currentThemeMode == "Dark")
            {
                DarkThemeBtn.Background = accentBrush;
                DarkThemeBtn.Foreground = onAccent;
            }
            else if (_currentThemeMode == "System")
            {
                SystemThemeBtn.Background = accentBrush;
                SystemThemeBtn.Foreground = onAccent;
            }
        }

        private void Accent_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                ThemeManager.SetAccent(btn.Tag?.ToString() ?? "Teal");

                // T3b behavior 2 — row2 (accent) click: activeSet=set1 → SET1 palette + accent hex ของ swatch นี้
                if (btn.Background is SolidColorBrush scb)
                    _activeAccentHex = scb.Color.ToString();
                _activeSet = 1;
                ApplySet1Palette();

                // T3b3 — row1/row2 click (set1): mood + tone rows กลับ 0.8 ทั้งแถว
                _toneSelected = false;
                UpdateMoodButtonStates();
                RefreshToneSwatches();

                UpdateThemeButtonStates();
            }
        }

        // ── T3b — Mood / Tone selectors (SET2 state machine) ────────────────

        /// <summary>T3b behavior 3 — mood click: activeSet=set2 + clear row1 highlight + NO app color change</summary>
        private void Mood_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string mood)
            {
                _activeSet = 2;
                _currentMood = mood;
                _toneSelected = false;       // tone ยังไม่ถูกเลือก → swatch ทุกวง 0.7

                UpdateMoodButtonStates();    // selected mood 1.0 / อื่น 0.7
                ClearThemeButtonHighlight(); // row1 ทั้ง 3 ไอคอน = unselected look (ยังไม่แตะ AccentBrush)
                RefreshToneSwatches();       // render swatch ของ mood ใหม่ — ไม่มีตัว selected

                // behavior 3 — NO app color change at this step
            }
        }

        /// <summary>T3b5 — mood opacity: set2 → selected 1.0 / set1 → ทุกปุ่ม UnselectedOpacity (0.2)</summary>
        private void UpdateMoodButtonStates()
        {
            double selectedOpacity = _activeSet == 2 ? 1.0 : UnselectedOpacity;
            MoodSmoothBtn.Opacity = _currentMood == "smooth" ? selectedOpacity : UnselectedOpacity;
            MoodNeonBtn.Opacity   = _currentMood == "neon"    ? selectedOpacity : UnselectedOpacity;
            MoodEarthBtn.Opacity  = _currentMood == "earth"   ? selectedOpacity : UnselectedOpacity;
            MoodOceanBtn.Opacity  = _currentMood == "ocean"   ? selectedOpacity : UnselectedOpacity;
        }

        /// <summary>T2-fix2 (FIX 8) — เคลียร์ไฮไลต์ row-1: ทั้ง 3 ไอคอนเป็น look ไม่ถูกเลือก (icon TextPrimary) โดยไม่แตะ AccentBrush</summary>
        private void ClearThemeButtonHighlight()
        {
            var textBrush = (SolidColorBrush)Application.Current.Resources["TextPrimaryBrush"];
            LightThemeBtn.Background   = Brushes.Transparent;
            LightThemeBtn.Foreground   = textBrush;
            DarkThemeBtn.Background    = Brushes.Transparent;
            DarkThemeBtn.Foreground    = textBrush;
            SystemThemeBtn.Background  = Brushes.Transparent;
            SystemThemeBtn.Foreground  = textBrush;
        }

        /// <summary>T3b behavior 4 — tone click: apply SET2 ทันที (live apply) + selected tone 1.0 / อื่น 0.7</summary>
        private void ToneSwatch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx))
            {
                _activeSet = 2;
                _currentToneIndex = idx;
                _toneSelected = true;

                ApplySet2Palette();        // apply ทันที — Accent/OnAccent/BgMain/BgBar/BgLog/TextPrimary
                ClearThemeButtonHighlight(); // T3b3 — tone click เคลียร์ไฮไลต์ row-1 (ไม่มี code path ใด re-highlight)
                RefreshToneSwatches();     // selected tone 1.0 / อื่น 0.8 — mood คง 1.0

                // T3b2 — tone click (set1/set2 ทั้งคู่ — handler เดียวกัน) เคลียร์ไฮไลต์ row-2 accent
                ClearAccentHighlight();
            }
        }

        // ── T3b2 — row-2 accent swatch deselect helpers ──────────────────────

        /// <summary>
        /// T3b2 — หา accent swatches ทั้ง 4 จาก visual tree (XAML row-2 เป็น anonymous buttons)
        /// mood grid (parent ของ MoodSmoothBtn) อยู่ใน StackPanel เดียวกับ accent grid (UniformGrid
        /// ก่อนหน้า) — filter ด้วย Tag "Teal"/"Blue"/"Red"/"Purple" และจำ base fill เดิมไว้
        /// </summary>
        private void CollectAccentSwatches()
        {
            if (MoodSmoothBtn?.Parent is UniformGrid moodGrid && moodGrid.Parent is Panel panel)
            {
                int idx = panel.Children.IndexOf(moodGrid);
                for (int i = idx - 1; i >= 0; i--)
                {
                    if (panel.Children[i] is UniformGrid grid)
                    {
                        var swatches = new List<Button>();
                        var fills    = new List<Brush>();
                        foreach (var child in grid.Children)
                        {
                            if (child is Button b && b.Tag is string t &&
                                (t == "Teal" || t == "Blue" || t == "Red" || t == "Purple"))
                            {
                                swatches.Add(b);
                                fills.Add(b.Background); // base fill จาก XAML (สีวงกลมปกติ)
                            }
                        }
                        _accentSwatches       = swatches.ToArray();
                        _accentSwatchBaseFills = fills.ToArray();
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// T3b2 — เคลียร์ไฮไลต์ row-2 (accent): ทั้ง 4 swatch = look ไม่ถูกเลือก
        /// (คืน base fill ปกติ, ไม่มี highlight border, opacity 1.0)
        /// — เทียบเท่ากับ ClearThemeButtonHighlight() ที่ mood click ใช้เคลียร์ row-1
        /// </summary>
        private void ClearAccentHighlight()
        {
            if (_accentSwatches.Length != 4) CollectAccentSwatches();

            for (int i = 0; i < _accentSwatches.Length; i++)
            {
                var b = _accentSwatches[i];
                if (b == null) continue;

                b.Background      = _accentSwatchBaseFills[i]; // สีวงกลมปกติ — ไม่มี accent fill เพิ่ม
                b.BorderBrush     = Brushes.Transparent;       // ไม่มี highlight border
                b.BorderThickness = new Thickness(0);
                b.Opacity         = 1.0;                       // unselected = opacity เต็มแบบปกติ
            }
        }

        // ── T3b — palette writers (Application.Current.Resources override — direct key ชนะ merged dicts) ──

        private static void WriteBrush(string key, string hex)
        {
            Application.Current.Resources[key] =
                new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        // ── T5c — Mood & Tone header artwork (owner PNGs) ─────────────────────────
        // Mood_Tone_bk.png = dark artwork → LIGHT theme (resolved isDark=false)
        // Mood_Tone_wh.png = light artwork → DARK theme (resolved isDark=true)
        // เรียกจาก code path เดียวกับที่เขียน TextPrimaryBrush เท่านั้น
        // (ApplySet1Palette / ApplySet2Palette) — สลับ live พร้อมธีม
        /// <summary>T5c — สลับภาพ MoodToneArt ตาม resolved isDark ของ palette ที่กำลัง apply</summary>
        private void UpdateMoodToneArt(bool isDark)
        {
            if (MoodToneArt == null) return;

            string uri = isDark
                ? "/1MoreClick;component/Resources/Mood_Tone_wh.png"
                : "/1MoreClick;component/Resources/Mood_Tone_bk.png";

            MoodToneArt.Source = new BitmapImage(new Uri(uri, UriKind.Relative));
        }

        /// <summary>
        /// T3b behavior 1/2 — เขียน SET1 palette ลง app keys:
        /// BgMainBrush / BgBarBrush / BgLogBrush / TextPrimaryBrush = GetSet1Palette(isDark)
        /// AccentBrush = accent hex ปัจจุบัน, OnAccentBrush = #FFFFFF
        /// </summary>
        private void ApplySet1Palette()
        {
            var p = ThemeLibrary.GetSet1Palette(ThemeManager.IsDark);
            WriteBrush("BgMainBrush", p.BgMain);
            WriteBrush("BgBarBrush", p.BgBar);
            WriteBrush("BgLogBrush", p.BgLog);
            WriteBrush("TextPrimaryBrush", p.TextPrimary);
            WriteBrush("AccentBrush", _activeAccentHex);
            WriteBrush("OnAccentBrush", "#FFFFFF");

            // T5c — header artwork สลับตาม resolved isDark เดียวกับ TextPrimaryBrush (live บน Light/Dark/System)
            UpdateMoodToneArt(ThemeManager.IsDark);

            // T3b3 — title strip + window frame ของ OS ตาม accent แบบ live
            _main.UpdateTitleBarChrome();
        }

        /// <summary>
        /// T3b behavior 4 — เขียน SET2 palette ลง app keys (live apply):
        /// SET2 RULE — mood defines its own luminance: isDark = (mood == "neon")
        /// → neon TextPrimary #898989 / mood อื่น dark text
        /// </summary>
        private void ApplySet2Palette()
        {
            var p = ThemeLibrary.GetPalette(_currentMood, _currentToneIndex, _currentMood == "neon");
            WriteBrush("AccentBrush", p.Accent);
            WriteBrush("OnAccentBrush", p.OnAccent);
            WriteBrush("BgMainBrush", p.BgMain);
            WriteBrush("BgBarBrush", p.BgBar);
            WriteBrush("BgLogBrush", p.BgLog);
            WriteBrush("TextPrimaryBrush", p.TextPrimary);

            // T5c — header artwork สลับตาม resolved isDark ของ SET2 (mood defines its own luminance)
            UpdateMoodToneArt(_currentMood == "neon");

            // T3b3 — title strip + window frame ของ OS ตาม accent แบบ live
            _main.UpdateTitleBarChrome();
        }

        /// <summary>
        /// T3b — render row 4 swatches จาก ThemeLibrary.GetPalette(_currentMood, i, mood=="neon")
        /// วงใน = LinearGradientBrush ผ่าครึ่งทแยง "/" (Base บนซ้าย → tone ล่างขวา)
        /// T3b — SelRing ถูกลบทิ้ง; opacity rule: selected tone 1.0 / อื่น 0.7 (คุมที่ Button.Opacity)
        /// </summary>
        private void RefreshToneSwatches()
        {
            // ToneSwatch0 ยังไม่ถูกสร้างระหว่าง InitializeComponent → ข้าม
            // (constructor จะเรียกซ้ำอีกครั้งหลัง InitializeComponent เสร็จ)
            if (ToneSwatch0 == null) return;

            bool isDark = _currentMood == "neon"; // SET2 RULE — mood defines its own luminance
            Button[] swatches = { ToneSwatch0, ToneSwatch1, ToneSwatch2, ToneSwatch3 };

            for (int i = 0; i < swatches.Length; i++)
            {
                var palette = ThemeLibrary.GetPalette(_currentMood, i, isDark);
                var baseColor = (Color)ColorConverter.ConvertFromString(palette.Base);
                var toneColor = (Color)ColorConverter.ConvertFromString(palette.Accent);

                // วงใน = LinearGradientBrush ผ่าครึ่งทแยง "/"
                // StartPoint(0,0)→EndPoint(1,1): บนซ้าย = Base, ล่างขวา = tone (hard stop @0.5)
                var grad = new LinearGradientBrush
                {
                    StartPoint = new System.Windows.Point(0, 0),
                    EndPoint   = new System.Windows.Point(1, 1)
                };
                grad.GradientStops.Add(new GradientStop(baseColor, 0.5));
                grad.GradientStops.Add(new GradientStop(toneColor, 0.5));
                swatches[i].Foreground = grad;

                // T3b5 opacity rule — selected 1.0 / non-selected UnselectedOpacity (0.2; ไม่มี SelRing)
                swatches[i].Opacity = (_toneSelected && i == _currentToneIndex) ? 1.0 : UnselectedOpacity;
            }
        }
    }
}
