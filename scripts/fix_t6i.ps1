$content = Get-Content 'e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\StartupTab.xaml' -Raw
$content = $content -replace '                 </StackPanel>\r?\n\s*\r?\n\s*<!-- T6d', '            <!-- T6d'
$content = $content -replace 'HorizontalAlignment=\"Left\">\s*\r?\n\s*<!-- Z0', 'HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Margin=\"0,480,0,0\">\r\n\r\n                <!-- Z0'
Set-Content 'e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\StartupTab.xaml' $content