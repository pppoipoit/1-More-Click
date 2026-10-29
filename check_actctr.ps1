$content = Get-Content 'e:\Project\1MOREC~1\1MOREC~1.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
$inActctr = $false
for ($i = 0; $i -lt $content.Count; $i++) {
    if ($content[$i] -match 'private void ApplyActctrToggle') {
        $inActctr = $true
    }
    if ($inActctr) {
        if ($content[$i] -match 'CheckSetting|CheckedBlob|UncheckedBlob|SecurityMaintenance') {
            Write-Host "Line $($i+1): $($content[$i].Trim())"
        }
    }
    if ($inActctr -and $content[$i].Trim() -eq '}' -and $i > 2850) {
        # Check if this is the end of ApplyActctrToggle
        Write-Host "--- End of ApplyActctrToggle at line $($i+1) ---"
        break
    }
}