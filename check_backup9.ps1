Expand-Archive -Path 'backups\v20261021_1320\src_snapshot.zip' -DestinationPath 'temp_restore14' -Force
$lines = Get-Content 'temp_restore14\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
# Check around CaptureReviveSpecs
for($i=2330;$i -le 2370;$i++) {
    Write-Host ("{0}: {1}" -f ($i+1), $lines[$i])
}