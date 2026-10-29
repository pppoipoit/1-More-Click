Expand-Archive -Path 'backups\v20261020_0148\src_snapshot.zip' -DestinationPath 'temp_restore9' -Force
$lines = Get-Content 'temp_restore9\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
# Check for duplicates
$seen = @{}
for($i=0;$i -lt $lines.Count;$i++) {
    $line = $lines[$i].Trim()
    if ($line.StartsWith("private ") -or $line.StartsWith("public ") -or $line.StartsWith("protected ")) {
        if ($seen.ContainsKey($line)) {
            Write-Host ("DUPLICATE at line {0}: {1}" -f ($i+1), $line)
        } else {
            $seen[$line] = $i+1
        }
    }
}
Write-Host "Done checking duplicates"