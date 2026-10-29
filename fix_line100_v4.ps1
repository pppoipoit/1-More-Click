$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$old = 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");'
$new = 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");'
if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host "Replaced successfully"
} else {
    Write-Host "Pattern not found, trying alternative..."
    $alt = 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \\\"null\\\"} -> IsOn={isOn}\");'
    if ($content.Contains($alt)) {
        $content = $content.Replace($alt, $new)
        [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
        Write-Host "Replaced with alternative pattern"
    } else {
        Write-Host "Neither pattern found"
    }
}