$bytes = [IO.File]::ReadAllBytes('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$text = [System.Text.Encoding]::Unicode.GetString($bytes)

# Fix 1: GRP3 blob DebugActctrLog
$text = $text -replace 'DebugActctrLog\$\"GRP3 blob \{entryId\} \(\\{entry\.Label\\}\): \{\(turnOn \? \\\"CHECKED\\\" : \\\"UNCHECKED\\\"\)\} ok=\{okBlob\} verified=\{verifiedBlob\} blobLen=\{blob\.Length\}\"\);', 'DebugActctrLog($"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}");'

# Fix 2: GRP4 DebugActctrLog
$text = $text -replace 'DebugActctrLog\$\"GRP4 HideSCAHealth: desired=\{desiredHide\} ok=\{okHide\} verify=\{verifyHideStr\} verified=\{verifiedHide\}\"\);', 'DebugActctrLog($"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}");'

# Fix 3: Log actctr_off set to ON/OFF
$text = $text -replace 'Log\$\"\>\> OK: actctr_off set to \{\(turnOn \? \\\"ON\\\" : \\\"OFF\\\"\)\} \(all 4 groups verified\)\"\);', 'Log($">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)");'

# Fix 4: DebugActctrLog BLOCKED
$text = $text -replace 'DebugActctrLog\$\"BLOCKED: \{string\.Join\\(\\\"; \\\", failures\)\}\"\);', 'DebugActctrLog($"BLOCKED: {string.Join(\"; \", failures)}");'

# Fix 5: Remove leftover Requested state line and garbled code
$text = $text -replace 'DebugActctrLog\$\"Requested state: \{\(turnOn \? \"ON/enabled\" : \"OFF/disabled\"\)\}\"\);\r\n\r\n                \r\n                \r\n                item\.IsOn = turnOn;\r\n                \r\n                \r\n                \r\n            \{\r\n                \r\n                \r\n                \r\n        \{', ''

# Fix 6: Fix DebugActctrLog method string interpolation
$text = $text -replace 'var line = \$\"\{DateTime\.Now:yyyy-MM-dd HH:mm:ss\.fff\} \{message\}\"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'

$bytesOut = [System.Text.Encoding]::Unicode.GetBytes($text)
[IO.File]::WriteAllBytes('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $bytesOut)
Write-Host 'Done'