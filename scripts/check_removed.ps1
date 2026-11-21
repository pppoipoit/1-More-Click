$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"
$count = 0
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '_arrowRestartPrompted') {
        Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
        $count++
    }
}
Write-Host "Total occurrences: " + $count

# Also check for _applyMessages field
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '_applyMessages') {
        Write-Host ('FIELD: ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
    }
}
