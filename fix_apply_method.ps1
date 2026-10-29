$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw

# Find the start of ApplyActctrToggle
$startIdx = $content.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)')
if ($startIdx -lt 0) { Write-Host "ApplyActctrToggle not found"; exit 1 }

# Find the start of DebugActctrLog method (which got merged in)
$debugLogIdx = $content.IndexOf('private void DebugActctrLog(string message)', $startIdx)
if ($debugLogIdx -lt 0) { Write-Host "DebugActctrLog not found"; exit 1 }

# Find the start of ApplyUacToggle (which comes after DebugActctrLog)
$applyUacIdx = $content.IndexOf('private void ApplyUacToggle', $debugLogIdx)
if ($applyUacIdx -lt 0) { Write-Host "ApplyUacToggle not found"; exit 1 }

# The correct ApplyActctrToggle method should be between startIdx and debugLogIdx
# But it's corrupted. Let me replace from startIdx to applyUacIdx with the correct methods.

$correctMethods = @"
        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            DebugActctrLog("--- ApplyActctrToggle START ---");
            DebugActctrLog($\"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}\");

            // Win7: actctr_off has no equivalent — drop write + log tsundere
            if (OSCapabilityService.Current.IsWin7)
            {
                DebugActctrLog("Win7: actctr_off has no Win7 equivalent - write skipped.");
                Log("[Win7] actctr_off บากะ! ไม่รองรับบน Windows 7");
                item.IsOn = turnOn; // Keep UI in sync even though we skip write
                DebugActctrLog("--- ApplyActctrToggle END ---");
                return;
            }

            bool allVerified = true;
            var failures = new List<string>();

            int desiredNotif = turnOn ? 1 : 0;
            int desiredHide = turnOn ? 0 : 1; // HideSCAHealth: 1=OFF, 0=ON

            // ====== GRP1: Master notification channel ======
            var (okMaster, msgMaster) = RegistryHelper.WriteValue(
                "HKCU", ActctrNotifBaseKey, ActctrNotifValueName, desiredNotif, "DWORD", broadcast: false);
            var verifyMaster = RegistryHelper.ReadValue("HKCU", ActctrNotifBaseKey, ActctrNotifValueName);
            bool verifiedMaster = okMaster && ValueEquals(verifyMaster, desiredNotif);
            string verifyMasterStr = verifyMaster?.ToString() ?? "null";
            DebugActctrLog($\"GRP1 master: desired={desiredNotif} ok={okMaster} verify={verifyMasterStr} verified={verifiedMaster}\");
            if (verifiedMaster)
            {
                Log($\">> OK: master notification channel {ActctrNotifValueName}={desiredNotif} (verified)\");
            }
            else
            {
                allVerified = false;
                failures.Add($\"master {ActctrNotifValueName}: {msgMaster}\");
            }

            // ====== GRP4: Legacy HideSCAHealth (controls System Tray icon) ======
            var (okHide, msgHide) = RegistryHelper.WriteValue(
                "HKCU", ActctrPolicyKey, ActctrValueName, desiredHide, "DWORD", broadcast: false);
            var verifyHide = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
            bool verifiedHide = okHide && ValueEquals(verifyHide, desiredHide);
            string verifyHideStr = verifyHide?.ToString() ?? "null";
            DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");
            if (verifiedHide)
            {
                Log($\">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desiredHide} (verified)\");
            }
            else
            {
                allVerified = false;
                failures.Add($\"HideSCAHealth: {msgHide}\");
            }

            if (allVerified)
            {
                item.IsOn = turnOn;
                Log($\">> OK: actctr_off 2 core groups verified (NO BLOBS, NO FAKE SUB-CHANNELS) (turnOn={turnOn})\");
            }
            else
            {
                // Revert toggle on ANY failure
                item.IsOn = !turnOn;
                Log($\"[BLOCKED] actctr_off: write/verify failed — {string.Join(\"; \", failures)}\");
                DebugActctrLog($\"BLOCKED: {string.Join(\"; \", failures)}\");
            }

            DebugActctrLog("--- ApplyActctrToggle END ---");
        }

        private void DebugActctrLog(string message)
        {
            try
            {
                var exeFolder = AppDomain.CurrentDomain.BaseDirectory;
                var logPath = System.IO.Path.Combine(exeFolder, \"debug_actctr.log\");
                var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";
                System.IO.File.AppendAllText(logPath, line + Environment.NewLine);
            }
            catch
            {
                // never throw from debug logging
            }
        }

"@

# Replace from startIdx to applyUacIdx
$newContent = $content.Substring(0, $startIdx) + $correctMethods + $content.Substring($applyUacIdx)

[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "ApplyActctrToggle and DebugActctrLog methods fixed"