$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Show what's after the second CaptureReviveSpecs (index 222550)
$ctx = $content.Substring(222550, 5000)
Write-Host $ctx