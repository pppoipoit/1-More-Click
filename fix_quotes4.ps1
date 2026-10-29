$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
# Use .NET Regex directly
$regex = [System.Text.RegularExpressions.Regex]::new('\\"')
$content = $regex.Replace($content, '"')
Set-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Value $content
Write-Host "Fixed backslash-quote with .NET Regex"