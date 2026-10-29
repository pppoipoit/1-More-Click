$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$idx = $content.IndexOf('fallback HideSCAHealth')
if ($idx -ge 0) {
    $snippet = $content.Substring($idx - 10, 90)
    Write-Host "Full context:"
    Write-Host $snippet
    Write-Host "---"
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($snippet)
    for ($i = 0; $i -lt $bytes.Length; $i++) {
        Write-Host ("{0:X2} " -f $bytes[$i]) -NoNewline
    }
    Write-Host ""
}