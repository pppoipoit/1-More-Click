using System;
using System.Runtime.InteropServices;
using System.ServiceProcess;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Sends non-destructive shell refresh notifications for Action Center setting updates
    /// and restarts the per-user push notification service (WpnUserService*) on Win10/11
    /// so ToastEnabled registry changes take effect immediately.
    /// Never terminates explorer.exe and never requests reboot.
    /// </summary>
    public static class ActionCenterShellNotifier
    {
        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_IDLIST = 0x0000;
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        public static void NotifyShell(Action<string> log = null)
        {
            try
            {
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
                SendMessageTimeout((IntPtr)0xFFFF, WM_SETTINGCHANGE, IntPtr.Zero, IntPtr.Zero, SMTO_ABORTIFHUNG, 5000, out _);
                log?.Invoke("[ACTCTR] Shell notification broadcast sent (SHChangeNotify + WM_SETTINGCHANGE)");
            }
            catch (Exception ex)
            {
                log?.Invoke($"[ACTCTR] Shell notification warning: {ex.Message}");
            }
        }

        /// <summary>
        /// Restarts running WpnUserService* instances on Win10/11 so Windows reloads
        /// PushNotifications\ToastEnabled from the registry immediately without logoff.
        /// </summary>
        public static void RefreshNotificationEngine(Action<string> log = null)
        {
            if (!ActionCenterOsRouter.IsWin7)
            {
                RestartWpnUserServices(log);
            }
            NotifyShell(log);
        }

        private static void RestartWpnUserServices(Action<string> log)
        {
            try
            {
                var services = ServiceController.GetServices();
                foreach (var svc in services)
                {
                    using (svc)
                    {
                        if (!svc.ServiceName.StartsWith("WpnUserService", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (svc.Status != ServiceControllerStatus.Running)
                            continue;

                        try
                        {
                            var timeout = TimeSpan.FromSeconds(5);
                            if (svc.CanStop)
                            {
                                svc.Stop();
                                svc.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
                            }
                            svc.Start();
                            svc.WaitForStatus(ServiceControllerStatus.Running, timeout);
                            log?.Invoke($"[ACTCTR] Restarted {svc.ServiceName} (ToastEnabled cache reloaded)");
                        }
                        catch (Exception ex)
                        {
                            log?.Invoke($"[ACTCTR] {svc.ServiceName} restart warning: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                log?.Invoke($"[ACTCTR] WpnUserService enumeration warning: {ex.Message}");
            }
        }
    }
}
