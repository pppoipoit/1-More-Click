$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Remove duplicate catch clause
$old = '                        } catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }' + [Environment]::NewLine +
                   '                        catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }'

$new = '                        } catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }'

if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    Write-Host "Removed duplicate catch clause"
} else {
    Write-Host "WARNING: duplicate catch not found exactly"
    # Try to find the lines
    $lines = $content -split "`n"
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'catch \(Exception ex\) \{ reBlockedList.Add\(\$"{action}: \{ex\.Message\}';\)) {
            Write-Host ("Line " + ($i+1) + ": " + $lines[$i].Trim())
        }
    }
}

# Fix indentation of lines 660-662 (arrowMsg2 lines)
$lines = $content -split "`n"
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'var arrowMsg2 = ApplySystemAction\(action, true\);') {
        $lines[$i] = '                            var arrowMsg2 = ApplySystemAction(action, true);'
    }
    if ($lines[$i] -match 'if \(!string\.IsNullOrEmpty\(arrowMsg2\)\) _applyMessages\.Add\(arrowMsg2\);') {
        $lines[$i] = '                            if (!string.IsNullOrEmpty(arrowMsg2)) _applyMessages.Add(arrowMsg2);'
    }
}

$content = $lines -join "`n"
[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing duplicate catch and indentation"
