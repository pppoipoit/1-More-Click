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

        // ── T5k — UNCLIP v2: the T5k_diag harness PROVED the render surface of MoodToneContainer is
        // clipped at the container's RenderSize bottom edge — anything below is cut (b70: arrow at
        // container-relative y 321-339 vs surface 324 → triangle invisible). Container is now 372px tall
        // (bottom margin -48 keeps the StackPanel flow advance at 288 = zero layout shift), so the
        // negative bottom margin must reserve 48px: slot = 372 - cardHeight + 48 ≥ panel content 276. ──
        private const double PanelUnclipBottomMargin = -48;

        // ── T4 — persist theme selection: registry HKCU\Software\1MoreClick\Theme ──
        // fields: activeSet("set1"/"set2"), mode("light"/"dark"/"system"),
        //         accentIndex(DWORD 0-3 = Teal/Blue/Red/Purple), mood(string), toneIndex(DWORD 0-3)
        private const string ThemeRegPath = @"Software\1MoreClick\Theme";
        private static readonly string[] AccentTags = { "Teal", "Blue", "Red", "Purple" };

        // ── T3b — theme state machine ─────────────────────────────────────
        // activeSet = 1 → row1 (mode) / row2 (accent): SET1 palette + accent hex + OnAccentBrush #FFFFFF
        // activeSet = 2 → mood/tone: SET2 palette, isDark = (mood == "neon") — mood defines its own luminance
        private int _activeSet = 1;
        private string _currentMood = "smooth";
        private int _currentToneIndex = 0;
        private string _activeAccentHex = "#FF0D9488";  // first accent (green) — swatch แรกของ row 2
        private int _activeAccentIndex = 0;             // T4 — index ปัจจุบันใน AccentTags (Teal=0/Blue=1/Red=2/Purple=3)

        // ── T3b2 — row-2 accent swatches (XAML เป็น anonymous buttons หาผ่าน visual tree) ──
        private Button[] _accentSwatches = Array.Empty<Button>();
        private Brush[] _accentSwatchBaseFills = Array.Empty<Brush>();

        public StartupTab(MainWindow main)
        {
            _main = main;
            InitializeComponent();

            // T3b2 — เก็บ reference ของ row-2 accent swatches ทั้ง 4 (Tag: Teal/Blue/Red/Purple)
            // T4 — ทำก่อน restore: set1 ต้องใช้ base fill ของ swatch เพื่อ resolve accent hex
            CollectAccentSwatches();

            // T4 — โหลดค่า theme ที่ persist ไว้ (default: set1 + light + accent 0 + smooth + tone 0)
            //      แล้ว apply เหมือน live click พอดี (palette keys + DWM chrome + highlight + opacity + artwork)
            LoadAndApplyPersistedTheme();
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

        // ── T4 — persist theme selection (registry HKCU\Software\1MoreClick\Theme) ──────────
        // ON LOAD: อ่านค่า (ขาดตัวไหนใช้ default: set1 + light + accentIndex 0 + smooth + tone 0)
        //          แล้ว apply ให้ได้สถานะปลายทาง "เหมือนกด live click ตัวสุดท้ายพอดี":
        //          set1 → สถานะปลายทางเดียวกับ row2 (accent) click; set2 → เดียวกับ ToneSwatch_Click
        //          ครบทั้ง palette keys (AccentBrush/OnAccent/BgMain/BgBar/BgLog/TextPrimary),
        //          title bar DWM chrome, row-1/row-2 highlight state, mood/tone opacity 0.2/1.0,
        //          และ MoodToneArt bk/wh switch (เรียกจาก ApplySet1/2Palette อยู่แล้ว)
        private void LoadAndApplyPersistedTheme()
        {
            string activeSet = "set1";
            string mode      = "light";
            string mood      = "smooth";
            int accentIdx    = 0;
            int toneIdx      = 0;

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(ThemeRegPath);
                if (key != null)
                {
                    activeSet = (key.GetValue("activeSet") as string) ?? "set1";
                    mode      = (key.GetValue("mode")      as string) ?? "light";
                    mood      = (key.GetValue("mood")      as string) ?? "smooth";
                    accentIdx = IndexFromValue(key.GetValue("accentIndex"));
                    toneIdx   = IndexFromValue(key.GetValue("toneIndex"));
                }
            }
            catch { /* อ่าน registry ไม่ได้ → ใช้ default ทั้งชุด (กฎ 06 fallback) */ }

            // clamp + validate (กฎ 06 — ห้ามเชื่อค่าใน registry ฝ่ายเดียว)
            if (accentIdx < 0 || accentIdx > 3) accentIdx = 0;
            if (toneIdx   < 0 || toneIdx   > 3) toneIdx   = 0;
            if (mode != "light" && mode != "dark" && mode != "system") mode = "light";
            if (!ThemeLibrary.IsValidMood(mood)) mood = "smooth";
            bool isSet2 = activeSet == "set2";

            // resolve mode → ThemeManager + row-1 state (แทน detect ตอนโหลดเดิม)
            string resolvedMode = mode == "system" ? DetectWindowsSystemTheme()
                                : mode == "dark"   ? "Dark"
                                                   : "Light";
            ApplyThemeMode(resolvedMode);
            _currentThemeMode = mode == "system" ? "System" : resolvedMode;

            _currentMood      = mood;
            _currentToneIndex = toneIdx;

            if (!isSet2)
            {
                // ── restore set1 — สถานะปลายทางเดียวกับ row2 (Accent_Click) ──
                if (_accentSwatches.Length != 4) CollectAccentSwatches();

                string accentTag = AccentTags[accentIdx];
                ThemeManager.SetAccent(accentTag);
                _activeAccentIndex = accentIdx;
                if (accentIdx < _accentSwatchBaseFills.Length &&
                    _accentSwatchBaseFills[accentIdx] is SolidColorBrush scb)
                {
                    _activeAccentHex = scb.Color.ToString();
                }

                _activeSet = 1;
                ApplySet1Palette();          // palette keys + DWM chrome + MoodToneArt
                UpdateThemeButtonStates();   // row-1 highlight ตาม mode ที่ restore

                // T3b3 — set1 active: mood + tone rows กลับ 0.2 ทั้งแถว
                UpdateMoodButtonStates();
                RefreshToneSwatches();

                // T6g — banner artwork restore ตาม theme state
                UpdateBannerArt();
            }
            else
            {
                // ── restore set2 — สถานะปลายทางเดียวกับ ToneSwatch_Click ──
                _activeSet    = 2;

                ApplySet2Palette();          // palette keys + DWM chrome + MoodToneArt (SET2 RULE)
                UpdateMoodButtonStates();    // selected mood 1.0 / อื่น 0.2
                RefreshToneSwatches();       // selected tone 1.0 / อื่น 0.2
                ClearThemeButtonHighlight(); // row-1 highlight cleared
                ClearAccentHighlight();      // row-2 accent highlight cleared

                // T6g — banner artwork restore ตาม theme state
                UpdateBannerArt();
            }
        }

        /// <summary>
        /// T4 — บันทึกสถานะ theme ปัจจุบันลง registry (เรียกท้ายทุก selection change:
        /// row1/row2/mood/tone) — เขียนล้มเหลวได้ ไม่กระทบ UI
        /// </summary>
        private void SavePersistedTheme()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(ThemeRegPath);
                if (key == null) return;

                key.SetValue("activeSet", _activeSet == 2 ? "set2" : "set1", RegistryValueKind.String);
                key.SetValue("mode", _currentThemeMode.ToLowerInvariant(), RegistryValueKind.String);
                key.SetValue("accentIndex", _activeAccentIndex, RegistryValueKind.DWord);
                key.SetValue("mood", _currentMood ?? "smooth", RegistryValueKind.String);
                key.SetValue("toneIndex", _currentToneIndex, RegistryValueKind.DWord);
            }
            catch { /* เขียน registry ไม่สำเร็จ — ครั้งหน้าใช้ default (กฎ 06 fallback) */ }
        }

        /// <summary>T4 — แปลงค่า registry เป็น index (รองรับ DWORD/string, ค่าว่าง = 0)</summary>
        private static int IndexFromValue(object value)
        {
            if (value is int i) return i;
            if (value != null && int.TryParse(value.ToString(), out int parsed)) return parsed;
            return 0;
        }

        /// <summary>T4 — accent tag → index ใน AccentTags (ไม่รู้จัก = 0)</summary>
        private static int AccentIndexOf(string tag)
        {
            for (int i = 0; i < AccentTags.Length; i++)
            {
                if (string.Equals(AccentTags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return 0;
        }

        private void JustRunIt_Click(object sender, RoutedEventArgs e)
            => _main.ShowTab(1);

        // ── T5e — Mood & Tone pulldown toggle (arrow-only button, in-window overlay panel) ────
        private void MoodToneArrowBtn_Click(object sender, RoutedEventArgs e)
        {
            bool expand = MoodTonePanel.Visibility != Visibility.Visible;

            // T5d/T5e — panel top = collapsed card height (ActualHeight) → sits exactly below the card,
            // no sideways/downward offset; panel is a window child → follows the window when dragged.
            // T5k — bottom = PanelUnclipBottomMargin (-48): keeps the 372px container's render surface
            // (clipped at its RenderSize bottom edge — proven by the T5k_diag harness) from cutting the
            // panel: arrange slot = 372 - cardHeight + 48 ≥ panel content 276 → panel sizes to content.
            MoodTonePanel.Margin = new Thickness(0, MoodToneCard.ActualHeight, 0, PanelUnclipBottomMargin);
            MoodTonePanel.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;

            // T5e — SINGLE-BOX LOOK: expanded → card rounds top corners only, panel rounds bottom
            // corners only → the two NeoCards read as ONE continuous box (gap = 0, margin top = ActualHeight).
            // Collapsed → card fully rounded 16 again (panel hidden). Local value overrides the NeoCard style setter.
            MoodToneCard.CornerRadius  = expand ? new CornerRadius(16, 16, 0, 0) : new CornerRadius(16);
            MoodTonePanel.CornerRadius = expand ? new CornerRadius(0, 0, 16, 16) : new CornerRadius(16);

            // T5j — no visible line (light or dark) at the joint: expanded → card has NO bottom border,
            // panel has NO top border; collapsed → both back to full 1px border.
            MoodToneCard.BorderThickness  = expand ? new Thickness(1, 1, 1, 0) : new Thickness(1);
            MoodTonePanel.BorderThickness = expand ? new Thickness(1, 0, 1, 1) : new Thickness(1);

            // T5k — ARROW VISIBILITY FIRST: the union underlay is sized AFTER this so its Height covers
            // the FULL panel including the bottom arrow (b70 bug: it measured before the panel arrow was
            // shown → union 32px short → no shadow behind the arrow zone).
            MoodToneArrowBtn.Visibility      = expand ? Visibility.Collapsed : Visibility.Visible;
            MoodToneArrowBtnPanel.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;

            if (MoodToneArrow.RenderTransform is RotateTransform rt)
                rt.Angle = expand ? 180 : 0;

            // T5j — KILL THE SEAM: expanded → card/panel Effect=null (local value overrides the NeoCard
            // style setter) so the two per-card shadows cannot bleed into the joint; ONE outer shadow is
            // cast by MoodToneUnionShadow (underlay spanning the exact union geometry, ZIndex -1).
            // NOTE: the effect cannot go on the fixed container Grid itself — an Effect renders the
            // subtree into a surface sized to the element's RenderSize, which would re-clip the panel
            // (arrow + bottom of the tone row would vanish).
            // Collapsed → card/panel shadows restored via ClearValue (style setter reapplies NeoCard effect).
            if (expand)
            {
                MoodToneCard.Effect  = null;
                MoodTonePanel.Effect = null;
                MoodTonePanel.UpdateLayout();   // ActualHeight valid AFTER the arrow toggle (T5k)
                MoodToneUnionShadow.Height = MoodToneCard.ActualHeight + MoodTonePanel.ActualHeight;
                MoodToneUnionShadow.Visibility = Visibility.Visible;
            }
            else
            {
                MoodToneCard.ClearValue(Border.EffectProperty);    // NeoCard style effect back
                MoodTonePanel.ClearValue(Border.EffectProperty);
                MoodToneUnionShadow.Visibility = Visibility.Collapsed;
            }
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
                UpdateMoodButtonStates();
                RefreshToneSwatches();

                UpdateThemeButtonStates();

                // T6g — banner artwork สลับตาม theme state
                UpdateBannerArt();

                // T4 — persist on every selection change
                SavePersistedTheme();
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
                _activeAccentIndex = AccentIndexOf(btn.Tag?.ToString() ?? "Teal"); // T4
                _activeSet = 1;
                ApplySet1Palette();

                // T3b3 — row1/row2 click (set1): mood + tone rows กลับ 0.8 ทั้งแถว
                UpdateMoodButtonStates();
                RefreshToneSwatches();

                UpdateThemeButtonStates();

                // T6g — banner artwork สลับตาม theme state
                UpdateBannerArt();
            }
        }

        // ── T3b — Mood / Tone selectors (SET2 state machine) ────────────────

        /// <summary>
        /// T6k-R3 (owner rule) — Mood_Click: set selected mood ONLY.
        /// → refresh mood artwork selection + tone swatch row colors ของ mood ใหม่เท่านั้น
        /// NO palette apply / NO background-accent change / NO banner Source change /
        /// NO registry write — สีทั้งแอป (START/banner/dot/title bar) ยังคงค่าเดิมจาก
        /// apply path ล่าสุด (set1 accent หรือ tone click ก่อนหน้า) → แก้ mixed-accent bug
        /// (teal START + pink banner): banner ไม่มีสิทธิ์อ่าน/สลับภายนอก apply path
        /// </summary>
        private void Mood_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string mood)
            {
                _activeSet = 2;
                _currentMood = mood;

                UpdateMoodButtonStates();    // selected mood 1.0 / อื่น 0.2 (mood artwork selection)
                ClearThemeButtonHighlight(); // row1 ทั้ง 3 ไอคอน = unselected look (ยังไม่แตะ AccentBrush)
                RefreshToneSwatches();       // tone swatch row colors ของ mood ใหม่ (full opacity)

                // T6k-R3 — NO UpdateBannerArt, NO SavePersistedTheme ที่นี่:
                // palette + banner + registry เปลี่ยนเฉพาะตอน ToneSwatch_Click (apply path เดียว)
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

        /// <summary>
        /// T6k-R3 (owner rule) — Tone_Click: apply (mood, tone) pair FULLY ผ่าน apply path เดียว
        /// = ApplySet2Palette(): background + accent + on-accent + title bar (DWM) + START + dot +
        /// selected-tab (ทุก consumer ผูก DynamicResource) + banner Source + MoodToneArt — อัปเดตพร้อมกัน
        /// แล้ว persist registry (SavePersistedTheme) — จุดเดียวที่ banner มีสิทธิ์สลับเป็น set2 art
        /// </summary>
        private void ToneSwatch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx))
            {
                _activeSet = 2;
                _currentToneIndex = idx;

                ApplySet2Palette();        // apply ทันที — Accent/OnAccent/BgMain/BgBar/BgLog/TextPrimary + title bar + banner + MoodToneArt
                ClearThemeButtonHighlight(); // T3b3 — tone click เคลียร์ไฮไลต์ row-1 (ไม่มี code path ใด re-highlight)
                RefreshToneSwatches();     // swatch สี tone ใหม่ — full opacity ทุกวง (T6k-R3)

                // T3b2 — tone click (set1/set2 ทั้งคู่ — handler เดียวกัน) เคลียร์ไฮไลต์ row-2 accent
                ClearAccentHighlight();

                // T6g — banner artwork สลับตาม theme state (จาก UpdateBannerArt ใน ApplySet2Palette แล้ว — ไม่ซ้ำ)
                UpdateBannerArt();

                // T6k-R3 — persist registry เฉพาะจุดนี้ (Tone_Click) — Mood_Click ไม่เขียน registry แล้ว
                SavePersistedTheme();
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

        // ── T6g — Banner artwork per theme ─────────────────────────────────────────
        // SET1: accent_0{accentIndex+1}_{dark|light}.png (isDark from ThemeManager)
        // SET2: {mood}_0{toneIndex+1}.png (no dark/light suffix)
        // Fallback: accent_01_{dark|light}.png if computed file missing
        private static readonly HashSet<string> _bannerFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "accent_01_dark", "accent_01_light", "accent_02_dark", "accent_02_light",
            "accent_03_dark", "accent_03_light", "accent_04_dark", "accent_04_light",
            "earth_01", "earth_02", "earth_03", "earth_04",
            "neon_01", "neon_02", "neon_03", "neon_04",
            "ocean_01", "ocean_02", "ocean_03", "ocean_04",
            "smooth_01", "smooth_02", "smooth_03", "smooth_04"
        };
        private readonly List<string> _missingBannerFiles = new List<string>();

        /// <summary>T6g — สลับภาพ BannerArt ตาม theme state ปัจจุบัน</summary>
        private void UpdateBannerArt()
        {
            // T6 WIP (2026-09-27): XAML banner artwork Image ถูกแทนที่ด้วย text banner แล้ว →
            // element 'BannerArt' อาจไม่มีอยู่; FindName กันพัง + คง logic ไว้เผื่อ re-add ภายหลัง
            var banner = FindName("BannerArt") as Image;
            if (banner == null) return;

            string baseName;
            if (_activeSet == 1)
            {
                // SET1: accent_0{index+1}_{dark|light}
                string suffix = ThemeManager.IsDark ? "dark" : "light";
                baseName = $"accent_0{_activeAccentIndex + 1}_{suffix}";
            }
            else
            {
                // SET2: {mood}_0{toneIndex+1} (no suffix)
                baseName = $"{_currentMood}_0{_currentToneIndex + 1}";
            }

            if (!_bannerFiles.Contains(baseName))
            {
                // Fallback: accent_01 ตาม light/dark เดียวกัน
                string suffix = ThemeManager.IsDark ? "dark" : "light";
                string fallback = $"accent_01_{suffix}";
                if (!_missingBannerFiles.Contains(baseName))
                    _missingBannerFiles.Add(baseName);
                baseName = fallback;
            }

            string uri = $"/1MoreClick;component/Resources/Images/banner/{baseName}.png";
            banner.Source = new BitmapImage(new Uri(uri, UriKind.Relative));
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
            WriteBrush("TextMutedBrush", p.TextMuted);   // T3e — muted text (set1 light/dark)
            WriteBrush("DangerBrush", p.Danger);         // LAZ1 - danger tokens (live-switched)
            WriteBrush("DangerBgBrush", p.DangerBg);
            WriteBrush("AccentBrush", _activeAccentHex);
            WriteBrush("OnAccentBrush", "#FFFFFF");
            WriteBrush("DangerBrush", p.Danger);         // LAZ1 - danger tokens (live-switched)
            WriteBrush("DangerBgBrush", p.DangerBg);

            // T5c — header artwork สลับตาม resolved isDark เดียวกับ TextPrimaryBrush (live บน Light/Dark/System)
            UpdateMoodToneArt(ThemeManager.IsDark);

            // T6g — banner artwork สลับตาม theme state
            UpdateBannerArt();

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
            WriteBrush("TextMutedBrush", p.TextMuted);   // T3e — muted text (per mood)

            // T5c — header artwork สลับตาม resolved isDark ของ SET2 (mood defines its own luminance)
            UpdateMoodToneArt(_currentMood == "neon");

            // T6g — banner artwork สลับตาม theme state
            UpdateBannerArt();

            // T3b3 — title strip + window frame ของ OS ตาม accent แบบ live
            _main.UpdateTitleBarChrome();
        }

        /// <summary>
        /// T6k-R3 — render row 4 swatches จาก ThemeLibrary.GetPalette(_currentMood, i, mood=="neon")
        /// แต่ละ swatch = diagonal split circle ของ TONE ตัวเอง:
        /// half = tone background (palette.Base บนซ้าย) / half = tone accent (palette.Accent ล่างขวา)
        /// — สีตรงจาก ThemeLibrary table ทั้งคู่, FULL OPACITY ทุกวง (ห้ามผ่า opacity/pastel — owner rule)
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
                // StartPoint(0,0)→EndPoint(1,1): บนซ้าย = tone background (Base), ล่างขวา = tone accent (hard stop @0.5)
                var grad = new LinearGradientBrush
                {
                    StartPoint = new System.Windows.Point(0, 0),
                    EndPoint   = new System.Windows.Point(1, 1)
                };
                grad.GradientStops.Add(new GradientStop(baseColor, 0.5));
                grad.GradientStops.Add(new GradientStop(toneColor, 0.5));
                swatches[i].Foreground = grad;

                // T6k-R3 — FULL OPACITY ทุก swatch (ไม่มี opacity selection บน row นี้แล้ว)
                swatches[i].Opacity = 1.0;
            }
        }
    }
}
