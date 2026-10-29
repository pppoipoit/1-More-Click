$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Show what's after the second LoadActctrState (index 115982)
$ctx = $content.Substring(115982, 5000)
Write-Host $ctx