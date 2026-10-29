Expand-Archive -Path 'backups\v20261019_1455\src_snapshot.zip' -DestinationPath 'temp_restore7' -Force
$lines = Get-Content 'temp_restore7\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for($i=60;$i -le 110;$i++) {
    Write-Host ("{0}: {1}" -f ($i+1), $lines[$i])
}