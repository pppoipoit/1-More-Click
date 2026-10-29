$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Replace all occurrences of \\"null\\" with "null"
$content = $content.Replace('\\\"null\\\"', '\"null\"')
[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
Write-Host "Replaced all \\\"null\\\" with \"null\""