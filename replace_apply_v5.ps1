$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$newMethod = [IO.File]::ReadAllText('apply_new.txt')

# Find the start of ApplyActctrToggle
$startIdx = $content.IndexOf("private void ApplyActctrToggle(CfgItemVm item, bool turnOn)")
if ($startIdx -lt 0) { Write-Host "Method not found"; exit 1 }

# Find the start of DebugActctrLog (which comes right after ApplyActctrToggle)
$debugLogIdx = $content.IndexOf("private void DebugActctrLog(string message)", $startIdx)
if ($debugLogIdx -lt 0) { Write-Host "DebugActctrLog not found"; exit 1 }

# Replace from startIdx to debugLogIdx
$newContent = $content.Substring(0, $startIdx) + $newMethod + "`n`n" + $content.Substring($debugLogIdx)

[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "Replaced ApplyActctrToggle"