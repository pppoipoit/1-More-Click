$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Show lines 846-850 with byte info
for ($i = 845; $i -le 849 && $i -lt $lines.Count; $i++) {
    $line = $lines[$i]
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($line)
    Write-Host ("LINE " + ($i+1) + " (" + $bytes.Length + " bytes):")
    Write-Host ("  " + $line)
    # Check if \u is literal backslash-u or actual Unicode
    if ($line -match '\\u[0-9A-Fa-f]{4}') {
        Write-Host "  -> Contains literal \\uXXXX escape sequences")
    }
}
