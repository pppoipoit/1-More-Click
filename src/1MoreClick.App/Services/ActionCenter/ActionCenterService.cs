using System;
using System.Collections.Generic;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// High-level coordinator service for Action Center / Security &amp; Maintenance notifications.
    /// Provides simple, reliable endpoints for UI tabs and deferred queue operations.
    /// </summary>
    public static class ActionCenterService
    {
        public static bool ComputeIsOn(Action<string> log = null)
        {
            return ActionCenterStateReader.ComputeIsOn(log);
        }

        public static void RefreshShell(Action<string> log = null)
        {
            ActionCenterShellNotifier.NotifyShell(log);
        }

        public static bool ApplyToggle(
            CfgItemVm item,
            bool turnOn,
            Action<string> log,
            List<(string id, string message)> applyMessages)
        {
            var failures = new List<string>();
            var messages = new List<string>();

            bool domainJoined = CheckDomainJoined();
            bool gpoManaged = CheckGpoManaged();
            bool e1Blocked = domainJoined || gpoManaged;

            if (e1Blocked)
            {
                log?.Invoke($"[ACTCTR-E1] Domain={domainJoined} GPO={gpoManaged}");
            }

            // 1. Apply global DWORD policies per OS
            ActionCenterPolicyStore.ApplyPolicies(turnOn, log, failures, messages, e1Blocked);

            // 2. Apply per-check binary blobs under Checks
            ActionCenterBlobStore.WriteBlobs(turnOn, log, failures);

            // 3. Refresh push notification service & shell so ToastEnabled takes effect immediately
            ActionCenterShellNotifier.RefreshNotificationEngine(log);

            // 4. Read-back verification
            bool authoritativeIsOn = ActionCenterStateReader.ComputeIsOn(log);

            bool success = (authoritativeIsOn == turnOn);
            if (item != null)
            {
                item.IsOn = authoritativeIsOn;
                if (success)
                {
                    item.IsBlocked = false;
                    log?.Invoke($">> OK: actctr_off set to {(turnOn ? "ON" : "OFF")} (read-back agrees)");
                    if (failures.Count > 0)
                    {
                        log?.Invoke($"[ACTCTR-WARN] Partial sub-write warning(s): {string.Join("; ", failures)}");
                    }
                }
                else
                {
                    item.IsBlocked = true;
                    log?.Invoke($"BLOCKED: actctr_off desired={(turnOn ? "ON" : "OFF")} read-back={(authoritativeIsOn ? "ON" : "OFF")}");

                    if (e1Blocked)
                    {
                        string gpoMsg = "เครื่องนี้อยู่ในโดเมน/ถูก GPO คุม ค่าจะถูกเขียนทับกลับ (~ทุก 90 นาที) — ต้องแก้ที่ policy ขององค์กร.";
                        messages.Add(gpoMsg);
                        log?.Invoke($"[ACTCTR-E1] {gpoMsg}");
                    }

                    if (failures.Count > 0)
                    {
                        messages.Add(ClassifyWriteFailure(failures[0]));
                    }
                }
            }

            if (applyMessages != null)
            {
                foreach (var m in messages)
                {
                    applyMessages.Add(("actctr_off", m));
                }
            }

            return success;
        }

        private static bool CheckDomainJoined()
        {
            try
            {
                var (ok, output) = ProcessHelper.RunCommand("wmic computersystem get partofdomain /format:value", 5000, null);
                if (ok && output.IndexOf("PartOfDomain=True", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            catch { }

            try
            {
                return Environment.UserDomainName != Environment.MachineName;
            }
            catch
            {
                return false;
            }
        }

        private static bool CheckGpoManaged()
        {
            try
            {
                var ep = RegistryHelper.ReadValue("HKLM", ActionCenterConstants.Win10PolicyExplorerKey, "");
                var dp = RegistryHelper.ReadValue("HKLM", ActionCenterConstants.DefenderNotifKey, "");
                return ep != null || dp != null;
            }
            catch
            {
                return false;
            }
        }

        private static string ClassifyWriteFailure(string errorOrMsg)
        {
            string msg = errorOrMsg ?? "";
            if (msg.IndexOf("UnauthorizedAccess", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("access denied", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "BLOCKED: สิทธิ์ไม่พอ — กรุณารันในฐานะ Administrator";
            }
            if (msg.IndexOf("GPO reverted", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "BLOCKED: ถูก GPO คุม — ค่าจะถูกเขียนทับกลับ";
            }
            return "BLOCKED: " + msg;
        }
    }
}
