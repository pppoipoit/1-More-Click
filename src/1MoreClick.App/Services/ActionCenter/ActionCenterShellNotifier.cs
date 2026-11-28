using System;
using System.Runtime.InteropServices;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Sends non-destructive shell refresh notifications for Action Center setting updates.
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
    }
}
