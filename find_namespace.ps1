$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find where the first copy of the class ends
# Look for the end of the first BackgroundCfgTab class
$pattern = 'namespace OneMoreClick.Views'
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, $pattern)
Write-Host "Namespace found $($matches.Count) times"
foreach ($m in $matches) {
    Write-Host "  At index $($m.Index)"
}