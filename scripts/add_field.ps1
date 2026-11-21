$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Add _applyMessages field - find a good anchor
# Look for _tpSelfDefenseBlocked field declaration
$anchor = 'private bool _tpSelfDefenseBlocked = false;'
$idx = $content.IndexOf($anchor)
if ($idx -lt 0) { Write-Host "WARNING: anchor not found"; exit 1 }

# Find end of that line
$lineEnd = $content.IndexOf([Environment]::NewLine, $idx)
if ($lineEnd -lt 0) { $lineEnd = $content.Length }

$newField = [Environment]::NewLine +
    "        // P4: aggregated post-apply messages from changed toggles" + [Environment]::NewLine +
    "        private readonly List<string> _applyMessages = new();"

$content = $content.Substring(0, $lineEnd) + $newField + $content.Substring($lineEnd)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Added _applyMessages field"
