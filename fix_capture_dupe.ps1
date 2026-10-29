$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find both CaptureReviveSpecs
$pattern = 'private List<ReviveItemSpec> CaptureReviveSpecs'
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, $pattern)
Write-Host "CaptureReviveSpecs found $($matches.Count) times"
foreach ($m in $matches) {
    Write-Host "  At index $($m.Index)"
}

# Remove the first one (keep the second one which is followed by unique methods)
if ($matches.Count -eq 2) {
    $first = $matches[0].Index
    $second = $matches[1].Index
    # Find the end of the first CaptureReviveSpecs (start of second LoadActctrState)
    $afterFirst = $content.IndexOf('private void LoadActctrState', $first)
    if ($afterFirst -gt $first) {
        # Remove from first CaptureReviveSpecs to just before second LoadActctrState
        $newContent = $content.Substring(0, $first) + $content.Substring($afterFirst)
        [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
        Write-Host "Removed first CaptureReviveSpecs"
    }
}