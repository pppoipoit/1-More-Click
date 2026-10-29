$f = Get-Item 'temp_restore14\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
Write-Host "Size: $($f.Length)"
$lines = Get-Content $f.FullName
Write-Host "Lines: $($lines.Count)"