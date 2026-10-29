Expand-Archive -Path 'backups\v20261021_1320\src_snapshot.zip' -DestinationPath 'temp_restore2' -Force
$lines = Get-Content 'temp_restore2\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for($i=2350;$i -le 2400;$i++) {
    Write-Host ("{0}: {1}" -f ($i+1), $lines[$i])
}