using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Views
{
    public partial class LocationsTab : UserControl
    {
        private LocationItem[] _items;

        public LocationsTab()
        {
            InitializeComponent();
            _items = LocationItem.All();
            LocList.ItemsSource = _items;
            // เลือกอันแรกเป็น default
            SelectItem(_items[0]);
        }

        private void Item_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is LocationItem item)
                SelectItem(item);
        }

        private void SelectItem(LocationItem item)
        {
            foreach (var it in _items) it.IsSelected = false;
            item.IsSelected = true;

            SideIcon.Text = item.IconChar;
            SideName.Text = item.Name;
            SidePath.Text = item.Path;
            SideDesc.Text = item.Description;
            StatusText.Text = "";
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            var item = FindItemByName(SideName.Text);
            if (item == null) return;

            (bool ok, string msg) result;

            switch (item.Command)
            {
                case "folder":
                    result = ProcessHelper.StartFile(item.Path);
                    break;

                case "notepad":
                    result = ProcessHelper.StartFile("notepad.exe", item.Path);
                    break;

                case "bitlocker":
                    result = ExportBitLockerKey(item);
                    break;

                default:
                    result = ProcessHelper.StartFile(item.Path);
                    break;
            }

            StatusText.Text = result.msg;
            StatusText.Foreground = result.ok
                ? System.Windows.Media.Brushes.LimeGreen
                : System.Windows.Media.Brushes.OrangeRed;
            StatusText.Visibility = string.IsNullOrEmpty(result.msg) ? Visibility.Collapsed : Visibility.Visible;
        }

        private (bool ok, string msg) ExportBitLockerKey(LocationItem item)
        {
            try
            {
                // ตรวจสอบสิทธิ์ admin
                var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                bool isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);

                if (!isAdmin)
                {
                    return (false, "ERROR: ต้องรันเป็น Administrator เท่านั้นロ luar เขียน Recovery Key ได้");
                }

                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var outFile = System.IO.Path.Combine(desktop, "BitLocker_Recovery_Key.txt");

                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c manage-bde -protectors -get C: -Type RecoveryPassword > \"{outFile}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding = System.Text.Encoding.UTF8
                };

                using var p = Process.Start(psi);
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(15000);

                if (p.ExitCode == 0 && File.Exists(outFile))
                {
                    string content = File.ReadAllText(outFile, System.Text.Encoding.UTF8);
                    if (content.Contains("Numerical Password"))
                    {
                        // เปิดไฟล์ด้วย Notepad
                        ProcessHelper.StartFile("notepad.exe", outFile);
                        return (true, "OK: Recovery key exported to Desktop");
                    }
                    return (false, "ERROR: Recovery Password not found on this drive");
                }

                return (false, $"ERROR: {stderr}");
            }
            catch (Exception ex)
            {
                return (false, $"ERROR: {ex.Message}");
            }
        }

        private LocationItem FindItemByName(string name)
        {
            foreach (var i in _items)
                if (i.Name == name) return i;
            return null;
        }
    }
}