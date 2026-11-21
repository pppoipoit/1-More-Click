$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find a good anchor - any "private" field declaration
$lines = $content -split "`n"
$anchorIdx = -1
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'private\s+(bool|string|int|List|Dictionary)\s+\w+\s*=') {
        $anchorIdx = $i
        break
    }
}

if ($anchorIdx -lt 0) { Write-Host "WARNING: No field anchor found"; exit 1 }

Write-Host ("Found anchor at line " + ($anchorIdx+1) + ": " + $lines[$anchorIdx].Trim())

$lineContent = $lines[$anchorIdx]
$lineEndInContent = $content.IndexOf($lineContent)
if ($lineEndInContent -lt 0) { Write-Host "WARNING: Could not find line in content"; exit 1 }
$lineEnd = $lineEndInContent + $lineContent.Length

$newField = [Environment]::NewLine +
    "        // P4: aggregated post-apply messages from changed toggles" + [Environment]::NewLine +
    "        private readonly List<string> _applyMessages = new();"

$content = $content.Substring(0, $lineEnd) + $newField + $content.Substring($lineEnd)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Added _applyMessages field"
