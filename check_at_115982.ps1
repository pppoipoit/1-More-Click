$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$ctx = $content.Substring(115900, 200)
Write-Host $ctx