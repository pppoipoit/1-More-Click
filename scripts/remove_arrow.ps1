$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Remove _arrowRestartPrompted = false; lines (handle any line ending)
$content = $content.Replace("_arrowRestartPrompted = false;`r`n", "")
$content = $content.Replace("_arrowRestartPrompted = false;`n", "")

# Clean up double blank lines that might result
$content = $content.Replace("`r`n`r`n`r`n", "`r`n`r`n")
$content = $content.Replace("`n`n`n", "`n`n")

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Removed _arrowRestartPrompted lines"

# Verify
$lines = $content -split "`n"
$count = 0
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '_arrowRestartPrompted') {
        Write-Host ("STILL EXISTS line " + ($i+1) + ": " + $lines[$i].Trim())
        $count++
    }
}
Write-Host "Remaining _arrowRestartPrompted: " + $count
