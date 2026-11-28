using System;
using OneMoreClick.Core;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Routes Action Center / Security &amp; Maintenance policies according to Windows version.
    /// Ensures Windows 11 Quick Settings (Wi-Fi/Volume flyout) is never broken.
    /// </summary>
    public static class ActionCenterOsRouter
    {
        public static bool IsWin7 => OSCapabilityService.Current.IsWin7;
        public static bool IsWin11OrNewer => OSCapabilityService.Current.IsWin11OrNewer;
        public static bool IsWin10 => !IsWin7 && !IsWin11OrNewer;

        /// <summary>
        /// DisableNotificationCenter policy is valid and safe ONLY on Windows 10.
        /// On Windows 11 22H2+, it disables the entire Action Center flyout including Quick Settings.
        /// </summary>
        public static bool CanUseDisableNotificationCenter => IsWin10;

        /// <summary>
        /// Root registry path for per-check notification settings.
        /// </summary>
        public static string ChecksRoot => IsWin7
            ? ActionCenterConstants.Win7ChecksRoot
            : ActionCenterConstants.Win10ChecksRoot;
    }
}
