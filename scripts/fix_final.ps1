$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::UTF8)

$c = $c -replace 'private void ApplyActctrToggle\(CfgItemVm item, bool turnOn\)\s*\{.*?DebugActctrLog\("--- ApplyActctrToggle END ---"\);\s*\}', @'
        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            DebugActctrLog("--- ApplyActctrToggle START ---");
            DebugActctrLog($"Requested state: {(turnOn ? "ON/enabled" : "OFF/disabled")}");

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
'@, 's')