$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Remove duplicate catch clause - find two consecutive catch blocks
$lines = $content -split "`n"
$newLines = New-Object System.Collections.Generic.List[string]
$skipNext = $false
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($skipNext) {
        $skipNext = $false
        # Check if this line is also a catch with same content
        if ($lines[$i] -match 'catch \(Exception ex\) \{ reBlockedList.Add\(\$"{action}: \{ex\.Message\}';\)) {
            Write-Host ("Removed duplicate catch at line " + ($i+1))
            continue # skip this line
        }
        $newLines.Add($lines[$i])
        continue
    }
    if ($lines[$i] -match 'catch \(Exception ex\) \{ reBlockedList.Add\(\$"{action}: \{ex\.Message\}';\)) {
        $newLines.Add($lines[$i])
        $skipNext = $true
        continue
    }
    $newLines.Add($lines[$i])
}

$content = $newLines -join "`n"
[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done removing duplicate catch"
