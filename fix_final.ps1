$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$correctMethods = [IO.File]::ReadAllText('write_fixed_apply.cs')

# Find the start of ApplyActctrToggle
$startIdx = $content.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)')
if ($startIdx -lt 0) { Write-Host "ApplyActctrToggle not found"; exit 1 }

# Find the start of ApplyUacToggle (which comes after DebugActctrLog)
$applyUacIdx = $content.IndexOf('private void ApplyUacToggle', $startIdx)
if ($applyUacIdx -lt 0) { Write-Host "ApplyUacToggle not found"; exit 1 }

# Replace from startIdx to applyUacIdx
$newContent = $content.Substring(0, $startIdx) + $correctMethods + "`n        " + $content.Substring($applyUacIdx)

[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "ApplyActctrToggle and DebugActctrLog methods fixed correctly"