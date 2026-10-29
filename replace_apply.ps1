$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$newMethod = Get-Content 'apply_fixed.txt' -Raw

$startIdx = $content.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)')
if ($startIdx -lt 0) { Write-Host "Method not found"; exit 1 }

$endMarker = 'DebugActctrLog("--- ApplyActctrToggle END ---");'
$endIdx = $content.IndexOf($endMarker, $startIdx)
if ($endIdx -lt 0) { Write-Host "End marker not found"; exit 1 }

$braceIdx = $content.IndexOf('}', $endIdx)
if ($braceIdx -lt 0) { Write-Host "Closing brace not found"; exit 1 }
$braceIdx++

$newContent = $content.Substring(0, $startIdx) + $newMethod + $content.Substring($braceIdx)

[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "First ApplyActctrToggle replaced successfully"