$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find both CaptureReviveSpecs
$pattern = 'private List<ReviveItemSpec> CaptureReviveSpecs'
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, $pattern)
Write-Host "CaptureReviveSpecs found $($matches.Count) times"
foreach ($m in $matches) {
    Write-Host "  At index $($m.Index)"
}

# Remove the first one (from first CaptureReviveSpecs to second CaptureReviveSpecs)
if ($matches.Count -eq 2) {
    $first = $matches[0].Index
    $second = $matches[1].Index
    # Remove from first to just before second
    $newContent = $content.Substring(0, $first) + $content.Substring($second)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
    Write-Host "Removed first CaptureReviveSpecs (from $first to $second)"
}