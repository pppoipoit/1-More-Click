$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$idx = $content.IndexOf('null')
$context = $content.Substring($idx-10, 20)
Write-Host "Context: [$context]"
$bytes = [System.Text.Encoding]::Unicode.GetBytes($context)
Write-Host ($bytes -join ' ')