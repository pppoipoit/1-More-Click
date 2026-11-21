$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Remove line 664 (index 663) which is the duplicate catch
if ($lines.Count -ge 664) {
    Write-Host ("Line 664: " + $lines[663])
    $lines = $lines.Where({ $_ -ne $lines[663] }).ToArray()
    $content = $lines -join "`n"
    [System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
    Write-Host "Removed line 664 (duplicate catch)"
} else {
    Write-Host "File too short"
}
