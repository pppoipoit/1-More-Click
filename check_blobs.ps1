$content = Get-Content 'e:\Project\1MOREC~1\1MOREC~1.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for ($i = 0; $i -lt $content.Count; $i++) {
    if ($content[$i] -match 'CheckSetting|CheckedBlob|UncheckedBlob|SecurityMaintenance') {
        Write-Host "Line $($i+1): $($content[$i].Trim())"
    }
}