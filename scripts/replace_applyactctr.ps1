$content = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')

# Find the start of ApplyActctrToggle
$startIdx = $content.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)')
if ($startIdx -lt 0) { Write-Host "Method not found"; exit 1 }

# Find the end of ApplyActctrToggle - look for "DebugActctrLog(\"--- ApplyActctrToggle END ---\");" followed by "}"
$endMarker = 'DebugActctrLog("--- ApplyActctrToggle END ---");'
$endMarkerIdx = $content.IndexOf($endMarker, $startIdx)
if ($endMarkerIdx -lt 0) { Write-Host "End marker not found"; exit 1 }

# Find the closing brace after the end marker
$braceIdx = $content.IndexOf('}', $endMarkerIdx)
if ($braceIdx -lt 0) { Write-Host "Closing brace not found"; exit 1 }

# The method ends after the closing brace and newline
$endIdx = $braceIdx + 1

Write-Host "Method found at $startIdx to $endIdx"

# Read new method from file
$newMethod = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\scripts\applyactctr_newmethod.txt')

# Replace the method
$newContent = $content.Substring(0, $startIdx) + $newMethod + $content.Substring($endIdx)

# Write back
[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "ApplyActctrToggle replaced successfully"