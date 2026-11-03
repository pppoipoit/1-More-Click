$c = [IO.File]::ReadAllText('src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs', [Text.Encoding]::Unicode)
$startIdx = $c.IndexOf('private bool ComputeActctrIsOn()')
if ($startIdx -lt 0) {
    Write-Host "Method not found"
    exit 1
}
$endIdx = $c.IndexOf('private void LoadActctrState', $startIdx)
if ($endIdx -lt 0) {
    Write-Host "End marker not found"
    exit 1
}

$newMethod = Get-Content 'fix_compute.txt' -Raw
$newContent = $c.Substring(0, $startIdx) + $newMethod + $c.Substring($endIdx)
[IO.File]::WriteAllText('src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs', $newContent, [Text.Encoding]::Unicode)
Write-Host "Fixed ComputeActctrIsOn successfully"