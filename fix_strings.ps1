$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')

# Fix the specific problematic patterns in the file
# Pattern 1: \"\"null\"\" in interpolated strings -> replace with \"null\" (but as a variable)
# Actually, let's replace the entire problematic log lines with simpler versions

$content = [System.Text.Encoding]::UTF8.GetString($bytes)

# Fix ComputeActctrIsOn log line
$content = $content -replace 'Log\(\$"\[LOAD\] actctr_off: fallback HideSCAHealth=\{hideRaw \?\? \"\"\"\"null\"\"\"\"\} -> IsOn=\{isOn\}"\)', 'Log($"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"\"null\"\"} -> IsOn={isOn}")'

# Fix ApplyActctrToggle log lines
$content = $content -replace 'DebugActctrLog\(\$"Requested state: \{(turnOn \? \"\"\"\"ON/enabled\"\"\"\" : \"\"\"\"OFF/disabled\"\"\"\")\}"\)', 'DebugActctrLog($"Requested state: {(turnOn ? \"\"ON/enabled\"\" : \"\"OFF/disabled\"\")}")'
$content = $content -replace 'Log\(\$">> OK: master notification channel \{ActctrNotifValueName\}=\{desiredNotif\} \(verified\)"\)', 'Log($">> OK: master notification channel {ActctrNotifValueName}={desiredNotif} (verified)")'
$content = $content -replace 'DebugActctrLog\(\$"GRP1 master: desired=\{desiredNotif\} ok=\{okMaster\} verify=\{verifyMasterStr\} verified=\{verifiedMaster\}"\)', 'DebugActctrLog($"GRP1 master: desired={desiredNotif} ok={okMaster} verify={verifyMasterStr} verified={verifiedMaster}")'
$content = $content -replace 'Log\(\$">> OK: \{ActctrPolicyKey\}\\{ActctrValueName\} = \{desiredHide\} \(verified\)"\)', 'Log($">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desiredHide} (verified)")'
$content = $content -replace 'DebugActctrLog\(\$"GRP4 HideSCAHealth: desired=\{desiredHide\} ok=\{okHide\} verify=\{verifyHideStr\} verified=\{verifiedHide\}"\)', 'DebugActctrLog($"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}")'
$content = $content -replace 'Log\(\$">> OK: actctr_off 2 core groups verified \(NO BLOBS, NO FAKE SUB-CHANNELS\) \(turnOn=\{turnOn\}\)"\)', 'Log($">> OK: actctr_off 2 core groups verified (NO BLOBS, NO FAKE SUB-CHANNELS) (turnOn={turnOn})")'
$content = $content -replace 'Log\(\$"\[BLOCKED\] actctr_off: write/verify failed — \{string\.Join\(\"; \", failures\}\)"\)', 'Log($"[BLOCKED] actctr_off: write/verify failed — {string.Join(\"; \", failures)}")'
$content = $content -replace 'DebugActctrLog\(\$"BLOCKED: \{string\.Join\(\"; \", failures\}\)"\)', 'DebugActctrLog($"BLOCKED: {string.Join(\"; \", failures)}")'

[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
Write-Host "Fixed string escaping"