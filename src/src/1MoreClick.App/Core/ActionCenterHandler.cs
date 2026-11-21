using System;
using System.Collections.Generic;
using System.IO;
using OneMoreClick.Core;

namespace OneMoreClick.Core
{
    public sealed class ActionCenterHandler
    {
        private readonly Action<string> _log;
        private readonly Action<string> _debugLog;

        public ActionCenterHandler(Action<string> log, Action<string> debugLog = null)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _debugLog = debugLog ?? DefaultDebugLog;
        }

        public bool Toggle(bool disable)
        {
            _debugLog("--- ActionCenterHandler.Toggle START (Registry Policy Mode) ---");
            _debugLog($"Requested state: {(disable ? "DISABLE notifications" : "ENABLE notifications")}");

            var os = OSCapabilityService.Current;
            var failures = new List<string>();

            int disableNotifCenterVal = disable ? 1 : 0;
            int hideSCAVal = disable ? 1 : 0;

            const string policyExplorerKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
            const string legacyExplorerKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";

            if (os.IsWin7)
            {
                int enableBalloonVal = disable ? 0 : 1;
                WriteAndVerifyRegistry("HKCU", policyExplorerKey, "EnableBalloonTips", enableBalloonVal, Microsoft.Win32.RegistryValueKind.DWord, failures);
                _debugLog($"[Win7] Applied EnableBalloonTips policy (notifications {(disable ? "hidden" : "shown")}).");
                _log("[Win7] actctr_off บากะ! ไม่รองรับบน Windows 7");
            }
            else
            {
                WriteAndVerifyRegistry("HKCU", policyExplorerKey, "DisableNotificationCenter", disableNotifCenterVal, Microsoft.Win32.RegistryValueKind.DWord, failures);
                WriteAndVerifyRegistry("HKCU", legacyExplorerKey, "HideSCAHealth", hideSCAVal, Microsoft.Win32.RegistryValueKind.DWord, failures);
            }

            bool success = failures.Count == 0;
            if (success)
            {
                _debugLog($">> OK: actctr_off set to {(disable ? "OFF" : "ON")} via Registry Policy.");
            }
            else
            {
                _debugLog($"BLOCKED: actctr_off failed. Failures: {string.Join(", ", failures)}");
            }

            _debugLog("--- ActionCenterHandler.Toggle END ---");
            return success;
        }

        public bool ComputeIsOn()
        {
            try
            {
                var os = OSCapabilityService.Current;
                const string policyExplorerKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
                const string legacyExplorerKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";

                if (os.IsWin7)
                {
                    var balloon = RegistryHelper.ReadValue("HKCU", policyExplorerKey, "EnableBalloonTips");
                    if (balloon != null && Convert.ToInt32(balloon) == 0) return false;
                    return true;
                }
                else
                {
                    var disableNC = RegistryHelper.ReadValue("HKCU", policyExplorerKey, "DisableNotificationCenter");
                    var hideSCA = RegistryHelper.ReadValue("HKCU", legacyExplorerKey, "HideSCAHealth");

                    if (disableNC != null && Convert.ToInt32(disableNC) == 1) return false;
                    if (hideSCA != null && Convert.ToInt32(hideSCA) == 1) return false;

                    return true;
                }
            }
            catch (Exception ex)
            {
                _debugLog($"[ERROR] ComputeIsOn: {ex.Message}");
                return true;
            }
        }

        private void WriteAndVerifyRegistry(string hive, string key, string valueName, int value, Microsoft.Win32.RegistryValueKind kind, List<string> failures)
        {
            var (ok, msg) = RegistryHelper.WriteValue(hive, key, valueName, value, kind == Microsoft.Win32.RegistryValueKind.DWord ? "DWORD" : "BINARY", broadcast: false);
            var verify = RegistryHelper.ReadValue(hive, key, valueName);
            bool verified = ok && verify != null && Convert.ToInt32(verify) == value;

            _debugLog($"[{hive}] {key}\\{valueName}: desired={value} ok={ok} verify={verify ?? "null"} verified={verified}");

            if (!verified)
            {
                failures.Add($"{key}\\{valueName}");
            }
        }

        private void DefaultDebugLog(string message)
        {
            try
            {
                var exeFolder = AppDomain.CurrentDomain.BaseDirectory;
                var logPath = Path.Combine(exeFolder, "debug_actctr.log");
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}";
                File.AppendAllText(logPath, line + Environment.NewLine);
            }
            catch { }
        }
    }
}
