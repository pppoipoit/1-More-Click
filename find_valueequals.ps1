$content = [System.IO.File]::ReadAllText('e:\Project\1MOREC~1\1MOREC~1.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$lines = $content -split "`r`n"
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'ValueEquals') {
        Write-Host "Line $($i+1): $($lines[$i].Trim())"
    }
}