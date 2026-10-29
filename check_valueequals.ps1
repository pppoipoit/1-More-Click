$content = [System.IO.File]::ReadAllText('e:\Project\1MOREC~1\1MOREC~1.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$count = ($content -split 'ValueEquals').Count
Write-Host "ValueEquals occurrences: $count"