$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$newMethod = [IO.File]::ReadAllText('compute_new.txt')

# Find the start of ComputeActctrIsOn
$startIdx = $content.IndexOf("private bool ComputeActctrIsOn()")
if ($startIdx -lt 0) { Write-Host "Method not found"; exit 1 }

# Find the end of the method (next "private " or "public " after the method)
$nextMethodIdx = $content.IndexOf("private void LoadActctrState", $startIdx)
if ($nextMethodIdx -lt 0) { Write-Host "Next method not found"; exit 1 }

# Replace
$newContent = $content.Substring(0, $startIdx) + $newMethod + "`n" + $content.Substring($nextMethodIdx)

[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "Replaced ComputeActctrIsOn"