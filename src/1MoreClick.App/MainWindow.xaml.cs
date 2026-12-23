using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
using OneMoreClick.Core;
using OneMoreClick.Views;

namespace OneMoreClick
{
    public partial class MainWindow : Window
    {
        // ── T3b3 — OS title strip + window frame follow AccentBrush (live, no restart) ──
        // DWM attribute indexes (Windows 10 2004+ / Windows 11): caption=35, border=34, caption text=36
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private const int DWMWA_BORDER_COLOR  = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR    = 36;

        /// <summary>
        /// T3b3 — ทาสี title strip (แถบบนสุด: icon + "1 More Click v1.6.7 (bXX)" + min/max/close)
        /// และกรอบนอกหน้าต่างตาม AccentBrush / OnAccentBrush ปัจจุบัน
        /// เรียกซ้ำทุกครั้งที่ palette เปลี่ยน (StartupTab.ApplySet1Palette / ApplySet2Palette)
        /// เพื่อให้ตอบสนอง live เหมือน DynamicResource — บน OS รุ่นเก่าที่ไม่รองรับ = no-op อย่างปลอดภัย
        /// </summary>
        public void UpdateTitleBarChrome()
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;

                var accent   = Application.Current.TryFindResource("AccentBrush")   as SolidColorBrush;
                var onAccent = Application.Current.TryFindResource("OnAccentBrush") as SolidColorBrush;

                if (accent != null)
                {
                    int captionColor = ToColorRef(accent.Color);
                    DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
                    DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR,  ref captionColor, sizeof(int));
                }
                if (onAccent != null)
                {
                    int textColor = ToColorRef(onAccent.Color);
                    DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref textColor, sizeof(int));
                }
            }
            catch { /* DWM ไม่รองรับ (เช่น Windows 10 เก่า) — ปล่อย chrome เดิม */ }
        }

        private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);
        // lazy-load tab UserControls (สร้างครั้งเดียว ไม่ recreate)
        private StartupTab    _tabStart;
        private UtilitiesTab  _tabUtil;
        private LocationsTab  _tabLoc;
        private BackgroundCfgTab _tabCfg;
        private ForegroundTab _tabFg;
        private ExtrasTab _tabExt;

        private bool _isShowingTab;  // guard ป้องกัน recursive loop

        public MainWindow()
        {
            InitializeComponent();
            
            // Load build info and update window title
            LoadBuildInfo();
            
            ShowTab(0);   // เริ่มที่ Startup (StartupTab ctor เขียน palette แล้ว)

            // T3b3 — title strip + window frame = AccentBrush/OnAccentBrush ตั้งแต่โหลด
            UpdateTitleBarChrome();

            // UX-1: guard unapplied pending changes on window close
            Closing += MainWindow_Closing;
        }

        private void LoadBuildInfo()
        {
            try
            {
                var versionPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "version.json");
                if (!File.Exists(versionPath))
                {
                    // Fallback: resolve next to the executed assembly (matches deployed exe folder)
                    var asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    if (!string.IsNullOrEmpty(asmPath))
                        versionPath = Path.Combine(Path.GetDirectoryName(asmPath), "version.json");
                }
                if (File.Exists(versionPath))
                {
                    var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(
                        File.ReadAllText(versionPath));
                    if (dict != null && dict.TryGetValue("build_number", out var bn))
                    {
                        // v1.6.4: read semantic version too — title must never show a stale hardcoded number
                        var ver = dict.TryGetValue("version", out var v) ? v?.ToString() : null;
                        if (string.IsNullOrEmpty(ver))
                        {
                            Title = $"1 More Click (b{bn})";
                        }
                        else
                        {
                            Title = $"1 More Click v{ver} (b{bn})";
                        }
                        return;
                    }
                }
            }
            catch { }
            // fallback to default marker
            Title = "1 More Click";
        }

        // ── Tab switching ───────────────────────────────────────────────
        private void Tab_Checked(object sender, RoutedEventArgs e)
        {
            if (_isShowingTab) return;  // กัน recursive loop
            if (sender is RadioButton rb && int.TryParse(rb.Tag?.ToString(), out int idx))
                ShowTab(idx);
        }

        public void ShowTab(int idx, bool syncRadioButton = true)
        {
            if (_isShowingTab) return;
            _isShowingTab = true;
            try
            {
                ContentArea.Content = idx switch
                {
                    0 => _tabStart ??= new StartupTab(this),
                    1 => _tabUtil  ??= new UtilitiesTab(),
                    2 => _tabLoc   ??= new LocationsTab(),
                    3 => _tabCfg   ??= new BackgroundCfgTab(),
                    4 => _tabFg    ??= new ForegroundTab(),
                    5 => _tabExt   ??= new ExtrasTab(),
                    _ => ContentArea.Content
                };

                // ซิงค์ RadioButton ให้ไฮไลท์ตรงกับ tab ที่เปิด
                if (syncRadioButton)
                {
                    TabStart.IsChecked = idx == 0;
                    TabUtil.IsChecked  = idx == 1;
                    TabLoc.IsChecked   = idx == 2;
                    TabCfg.IsChecked   = idx == 3;
                    TabFg.IsChecked    = idx == 4;
                    TabExt.IsChecked   = idx == 5;
                }
            }
            catch (Exception ex)
            {
                try
                {
                    ModernPopup.Error(this,
                        "เปิดแท็บพังแล้วนะ!",
                        $"เฮ้ย! มีข้อผิดพลาดตอนเปิดแท็บซะงั้น:\n{ex.Message}\n\nไม่ใช่ความผิดฉันนะ! รีบไปดู log ของแกซะ!");
                }
                catch { /* never crash inside the crash dialog */ }
            }
            finally
            {
                _isShowingTab = false;
            }
        }

        // ── Theme / accent ──────────────────────────────────────────────
        private void Accent_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
                ThemeManager.SetAccent(btn.Tag?.ToString() ?? "Teal");
        }

        private void DarkMode_Click(object sender, RoutedEventArgs e)
            => ThemeManager.ToggleDarkMode();

        // ── UX-1: close guard for pending changes ──────────────────────────
        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Tab 3 never opened → nothing can be pending → silent close.
            if (_tabCfg == null || !_tabCfg.HasPendingChanges) return;

            // Dirty → 3-choice modal. Cancel aborts the close (pending intact).
            if (!_tabCfg.ConfirmClose())
                e.Cancel = true;
        }
    }
}