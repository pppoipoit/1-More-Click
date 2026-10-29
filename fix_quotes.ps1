$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$content = $content -replace '\\\\\"', '"'
Set-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Value $content
Write-Host "Fixed double-escaped quotes"