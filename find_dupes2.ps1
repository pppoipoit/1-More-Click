$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find all occurrences of LoadActctrState
$pattern = 'private void LoadActctrState'
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, $pattern)
Write-Host "LoadActctrState found $($matches.Count) times"
foreach ($m in $matches) {
    Write-Host "  At index $($m.Index)"
}