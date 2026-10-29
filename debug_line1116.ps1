$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$idx = $content.IndexOf('Merged row')
Write-Host "Found at: $idx"
$ctx = $content.Substring($idx, 120)
Write-Host "Context: [$ctx]"
$bytes = [System.Text.Encoding]::Unicode.GetBytes($ctx)
Write-Host ($bytes -join ' ')