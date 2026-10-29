$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::UTF8)

# Fix 1: GRP3 DebugActctrLog line - fix escaped quotes
$c = $c -replace 'DebugActctrLog\(\$\\\"GRP3 blob \{entryId\} \(\\{entry\.Label\\}\): \{\(turnOn \? \\\\\\\"CHECKED\\\\\\\" : \\\\\\\"UNCHECKED\\\\\\\"\\)\\} ok=\{okBlob\} verified=\{verifiedBlob\} blobLen=\{blob\.Length\}\\;\"\)', 'DebugActctrLog($"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}");'

# Fix 2: GRP3 Log line
$c = $c -replace 'Log\(\$\\\">> OK: GRP3 \{entry\.Label\} = \{\(turnOn \? \\\\\\\"ON\\\\\\\" : \\\\\\\"OFF\\\\\\\"\\)\\} \\(verified\\)\\\"\\)', 'Log($">> OK: GRP3 {entry.Label} = {(turnOn ? \"ON\" : \"OFF\")} (verified)");'

# Fix 3: actctr_off Log line
$c = $c -replace 'Log\(\$\\\">> OK: actctr_off set to \{\(turnOn \? \\\\\\\"ON\\\\\\\" : \\\\\\\"OFF\\\\\\\"\\)\\} \\(all 4 groups verified\\)\\\"\\)', 'Log($">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)");'

# Fix 4: BLOCKED DebugActctrLog line
$c = $c -replace 'DebugActctrLog\(\$\\\"BLOCKED: \{string\.Join\\(\\\\\\\"\\\\; \\\\\\\"\\, failures\)\\}\\\"\\)', 'DebugActctrLog($"BLOCKED: {string.Join(\"; \", failures)}");'

# Fix 5: GRP4 Log line
$c = $c -replace 'Log\(\$\\\">> OK: \{ActctrPolicyKey\}\\\\\\\\\{ActctrValueName\} = \{desiredHide\} \\(verified\\)\\\"\\)', 'Log($">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desiredHide} (verified)");'

# Fix 6: GRP4 DebugActctrLog line
$c = $c -replace 'DebugActctrLog\(\$\\\"GRP4 HideSCAHealth: desired=\{desiredHide\} ok=\{okHide\} verify=\{verifyHideStr\} verified=\{verifiedHide\}\\;\"\)', 'DebugActctrLog($"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}");'

# Fix 7: Fix DebugActctrLog method string interpolation
$c = $c -replace 'var line = \\$\\\"\\{DateTime\\.Now:yyyy-MM-dd HH:mm:ss\\.fff\\} \\{message\\}\\\"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'

[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $c, [Text.Encoding]::UTF8)
Write-Host 'Fixed!'