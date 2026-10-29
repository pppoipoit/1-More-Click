$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::UTF8)

$old = @'
        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            try
            {
                DebugActctrLog("--- ApplyActctrToggle START ---");
                DebugActctrLog($"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}");

                // Use ActionCenterManager to write to HKLM\Action Center\Checks
                OneMoreClick.Models.ActionCenterManager.ExecuteToggleAction(turnOn);

                item.IsOn = turnOn;
                Log($">> OK: Action Center checkboxes updated (" + (turnOn ? "ON" : "OFF") + ")");
                DebugActctrLog($"Action Center updated: " + (turnOn ? "ON" : "OFF"));

                DebugActctrLog("--- ApplyActctrToggle END ---");
            }
            catch (Exception ex)
            {
                Log($"[APPLY] actctr_off: EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"StackTrace: {ex.StackTrace}");
                item.IsOn = !turnOne;
            }
        }
'@

$new = @'
        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            DebugActctrLog("--- ApplyActctrToggle START ---");
            DebugActctrLog($"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}");

            // Win7: actctr_off has no equivalent — drop write + log tsundere
            if (OSCapabilityService.Current.IsWin7)
            {
                DebugActctrLog("Win7: actctr_off has no Win7 equivalent - write skipped.");
                Log("[Win7] actctr_off バカ！Windows 7ではサポートされていません");
                item.IsOn = turnOn;
                DebugActctrLog("--- ApplyActctrToggle END ---");
                return;
            }

            bool allVerified = true;
            var failures = new List<string>();

            int desiredNotif = turnOn ? 1 : 0;
            int desiredHide = turnOn ? 0 : 1;

            // ====== GRP1: Master notification channel ======
            var (okMaster, msgMaster) = RegistryHelper.WriteValue(
                "HKCU", ActctrNotifBaseKey, ActctrNotifValueName, desiredNotif, "DWORD", broadcast: false);
            var verifyMaster = RegistryHelper.ReadValue("HKCU", ActctrNotifBaseKey, ActctrNotifValueName);
            bool verifiedMaster = okMaster && ValueEquals(verifyMaster, desiredNotif);
            string verifyMasterStr = verifyMaster?.ToString() ?? "null";
            DebugActctrLog($"GRP1 master: desired={desiredNotif} ok={okMaster} verify={verifyMasterStr} verified={verifiedMaster}");
            if (verifiedMaster)
                Log($">> OK: master notification channel {ActctrNotifValueName}={desiredNotif} (verified)");
            else
            {
                allVerified = false;
                failures.Add($"master {ActctrNotifValueName}: {msgMaster}");
            }

            // ====== GRP2: 11 sub-channels ======
            foreach (var kvp in ActctrSubChannelKeys)
            {
                string subChannel = kvp.Value;
                string subKey = ActctrNotifBaseKey + "\" + subChannel;
                var (okSub, msgSub) = RegistryHelper.WriteValue(
                    "HKCU", subKey, ActctrNotifValueName, desiredNotif, "DWORD", broadcast: false);
                var verifySub = RegistryHelper.ReadValue("HKCU", subKey, ActctrNotifValueName);
                bool verifiedSub = okSub && ValueEquals(verifySub, desiredNotif);
                string verifySubStr = verifySub?.ToString() ?? "null";
                DebugActctrLog($"GRP2 sub '{subChannel}': desired={desiredNotif} ok={okSub} verify={verifySubStr} verified={verifiedSub}");
                if (verifiedSub)
                    Log($">> OK: sub-channel '{subChannel}' {ActctrNotifValueName}={desiredNotif} (verified)");
                else
                {
                    allVerified = false;
                    failures.Add($"sub-channel {subChannel}: {msgSub}");
                }
            }
'@