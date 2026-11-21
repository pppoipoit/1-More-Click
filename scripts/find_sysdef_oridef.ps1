$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -like '*private void SysDef_Click*') {
        Write-Host ("=== SysDef_Click at line " + ($i+1) + " ===")
        for ($j = $i; $j -lt [Math]::Min($i+25, $lines.Count); $j++) {
            Write-Host (($j+1).ToString().PadLeft(4) + ': ' + $lines[$j])
        }
        Write-Host ""
    }
    if ($lines[$i] -like '*private void OriDef_Click*') {
        Write-Host ("=== OriDef_Click at line " + ($i+1) + " ===")
        for ($j = $i; $j -lt [Math]::Min($i+25, $lines.Count); $j++) {
            Write-Host (($j+1).ToString().PadLeft(4) + ': ' + $lines[$j])
        }
        Write-Host ""
    }
}
