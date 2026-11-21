$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Fix first broken try-catch (around line 504-507)
$old1 = '                    var arrowMsg = ApplySystemAction(s.Action, s.State);' + [Environment]::NewLine +
                   '                    if (!string.IsNullOrEmpty(arrowMsg)) _applyMessages.Add(arrowMsg);' + [Environment]::NewLine +
                   '                    okList.Add(s.Action);' + [Environment]::NewLine +
                   '                    catch (Exception ex) { blockedList.Add($"{s.Action}: {ex.Message}"); }'

$new1 = '                    try {' + [Environment]::NewLine +
                   '                        var arrowMsg = ApplySystemAction(s.Action, s.State);' + [Environment]::NewLine +
                   '                        if (!string.IsNullOrEmpty(arrowMsg)) _applyMessages.Add(arrowMsg);' + [Environment]::NewLine +
                   '                        okList.Add(s.Action);' + [Environment]::NewLine +
                   '                    } catch (Exception ex) { blockedList.Add($"{s.Action}: {ex.Message}"); }'

if ($content.Contains($old1)) {
    $content = $content.Replace($old1, $new1)
    Write-Host "Fixed first try-catch"
} else {
    Write-Host "WARNING: old1 not found exactly"
    # Try alternative
    $alt1 = 'var arrowMsg = ApplySystemAction(s.Action, s.State);'
    $idx1 = $content.IndexOf($alt1)
    if ($idx1 -ge 0) {
        Write-Host ("Found arrowMsg at index " + $idx1)
        Write-Host ($content.Substring($idx1, 300))
    }
}

# Fix second broken try-catch (around line 660-661)
$old2 = '                        var arrowMsg2 = ApplySystemAction(action, true);' + [Environment]::NewLine +
                   '                        if (!string.IsNullOrEmpty(arrowMsg2)) _applyMessages.Add(arrowMsg2);' + [Environment]::NewLine +
                   '                        reOkList.Add(action);' + [Environment]::NewLine +
                   '                        }'

$new2 = '                        try {' + [Environment]::NewLine +
                   '                            var arrowMsg2 = ApplySystemAction(action, true);' + [Environment]::NewLine +
                   '                            if (!string.IsNullOrEmpty(arrowMsg2)) _applyMessages.Add(arrowMsg2);' + [Environment]::NewLine +
                   '                            reOkList.Add(action);' + [Environment]::NewLine +
                   '                        } catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }'

if ($content.Contains($old2)) {
    $content = $content.Replace($old2, $new2)
    Write-Host "Fixed second try-catch"
} else {
    Write-Host "WARNING: old2 not found exactly"
    $alt2 = 'var arrowMsg2 = ApplySystemAction(action, true);'
    $idx2 = $content.IndexOf($alt2)
    if ($idx2 -ge 0) {
        Write-Host ("Found arrowMsg2 at index " + $idx2)
        Write-Host ($content.Substring($idx2, 300))
    }
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing try-catch"
