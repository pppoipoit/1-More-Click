$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# 3. Remove _arrowRestartPrompted field declaration
$fieldStart = $content.IndexOf('private bool _arrowRestartPrompted = false;')
if ($fieldStart -ge 0) {
    $fieldEnd = $content.IndexOf([Environment]::NewLine, $fieldStart)
    if ($fieldEnd -lt 0) { $fieldEnd = $content.Length }
    # Also remove the blank line after it if present
    $removeEnd = $fieldEnd
    if ($removeEnd -lt $content.Length -and $content[$removeEnd] -eq [char]10) { $removeEnd++ }
    $content = $content.Substring(0, $fieldStart) + $content.Substring($removeEnd)
    Write-Host "Removed _arrowRestartPrompted field"
} else {
    Write-Host "WARNING: _arrowRestartPrompted field not found"
}

# 4. Remove AskExplorerRestartConsent method
$startIdx = $content.IndexOf('// ── Shortcut arrow: consent-gated Explorer restart')
if ($startIdx -ge 0) {
    # Find end of AskExplorerRestartConsent method
    $afterStart = $content.Substring($startIdx)
    $braceCount = 0
    $inString = $false
    $escaped = $false
    $methodEnd = -1
    for ($i = 0; $i -lt $afterStart.Length; $i++) {
        $c = $afterStart[$i]
        if ($escaped) { $escaped = $false; continue }
        if ($c -eq '`') { $escaped = $true; continue }
        if ($c -eq '"' -and -not $escaped) { $inString = -not $inString; continue }
        if (-not $inString) {
            if ($c -eq '{') { $braceCount++ }
            elseif ($c -eq '}') {
                $braceCount--
                if ($braceCount -eq 0) {
                    $methodEnd = $startIdx + $i + 1
                    break
                }
            }
        }
    }
    if ($methodEnd -gt 0) {
        $content = $content.Substring(0, $startIdx) + $content.Substring($methodEnd)
        Write-Host "Removed AskExplorerRestartConsent method"
    } else {
        Write-Host "WARNING: Could not find end of AskExplorerRestartConsent"
    }
} else {
    Write-Host "WARNING: AskExplorerRestartConsent marker not found"
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done removing AskExplorerRestartConsent + _arrowRestartPrompted"
