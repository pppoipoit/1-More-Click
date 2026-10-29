$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Show context around first occurrence (index 5462)
$ctx1 = $content.Substring(5400, 200)
Write-Host "=== FIRST OCCURRENCE (index 5462) ==="
Write-Host $ctx1
Write-Host ""
# Show context around second occurrence (index 115982)
$ctx2 = $content.Substring(115900, 200)
Write-Host "=== SECOND OCCURRENCE (index 115982) ==="
Write-Host $ctx2