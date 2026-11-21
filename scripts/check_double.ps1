$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"
for ($i = 846; $i -lt [Math]::Min(850, $lines.Count); $i++) {
    $line = $lines[$i]
    $hasDoubleBackslash = $line -match '\\\\u'
    $hasSingleBackslash = $line -match '\\u[0-9A-Fa-f]{4}' -and $line -notmatch '\\\\u'
    Write-Host ("LINE " + ($i+1) + ": double-backslash=\$hasDoubleBackslash, single-backslash=\$hasSingleBackslash")
    Write-Host ("  First 200 chars: " + $line.Substring(0, [Math]::Min(200, $line.Length)))
}
