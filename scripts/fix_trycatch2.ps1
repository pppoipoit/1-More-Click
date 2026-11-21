$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Fix first broken try-catch (around line 504-507)
# Line 504: var arrowMsg = ApplySystemAction(s.Action, s.State);
# Line 505: if (!string.IsNullOrEmpty(arrowMsg)) _applyMessages.Add(arrowMsg);
# Line 506: okList.Add(s.Action);
# Line 507: catch (Exception ex) { blockedList.Add($"{s.Action}: {ex.Message}"); }

# Insert "try {" before line 504 (index 503)
$lines[503] = '                    try {' + [Environment]::NewLine + $lines[503]
# Change line 507 (index 506) from "                    catch..." to "                    } catch..."
$lines[506] = '                    } catch (Exception ex) { blockedList.Add($"{s.Action}: {ex.Message}"); }'

# Fix second broken try-catch (around line 660-661)
# Line 660: var arrowMsg2 = ApplySystemAction(action, true);
# Line 661: if (!string.IsNullOrEmpty(arrowMsg2)) _applyMessages.Add(arrowMsg2);
# Line 662: reOkList.Add(action);
# Line 663: }

# Find the exact lines - they shifted due to first fix
# Let's search for them
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'var arrowMsg2 = ApplySystemAction\(action, true\);') {
        # Insert "try {" before this line
        $lines[$i] = '                        try {' + [Environment]::NewLine + $lines[$i]
        # Find the next line with "reOkList.Add(action);" and add "}" catch after it
        for ($j = $i + 1; $j -lt [Math]::Min($i + 5, $lines.Count); $j++) {
            if ($lines[$j] -match 'reOkList\.Add\(action\);') {
                $lines[$j] = '                            reOkList.Add(action);' + [Environment]::NewLine +
                             '                        } catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }'
                break
            }
        }
        break
    }
}

$content = $lines -join "`n"
[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing try-catch blocks"
