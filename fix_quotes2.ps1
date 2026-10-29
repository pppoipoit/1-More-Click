$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
# Fix \"null\" -> "null" (in interpolated strings)
$content = $content -replace '\\\\\"null\\\\\"', '"null"'
# Fix \"ON/enabled\" -> "ON/enabled"
$content = $content -replace '\\\\\"ON/enabled\\\\\"', '"ON/enabled"'
# Fix \"OFF/disabled\" -> "OFF/disabled"
$content = $content -replace '\\\\\"OFF/disabled\\\\\"', '"OFF/disabled"'
# Fix \"CHECKED\" -> "CHECKED"
$content = $content -replace '\\\\\"CHECKED\\\\\"', '"CHECKED"'
# Fix \"UNCHECKED\" -> "UNCHECKED"
$content = $content -replace '\\\\\"UNCHECKED\\\\\"', '"UNCHECKED"'
# Fix \"ON\" -> "ON" (when standalone in ternary)
$content = $content -replace '\\\\\"ON\\\\\"', '"ON"'
# Fix \"OFF\" -> "OFF" (when standalone in ternary)
$content = $content -replace '\\\\\"OFF\\\\\"', '"OFF"'
# Fix \"; \" -> "; "
$content = $content -replace '\\\\\"; \\\\\"', '"; "'
Set-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Value $content
Write-Host "Fixed all double-escaped quotes"