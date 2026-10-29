$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find class definition
$pattern = 'public partial class BackgroundCfgTab'
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, $pattern)
Write-Host "Class found $($matches.Count) times"
foreach ($m in $matches) {
    Write-Host "  At index $($m.Index)"
}