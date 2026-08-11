using System;
using System.Windows;
using System.Windows.Controls;
using OneMoreClick.Core;
using OneMoreClick.Views;

namespace OneMoreClick
{
    public partial class MainWindow : Window
    {
        // lazy-load tab UserControls (สร้างครั้งเดียว ไม่ recreate)
        private StartupTab    _tabStart;
        private UtilitiesTab  _tabUtil;
        private LocationsTab  _tabLoc;
        private BackgroundCfgTab _tabCfg;
        private ForegroundTab _tabFg;

        private bool _isShowingTab;  // guard ป้องกัน recursive loop

        public MainWindow()
        {
            InitializeComponent();
            ShowTab(0);   // เริ่มที่ Startup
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
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"เกิดข้อผิดพลาดขณะเปิดแท็บ: {ex.Message}", "1MoreClick", MessageBoxButton.OK, MessageBoxImage.Error);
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
    }
}