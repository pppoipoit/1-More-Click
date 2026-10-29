Expand-Archive -Path 'backups\v20261020_0148\src_snapshot.zip' -DestinationPath 'temp_restore4' -Force
$lines = Get-Content 'temp_restore4\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for($i=2330;$i -le 2370;$i++) {
    Write-Host ("{0}: {1}" -f ($i+1), $lines[$i])
}