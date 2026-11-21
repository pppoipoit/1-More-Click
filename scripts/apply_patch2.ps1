$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Replace the Log line in LoadShortcutArrowState
$oldLog = 'Log($"[LOAD] explorer {item.Id}: IsShortcut={(current != null ? "\"\"" : "ABSENT")} → IsOn={item.IsOn}");'
$newLog = 'Log("[LOAD] explorer " + item.Id + ": Shell Icons 29=" + (current != null ? "\"" + current + "\"" : "ABSENT") + " -> IsOn=" + item.IsOn);'

if ($content.Contains($oldLog)) {
    $content = $content.Replace($oldLog, $newLog)
    Write-Host "Replaced Log line in LoadShortcutArrowState"
} else {
    Write-Host "WARNING: Log line not found exactly"
    # Try finding just the IsShortcut part
    $idx = $content.IndexOf('IsShortcut={(current != null')
    if ($idx -ge 0) {
        Write-Host ("Found IsShortcut log at index " + $idx)
        Write-Host ($content.Substring($idx, 120))
    }
}

# Replace the comment with ⇒ character
$oldComment = 'snapshotSeed[item.Id] = current; // null ⇒ snapshot records ABSENT (SysDef deletes)'
$newComment = 'snapshotSeed[item.Id] = current; // null => snapshot records ABSENT (SysDef deletes)'

if ($content.Contains($oldComment)) {
    $content = $content.Replace($oldComment, $newComment)
    Write-Host "Replaced comment in LoadShortcutArrowState"
} else {
    Write-Host "WARNING: comment not found exactly"
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done part 2"
