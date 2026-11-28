using System;
using OneMoreClick.Core;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Reads and computes the authoritative ON/OFF state of Action Center / Security &amp; Maintenance notifications.
    /// Accurately differentiates Windows 7, Windows 10, and Windows 11 rules.
    /// </summary>
    public static class ActionCenterStateReader
    {
        public static bool ComputeIsOn(Action<string> log = null)
        {
            try
            {
                if (ActionCenterOsRouter.IsWin7)
                {
                    // Win7: HideSCAHealth (1 = disabled/OFF, 0/missing = enabled/ON)
                    var hideRaw = RegistryHelper.ReadValue("HKCU",
                        ActionCenterConstants.Win7PolicyKey,
                        ActionCenterConstants.Win7HideSCAHealthValue);

                    bool win7IsOn = hideRaw == null || !ValueEquals(hideRaw, 1);
                    log?.Invoke($"[LOAD] actctr_off (Win7): HideSCAHealth={hideRaw ?? "null"} -> IsOn={win7IsOn}");
                    return win7IsOn;
                }

                if (ActionCenterOsRouter.IsWin10)
                {
                    // Win10: Notification Center + Toast + Defender
                    bool ncOn = true;
                    var ncRaw = RegistryHelper.ReadValue("HKCU",
                        ActionCenterConstants.Win10PolicyExplorerKey,
                        ActionCenterConstants.Win10DisableNotificationCenterValue);
                    if (ncRaw != null && ValueEquals(ncRaw, 1)) ncOn = false;

                    bool toastOn = true;
                    var toastRaw = RegistryHelper.ReadValue("HKCU",
                        ActionCenterConstants.ToastBaseKey,
                        ActionCenterConstants.ToastEnabledValue);
                    if (toastRaw != null && ValueEquals(toastRaw, 0)) toastOn = false;

                    bool defenderOn = true;
                    var defRaw = RegistryHelper.ReadValue("HKLM",
                        ActionCenterConstants.DefenderNotifKey,
                        ActionCenterConstants.DefenderNotifValue);
                    if (defRaw != null && ValueEquals(defRaw, 1)) defenderOn = false;

                    bool isOn = ncOn && toastOn && defenderOn;
                    log?.Invoke($"[LOAD] actctr_off (Win10): nc={ncOn} toast={toastOn} defender={defenderOn} -> IsOn={isOn}");
                    return isOn;
                }

                // Win11 (22H2+): Toast master + Defender notifications
                // Quick Settings guard: DisableNotificationCenter is intentionally NOT checked because it is excluded on Win11.
                bool w11ToastOn = true;
                var w11ToastRaw = RegistryHelper.ReadValue("HKCU",
                    ActionCenterConstants.ToastBaseKey,
                    ActionCenterConstants.ToastEnabledValue);
                if (w11ToastRaw != null && ValueEquals(w11ToastRaw, 0)) w11ToastOn = false;

                bool w11DefenderOn = true;
                var w11DefRaw = RegistryHelper.ReadValue("HKLM",
                    ActionCenterConstants.DefenderNotifKey,
                    ActionCenterConstants.DefenderNotifValue);
                if (w11DefRaw != null && ValueEquals(w11DefRaw, 1)) w11DefenderOn = false;

                bool win11IsOn = w11ToastOn && w11DefenderOn;
                log?.Invoke($"[LOAD] actctr_off (Win11): toast={w11ToastOn} defender={w11DefenderOn} -> IsOn={win11IsOn}");
                return win11IsOn;
            }
            catch (Exception ex)
            {
                log?.Invoke($"[LOAD] actctr_off ERROR: {ex.Message}");
                return true; // Fail-safe default = factory ON
            }
        }

        private static bool ValueEquals(object actual, int desired)
        {
            if (actual == null) return false;
            try { return Convert.ToInt32(actual) == desired; }
            catch { return false; }
        }
    }
}
