$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
# The file has literal backslash-quote: \" 
# In regex: \\ matches literal backslash, \" matches literal quote
$content = $content -replace '\\\\\"', '"'
Set-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Value $content
Write-Host "Fixed backslash-quote"