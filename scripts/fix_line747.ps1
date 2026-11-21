$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Find line 747 (index 746) - the Log line with IsShortcut
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -like '*IsShortcut={(current != null*') {
        Write-Host ("Found line " + ($i+1) + ": " + $lines[$i])
        # Replace the whole line
        $lines[$i] = '            Log("[LOAD] explorer " + item.Id + ": Shell Icons 29=" + (current != null ? "\"" + current + "\"" : "ABSENT") + " -> IsOn=" + item.IsOn);'
        Write-Host ("Replaced with: " + $lines[$i])
        break
    }
}

$content = $lines -join "`n"
[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing line 747"
