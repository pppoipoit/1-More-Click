Expand-Archive -Path 'backups\v20261017_1908\src_snapshot.zip' -DestinationPath 'temp_restore11' -Force
$lines = Get-Content 'temp_restore11\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
Write-Host "Total lines: $($lines.Count)"
$size = (Get-Item 'temp_restore11\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs').Length
Write-Host "File size: $size bytes"
# Check for duplicates
$seen = @{}
$dupes = 0
for($i=0;$i -lt $lines.Count;$i++) {
    $line = $lines[$i].Trim()
    if ($line.StartsWith("private ") -or $line.StartsWith("public ") -or $line.StartsWith("protected ")) {
        if ($seen.ContainsKey($line)) {
            Write-Host ("DUPLICATE at line {0}: {1}" -f ($i+1), $line)
            $dupes++
        } else {
            $seen[$line] = $i+1
        }
    }
}
Write-Host "Total duplicates: $dupes"