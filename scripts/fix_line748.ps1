$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Fix comment line with ⇒ character
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -like '*snapshot records ABSENT*') {
        Write-Host ("Found comment line " + ($i+1) + ": " + $lines[$i])
        $lines[$i] = '            snapshotSeed[item.Id] = current; // null => snapshot records ABSENT (SysDef deletes)'
        Write-Host ("Replaced comment line " + ($i+1))
        break
    }
}

$content = $lines -join "`n"
[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing line 748"
