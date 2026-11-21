$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Remove line 664 (index 663) - the duplicate catch clause
if ($lines.Count -ge 664) {
    Write-Host ("Line 664: " + $lines[663])
    
    # Rebuild array skipping index 663
    $newLines = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($i -ne 663) {
            $newLines.Add($lines[$i])
        }
    }
    
    $content = $newLines -join "`n"
    [System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
    Write-Host "Removed line 664 (duplicate catch)"
} else {
    Write-Host "File too short, count=" + $lines.Count
}
