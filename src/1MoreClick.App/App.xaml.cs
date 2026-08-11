using System;
using System.Security.Principal;
using System.Windows;
using OneMoreClick.Core;

namespace OneMoreClick
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (!ElevationHelper.IsAdmin())
            {
                MessageBox.Show(
                    "Administrator privileges required to change system settings.",
                    "Administrator Rights Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Environment.Exit(0);
            }
        }
    }
}