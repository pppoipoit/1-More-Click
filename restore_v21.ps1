Copy-Item 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs.corrupted7' -Force
Copy-Item 'temp_restore14\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Force
$f = Get-Item 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
Write-Host "Restored size: $($f.Length)"