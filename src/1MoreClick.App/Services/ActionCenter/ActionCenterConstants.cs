using System;
using System.Collections.Generic;
using System.IO;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Constants, registry paths, and blob definitions for Security &amp; Maintenance / Action Center.
    /// Based on official owner specification "Action Center 3.md".
    /// </summary>
    public static class ActionCenterConstants
    {
        // ── Windows 7 Global Policy ─────────────────────────────────────────
        public const string Win7PolicyKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        public const string Win7HideSCAHealthValue = "HideSCAHealth";

        // ── Windows 10 & 11 Global Policies ─────────────────────────────────
        public const string Win10PolicyExplorerKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
        public const string Win10DisableNotificationCenterValue = "DisableNotificationCenter";

        // Toast notifications master channel
        public const string ToastBaseKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance";
        public const string ToastEnabledValue = "Enabled";

        // Windows global push notification master switch (Settings > System > Notifications)
        public const string PushNotificationsKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\PushNotifications";
        public const string PushNotificationsToastEnabledValue = "ToastEnabled";

        // Windows Defender Security Center notification policy (HKLM)
        public const string DefenderNotifKey = @"SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Notifications";
        public const string DefenderNotifValue = "DisableNotifications";

        // ── Checks Root (Per-check blobs) ───────────────────────────────────
        public const string Win7ChecksRoot = @"Software\Microsoft\Windows\CurrentVersion\Action Center\Checks";
        public const string Win10ChecksRoot = @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks";
        public const string CheckSettingValueName = "CheckSetting";

        // ── Standard 11 Checks Subkey Paths ─────────────────────────────────
        public static readonly string[] StandardCheckSubkeys = new[]
        {
            "{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.101",  // Windows Troubleshooting
            "{E8433B72-5842-4d43-8645-BC2C35960837}.check.101",  // Network Firewall
            "{E8433B72-5842-4d43-8645-BC2C35960837}.check.100",  // Virus Protection
            "{E8433B72-5842-4d43-8645-BC2C35960837}.check.104",  // Internet Security Settings
            "{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100",  // Windows Backup
            "{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0",    // User Account Control (UAC)
            "{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100",  // File History
            "{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100",  // Drive Status
            "{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800",  // Automatic Maintenance
            "{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100",  // Storage Spaces
            "{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001"  // Work Folders
        };

        // ── 11 Toast Sub-Channels ───────────────────────────────────────────
        public static readonly Dictionary<string, string> SubChannels = new(StringComparer.OrdinalIgnoreCase)
        {
            { "sec_internet",        "Internet Security" },
            { "sec_firewall",        "Network Firewall" },
            { "sec_uac",             "User Account Control" },
            { "sec_virus",           "Virus Protection" },
            { "maint_backup",        "Windows Backup" },
            { "maint_auto",          "Automatic Maintenance" },
            { "maint_drive",         "Drive Status" },
            { "maint_trouble",       "Windows Troubleshooting" },
            { "maint_filehistory",   "File History" },
            { "maint_storage",       "Storage Spaces" },
            { "maint_workfolders",   "Work Folders" }
        };

        // ── Per-check Binary Blobs ──────────────────────────────────────────
        // 36-byte #ACBlob disabling check notifications (unchecked flag = 0 at 0x18)
        public static readonly byte[] DisableBlob = new byte[]
        {
            0x23, 0x00, 0x41, 0x00, 0x43, 0x00, 0x42, 0x00,
            0x6C, 0x00, 0x6F, 0x00, 0x62, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0xE0, 0xE0, 0x7F, 0x06
        };

        /// <summary>
        /// Returns the machine-specific DPAPI-encrypted unchecked CheckSetting blob on Win10/11,
        /// falling back to the 36-byte plaintext unchecked blob on Win7 or if DPAPI fails.
        /// </summary>
        public static byte[] GetDisableBlob()
        {
            if (!ActionCenterOsRouter.IsWin7)
            {
                try
                {
                    return OneMoreClick.Core.DpapiHelper.Protect(
                        OneMoreClick.Core.DpapiHelper.CreateUncheckedPlaintext());
                }
                catch
                {
                    // Fall back to plaintext unchecked blob
                }
            }
            return DisableBlob;
        }

        // 36-byte #ACBlob enabling check notifications (checked state fallback)
        public static readonly byte[] DefaultCheckedBlob = new byte[]
        {
            0x23, 0x00, 0x41, 0x00, 0x43, 0x00, 0x42, 0x00,
            0x6C, 0x00, 0x6F, 0x00, 0x62, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0xE0, 0xE0, 0x7F, 0x06
        };

        // ── Backup Persistence ──────────────────────────────────────────────
        public static readonly string BackupDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "1MoreClick");
        public static readonly string BackupFile = Path.Combine(BackupDir, "actctr_backup.json");
    }
}
