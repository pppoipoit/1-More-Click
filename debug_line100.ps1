$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$idx = $content.IndexOf('fallback HideSCAHealth')
if ($idx -ge 0) {
    $snippet = $content.Substring($idx, 100)
    Write-Host "Found at index $idx"
    Write-Host $snippet
    # Write bytes
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($snippet)
    Write-Host ($bytes -join ' ')
}