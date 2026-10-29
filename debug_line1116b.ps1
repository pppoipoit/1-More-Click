$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$idx = $content.IndexOf('Fans out to')
Write-Host "Found at: $idx"
$ctx = $content.Substring($idx-30, 150)
Write-Host "Context: [$ctx]"
$bytes = [System.Text.Encoding]::Unicode.GetBytes($ctx)
Write-Host ($bytes -join ' ')