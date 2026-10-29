$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::UTF8)

# Fix 1: GRP3 DebugActctrLog line 2931
$c = $c -replace 'DebugActctrLog\(\$\\\"GRP3 blob \{entryId\} \(\\{entry\.Label\\}\): \{\(turnOn \? \\\\\\\"CHECKED\\\\\\\" : \\\\\\\"UNCHECKED\\\\\\\"\\)\\} ok=\{okBlob\} verified=\{verifiedBlob\} blobLen=\{blob\.Length\}\\;\"\)', 'DebugActctrLog($"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}");'

# Fix 2: GRP3 Log line 2933
$c = $c -replace 'Log\(\$\\\">> OK: GRP3 \{entry\.Label\} = \{\(turnOn \? \\\\\\\"ON\\\\\\\" : \\\\\\\"OFF\\\\\\\"\\)\\} \\(verified\\)\\\"\\)', 'Log($">> OK: GRP3 {entry.Label} = {(turnOn ? \"ON\" : \"OFF\")} (verified)");'

# Fix 3: GRP4 DebugActctrLog line 2947
$c = $c -replace 'DebugActctrLog\(\$\\\"GRP4 HideSCAHealth: desired=\{desiredHide\} ok=\{okHide\} verify=\{verifyHideStr\} verified=\{verifiedHide\}\\;\"\)', 'DebugActctrLog($"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}");'

# Fix 4: GRP4 Log line 2949 - fix the double backslash
$c = $c -replace 'Log\(\$\\\">> OK: \{ActctrPolicyKey\}\\\\\\\\\{ActctrValueName\} = \{desiredHide\} \\(verified\\)\\\"\\)', 'Log($">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desiredHide} (verified)");'

# Fix 5: actctr_off Log line 2959
$c = $c -replace 'Log\(\$\\\">> OK: actctr_off set to \{\(turnOn \? \\\\\\\"ON\\\\\\\" : \\\\\\\"OFF\\\\\\\"\\)\\} \\(all 4 groups verified\\)\\\"\\)', 'Log($">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)");'

# Fix 6: BLOCKED Log line 2964
$c = $c -replace 'Log\(\$\\\"\[BLOCKED\] actctr_off: write/verify failed — \{string\.Join\(\\\\\\\"\\\\\\; \\\\\\\"\\, failures\)\\}\\\"\\)', 'Log($"[BLOCKED] actctr_off: write/verify failed — {string.Join(\"; \", failures)}");'

# Fix 7: BLOCKED DebugActctrLog line 2965
$c = $c -replace 'DebugActctrLog\(\$\\\"BLOCKED: \{string\.Join\(\\\\\\\"\\\\\\; \\\\\\\"\\, failures\)\\}\\\"\\)', 'DebugActctrLog($"BLOCKED: {string.Join(\"; \", failures)}");'

# Fix 8: Remove duplicate GRP1 code that was inserted after DebugActctrLog method (lines 2971-2980)
$c = $c -replace 'private void DebugActctrLog\(string message\)\r\n\s*bool verifiedMaster = okMaster && ValueEquals\(verifyMaster, desiredNotif\);.*?failures\.Add\(\$\\\"master \{ActctrNotifValueName\}: \{msgMaster\\}\"\);', 'private void DebugActctrLog(string message)\r\n        {'

# Fix 9: Fix DebugActctrLog method string interpolation
$c = $c -replace 'var line = \\$\\\"\\{DateTime\\.Now:yyyy-MM-dd HH:mm:ss\\.fff\\} \\{message\\}\\\"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'

[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $c, [Text.Encoding]::UTF8)
Write-Host 'Fixed!'