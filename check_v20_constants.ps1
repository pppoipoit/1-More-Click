Expand-Archive -Path 'backups\v20261020_0148\src_snapshot.zip' -DestinationPath 'temp_restore16' -Force
$lines = Get-Content 'temp_restore16\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
# Search for 2-key constants
for($i=0;$i -lt $lines.Count;$i++) {
    if ($lines[$i] -match 'ActctrNotifBaseKey|ActctrNotifValueName|ActctrGrayedIds') {
        Write-Host ("{0}: {1}" -f ($i+1), $lines[$i].Trim())
    }
}