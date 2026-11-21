$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::Unicode)
$lines = $content -split "`n"
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'ApplySystemAction|shortcut_arrow|ApplyShortcutArrow|SystemSpecialAction') {
        Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
    }
}
