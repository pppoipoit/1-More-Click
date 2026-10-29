$content = Get-Content 'e:\Project\1MOREC~1\1MOREC~1.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw

# Simple approach: split by the GRP3 block start and end markers
$startMarker = '// ====== GRP3: 11 CheckSetting binary blobs (from RegistryCatalog.SecurityMaintenance) ======'
$endMarker = '// ====== GRP4: Legacy HideSCAHealth (backward compat) ======'

$startIdx = $content.IndexOf($startMarker)
if ($startIdx -ge 0) {
    $endIdx = $content.IndexOf($endMarker, $startIdx)
    if ($endIdx -ge 0) {
        # Remove from startMarker to just before endMarker
        $before = $content.Substring(0, $startIdx)
        $after = $content.Substring($endIdx)
        $content = $before + $after
    }
}

# Update success log message
$content = $content -replace '>> OK: actctr_off ALL 4 groups verified', '>> OK: actctr_off 3 groups verified (NO BLOBS)'

Set-Content 'e:\Project\1MOREC~1\1MOREC~1.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Value $content -Encoding UTF8
Write-Host "Done!"