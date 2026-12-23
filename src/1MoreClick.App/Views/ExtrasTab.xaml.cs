using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

namespace OneMoreClick.Views
{
    public partial class ExtrasTab : UserControl
    {
        public ExtrasTab()
        {
            InitializeComponent();
        }

        private string DataDbPath(string fileName)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", fileName);
        }

        // ========== L3: database management (moved verbatim from ForegroundTab;
        // location and log sink changed ONLY) ==========
        //
        // Log-sink decision (branch 2): ForegroundTab.Log(string) writes to LogText,
        // a ForegroundTab-owned UI element (foreground log panel) — it is NOT a
        // static/shared logger. The Log(...) calls are therefore REMOVED here and the
        // handlers rely on ModernPopup.Info/.Error/.Confirm, which already report
        // every outcome. No new log UI element; no cross-tab reference to
        // ForegroundTab internals. Handler behaviour is otherwise unchanged:
        // same dialogs, same SwitchDbManager calls, same SwitchHashCache.Clear(),
        // same popups.

        private void DbImport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Import switch database",
                Filter = "JSON files (*.json)|*.json|CSV files (*.csv)|*.csv|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;
            string sourcePath = dlg.FileName;

            bool toLearned = ModernPopup.Confirm(Application.Current.MainWindow,
                "Import into", "เลือกฐานข้อมูลเป้าหมาย:\\nใช่ = LocalLearned.json\\nไม่ใช่ = SilentSwitchDB.json",
                "LocalLearned.json", "SilentSwitchDB.json");

            string targetPath = DataDbPath(toLearned ? "LocalLearned.json" : "SilentSwitchDB.json");
            ImportReport report = toLearned
                ? SwitchDbManager.ImportLocalLearned(sourcePath, targetPath)
                : SwitchDbManager.ImportSilentSwitchDB(sourcePath, targetPath);

            ModernPopup.Info(Application.Current.MainWindow, "Import complete",
                string.Format("เพิ่ม {0} | ทับ {1} | ข้าม {2} | รวม {3}",
                    report.Added, report.Overwritten, report.Skipped, report.Total), success: true);
        }

        private void DbExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Export switch database",
                Filter = "JSON files (*.json)|*.json|CSV files (*.csv)|*.csv",
                DefaultExt = "json"
            };
            if (dlg.ShowDialog() != true) return;
            string targetPath = dlg.FileName;

            bool toLearned = ModernPopup.Confirm(Application.Current.MainWindow,
                "Export from", "เลือกฐานข้อมูลต้นทาง:\\nใช่ = LocalLearned.json\\nไม่ใช่ = SilentSwitchDB.json",
                "LocalLearned.json", "SilentSwitchDB.json");

            string sourcePath = DataDbPath(toLearned ? "LocalLearned.json" : "SilentSwitchDB.json");
            string format = Path.GetExtension(targetPath).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? "csv" : "json";
            bool ok = toLearned
                ? SwitchDbManager.ExportLocalLearned(sourcePath, targetPath, format)
                : SwitchDbManager.ExportSilentSwitchDB(sourcePath, targetPath, format);

            if (ok)
            {
                ModernPopup.Info(Application.Current.MainWindow, "Export complete",
                    "ส่งออกฐานข้อมูลเรียบร้อยแล้ว: " + targetPath, success: true);
            }
            else
            {
                ModernPopup.Error(Application.Current.MainWindow, "Export failed",
                    "ไม่สามารถส่งออกไฟล์ได้: " + targetPath);
            }
        }

        private void DbClear_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = ModernPopup.Confirm(Application.Current.MainWindow,
                "Clear learned entries", "This will remove all learned entries. Continue?",
                "Continue", "Cancel");
            if (!confirmed) return;
            string targetPath = DataDbPath("LocalLearned.json");
            bool ok = SwitchDbManager.ClearLocalLearned(targetPath);
            if (ok)
            {
                ModernPopup.Info(Application.Current.MainWindow, "Clear complete",
                    "ลบรายการที่เรียนรู้ทั้งหมดแล้ว", success: true);
            }
            else
            {
                ModernPopup.Error(Application.Current.MainWindow, "Clear failed",
                    "ไม่สามารถเคลียร์ไฟล์ได้: " + targetPath);
            }
        }

        private void DbRebuildHash_Click(object sender, RoutedEventArgs e)
        {
            SwitchHashCache.Clear();
            ModernPopup.Info(Application.Current.MainWindow, "Hash cache cleared",
                "แคชแฮชถูกล้างแล้ว", success: true);
        }
    }
}