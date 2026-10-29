$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$idx = $content.IndexOf('HideSCAHealth=')
if ($idx -ge 0) {
    $context = $content.Substring($idx, 60)
    Write-Host "Context: [$context]"
    $bytes = [System.Text.Encoding]::Unicode.GetBytes($context)
    Write-Host ($bytes -join ' ')
} else {
    Write-Host "Not found"
}