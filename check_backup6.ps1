Expand-Archive -Path 'backups\v20261018_2043\src_snapshot.zip' -DestinationPath 'temp_restore8' -Force
$lines = Get-Content 'temp_restore8\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for($i=60;$i -le 110;$i++) {
    Write-Host ("{0}: {1}" -f ($i+1), $lines[$i])
}