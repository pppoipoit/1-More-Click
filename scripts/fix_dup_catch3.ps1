$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find and remove duplicate catch clause
$catchText = '                        } catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }'

# Count occurrences
$count = 0
$pos = 0
while (($pos = $content.IndexOf($catchText, $pos)) -ge 0) {
    $count++
    $pos++
}
Write-Host ("Found " + $count + " occurrences of catch clause")

if ($count -eq 2) {
    # Remove one occurrence (keep the first, remove the second)
    $firstPos = $content.IndexOf($catchText)
    $secondPos = $content.IndexOf($catchText, $firstPos + $catchText.Length)
    
    # Remove the second occurrence including the newline after it
    $removeStart = $secondPos
    $removeEnd = $secondPos + $catchText.Length
    # Check if there's a newline after
    if ($removeEnd -lt $content.Length -and $content[$removeEnd] -eq [char]10) {
        $removeEnd++
    }
    if ($removeEnd -lt $content.Length -and $content[$removeEnd] -eq [char]13) {
        $removeEnd++
    }
    
    $content = $content.Substring(0, $removeStart) + $content.Substring($removeEnd)
    Write-Host "Removed duplicate catch clause"
} else {
    Write-Host "Expected 2 occurrences, found " + $count
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done"
