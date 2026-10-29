$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# The actual string has double backslash-doublequote: \\"null\\"
$old = 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \\\"null\\\"} -> IsOn={isOn}\");'
$new = 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");'

# Check if old exists
if ($content.Contains($old)) {
    Write-Host "Found exact match"
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host "Replaced successfully"
} else {
    Write-Host "Not found with exact match"
    # Try with different escaping
    $alt1 = 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");'
    if ($content.Contains($alt1)) {
        Write-Host "Found alt1"
        $content = $content.Replace($alt1, $new)
        [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
        Write-Host "Replaced alt1"
    } else {
        Write-Host "Not found with alt1 either"
        # Use regex
        $content = [System.Text.RegularExpressions.Regex]::Replace($content, 'Log\(\$\\"\[LOAD\] actctr_off: fallback HideSCAHealth=\{hideRaw \?\? \\\\\\\\\\"null\\\\\\\\\\"\} -> IsOn=\{isOn\}\\\"\)\;', 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");')
        [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
        Write-Host "Replaced via regex"
    }
}