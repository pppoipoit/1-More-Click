using System;
using System.Collections.Generic;
using Microsoft.Win32;
using OneMoreClick.Core;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Handles global registry policy DWORD values across Windows 7, 10, and 11.
    /// </summary>
    public static class ActionCenterPolicyStore
    {
        public static void ApplyPolicies(
            bool turnOn,
            Action<string> log,
            List<string> failures,
            List<string> messages,
            bool checkGpoRevert)
        {
            // HideSCAHealth (0 = show/ON, 1 = hide/OFF) controls Security & Maintenance tray icon across Win7/10/11
            int desiredHide = turnOn ? 0 : 1;
            ApplyDword("HKCU", ActionCenterConstants.Win7PolicyKey, ActionCenterConstants.Win7HideSCAHealthValue,
                desiredHide, $"HideSCAHealth={desiredHide}", log, failures, messages, checkGpoRevert);

            if (!ActionCenterOsRouter.IsWin7)
            {
                // Win10 only: DisableNotificationCenter (0 = enabled/ON, 1 = disabled/OFF)
                if (ActionCenterOsRouter.CanUseDisableNotificationCenter)
                {
                    int desiredNC = turnOn ? 0 : 1;
                    ApplyDword("HKCU", ActionCenterConstants.Win10PolicyExplorerKey,
                        ActionCenterConstants.Win10DisableNotificationCenterValue, desiredNC,
                        $"DisableNotificationCenter={desiredNC}", log, failures, messages, checkGpoRevert);
                }

                // Win11 Quick Settings guard: remove DisableNotificationCenter if present
                if (ActionCenterOsRouter.IsWin11OrNewer)
                {
                    CleanWin11DisableNotificationCenter(log, failures, messages);
                }

                // Global push notification master switch: ToastEnabled (1 = ON, 0 = OFF)
                // This controls the Settings > System > Notifications master toggle
                int desiredPush = turnOn ? 1 : 0;
                ApplyDword("HKCU", ActionCenterConstants.PushNotificationsKey,
                    ActionCenterConstants.PushNotificationsToastEnabledValue,
                    desiredPush, $"PushNotifications\\ToastEnabled={desiredPush}", log, failures, messages, checkGpoRevert);

                // Toast master channel: Enabled (1 = ON, 0 = OFF)
                int desiredToast = turnOn ? 1 : 0;
                ApplyDword("HKCU", ActionCenterConstants.ToastBaseKey, ActionCenterConstants.ToastEnabledValue,
                    desiredToast, $"SecurityAndMaintenance\\Enabled={desiredToast}", log, failures, messages, checkGpoRevert);

                // Toast sub-channels: Enabled (1 = ON, 0 = OFF)
                foreach (var kvp in ActionCenterConstants.SubChannels)
                {
                    string subKey = ActionCenterConstants.ToastBaseKey + @"\" + kvp.Value;
                    ApplyDword("HKCU", subKey, ActionCenterConstants.ToastEnabledValue, desiredToast,
                        $"{kvp.Value}\\Enabled={desiredToast}", log, failures, messages, checkGpoRevert);
                }

                // Defender notification policy: DisableNotifications (0 = ON/enabled, 1 = OFF/disabled)
                int desiredDef = turnOn ? 0 : 1;
                ApplyDword("HKLM", ActionCenterConstants.DefenderNotifKey, ActionCenterConstants.DefenderNotifValue,
                    desiredDef, $"Defender\\DisableNotifications={desiredDef}", log, failures, messages, checkGpoRevert);
            }

            // Cleanup any past duplicated nested path junk
            CleanJunkNestedKeys(log);
        }

        private static void CleanWin11DisableNotificationCenter(Action<string> log, List<string> failures, List<string> messages)
        {
            var existingNC = RegistryHelper.ReadValue("HKCU", ActionCenterConstants.Win10PolicyExplorerKey,
                ActionCenterConstants.Win10DisableNotificationCenterValue);

            if (existingNC != null && ValueEquals(existingNC, 1))
            {
                try
                {
                    RegistryHelper.DeleteValue("HKCU", ActionCenterConstants.Win10PolicyExplorerKey,
                        ActionCenterConstants.Win10DisableNotificationCenterValue);
                    log?.Invoke("[ACTCTR] Win11: deleted stale DisableNotificationCenter=1 (Quick Settings protection)");
                    messages?.Add("Win11: ลบค่า DisableNotificationCenter เดิม (ป้องกัน Quick Settings)");
                }
                catch (Exception ex)
                {
                    failures?.Add("Win11 DisableNotificationCenter cleanup: " + ex.Message);
                }
            }
            else
            {
                log?.Invoke("[ACTCTR] Win11: skipped DisableNotificationCenter (Quick Settings guard)");
            }
        }

        private static void ApplyDword(
            string hive, string key, string valueName, int desiredValue, string logLabel,
            Action<string> log, List<string> failures, List<string> messages, bool checkGpoRevert)
        {
            try
            {
                var (ok, msg) = RegistryHelper.WriteValue(hive, key, valueName, desiredValue, "DWORD", broadcast: false);
                if (!ok)
                {
                    failures.Add($"{logLabel}: {msg}");
                    log?.Invoke($"FAILED: {logLabel}: {msg}");
                    return;
                }

                System.Threading.Thread.Sleep(50);
                var verify = RegistryHelper.ReadValue(hive, key, valueName);
                bool verified = verify != null && ValueEquals(verify, desiredValue);

                if (verified)
                {
                    log?.Invoke($">> OK: {hive}\\{key}\\{valueName} = {desiredValue} (verified)");
                }
                else
                {
                    string actual = verify == null ? "null" : verify.ToString();
                    if (checkGpoRevert)
                    {
                        failures.Add($"{logLabel}: GPO reverted");
                        string gpoMsg = "เครื่องนี้อยู่ในโดเมน/ถูก GPO คุม ค่าจะถูกเขียนทับกลับ (~ทุก 90 นาที) — ต้องแก้ที่ policy ขององค์กร.";
                        messages.Add(gpoMsg);
                        log?.Invoke($"[ACTCTR-E1] {logLabel}: GPO reverted desired={desiredValue} actual={actual}");
                    }
                    else
                    {
                        failures.Add($"{logLabel}: verify failed (desired={desiredValue}, actual={actual})");
                        log?.Invoke($"VERIFY FAILED: {logLabel}: desired={desiredValue} actual={actual}");
                    }
                }
            }
            catch (Exception ex)
            {
                failures.Add($"{logLabel}: {ex.Message}");
                log?.Invoke($"[ACTCTR-ERR] {logLabel}: {ex.Message}");
            }
        }

        private static void CleanJunkNestedKeys(Action<string> log)
        {
            try
            {
                string junkParent = ActionCenterConstants.ToastBaseKey + @"\Windows.SystemToast.SecurityAndMaintenance";
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView);
                using var junkKey = baseKey.OpenSubKey(junkParent, writable: true);
                if (junkKey != null)
                {
                    foreach (var child in junkKey.GetSubKeyNames())
                    {
                        try { junkKey.DeleteSubKeyTree(child); } catch { }
                    }
                    try { RegistryHelper.DeleteValue("HKCU", junkParent, "Enabled"); } catch { }
                    try { baseKey.DeleteSubKeyTree(junkParent); log?.Invoke("[ACTCTR-D4] Cleaned legacy junk nested key"); } catch { }
                }
            }
            catch { }
        }

        private static bool ValueEquals(object actual, int desired)
        {
            if (actual == null) return false;
            try { return Convert.ToInt32(actual) == desired; }
            catch { return false; }
        }
    }
}
