using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Views
{
    public partial class UtilitiesTab : UserControl
    {
        private UtilityItem[] _items;

        public UtilitiesTab()
        {
            InitializeComponent();
            _items = UtilityItem.All();
            UtilList.ItemsSource = _items;
            // เลือก Task Manager (index 6) เป็น default
            SelectItem(_items[6]);
        }

        private void Item_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is UtilityItem item)
                SelectItem(item);
        }

        private void SelectItem(UtilityItem item)
        {
            foreach (var it in _items) it.IsSelected = false;
            item.IsSelected = true;

            SideIcon.Text  = item.IconChar;
            SideName.Text  = item.Name;
            SideCmd.Text   = item.Command;
            SideDesc.Text  = item.Description;
            StatusText.Text = "";
            StatusText.Visibility = Visibility.Collapsed;
        }

        private void Execute_Click(object sender, RoutedEventArgs e)
        {
            var item = FindItemByName(SideName.Text);
            if (item == null) return;

            (bool ok, string msg) result;
            var cmd = item.Command ?? "";

            // perfmon /rel → ต้องแตกคำสั่งเป็น exe + args
            if (cmd.StartsWith("perfmon ", StringComparison.OrdinalIgnoreCase))
            {
                var args = cmd.Substring("perfmon".Length).Trim();
                result = ProcessHelper.StartFile("perfmon.exe", args);
            }
            else
            {
                result = ProcessHelper.StartFile(cmd);
            }

            StatusText.Text      = result.msg;
            StatusText.Foreground = result.ok
                ? System.Windows.Media.Brushes.LimeGreen
                : System.Windows.Media.Brushes.OrangeRed;
            StatusText.Visibility = string.IsNullOrEmpty(result.msg) ? Visibility.Collapsed : Visibility.Visible;
        }

        private UtilityItem FindItemByName(string name)
        {
            foreach (var i in _items)
                if (i.Name == name) return i;
            return null;
        }
    }
}
