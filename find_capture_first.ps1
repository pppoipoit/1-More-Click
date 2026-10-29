$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find first CaptureReviveSpecs
$pattern = 'private List<ReviveItemSpec> CaptureReviveSpecs'
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, $pattern)
Write-Host "CaptureReviveSpecs found $($matches.Count) times"
foreach ($m in $matches) {
    Write-Host "  At index $($m.Index)"
}