$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# 1. Replace ApplyShortcutArrow method - change return type to string?, remove consent call
$startIdx = $content.IndexOf('// EXECUTE (APPLY ALL only): ON = write Shell Icons')
if ($startIdx -lt 0) { Write-Host "ERROR: ApplyShortcutArrow start marker not found"; exit 1 }

# Find end of method (closing brace at same level)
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
if ($methodEnd -lt 0) { Write-Host "ERROR: Could not find end of ApplyShortcutArrow"; exit 1 }

# New ApplyShortcutArrow - returns string? for aggregated message
$newMethod = @'
// EXECUTE (APPLY ALL only): ON = write Shell Icons "29" = blank icon path (hide arrow);
// OFF = delete "29" value (restore arrow). HKLM hive, Registry64 view.
// Returns post-apply message for aggregated notice, or null if no message needed.
        private string? ApplyShortcutArrow(bool turnOn)
        {
            var item = _allItems.FirstOrDefault(i => IsShortcutArrowItem(i));
            try
            {
                Log("[EXPLORER] Shortcut arrow: " + (turnOn ? "ON" : "OFF"));

                // Primary write: HKLM Shell Icons "29" = blank path (ExpandString)
                var (ok, msg) = turnOn
                    ? RegistryHelper.WriteValue("HKLM", ShellIconsKey, ShellIconsValueName, BlankIcoRelative, "ExpandString", broadcast: false)
                    : RegistryHelper.DeleteValue("HKLM", ShellIconsKey, ShellIconsValueName);

                // Read-back verify (ExpandString env vars are expanded on read)
                var blankExpanded = Environment.ExpandEnvironmentVariables(BlankIcoRelative);
                var actual = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                bool verified = turnOn
                    ? actual != null && actual.ToString() == blankExpanded
                    : actual == null;
                Log("[VERIFY] lnk_arrow_off: desired=" + (turnOn ? "\"" + BlankIcoRelative + "\"" : "ABSENT") + ", actual=" + (actual != null ? "\"" + actual + "\"" : "ABSENT"));

                // Fallback: reg import if primary write/verify failed
                if (!ok || !verified)
                {
                    Log("[EXPLORER] Primary write failed (ok=" + ok + ", verified=" + verified + "); trying reg import fallback...");
                    var regFallbackOk = TryRegImportFallback(turnOn);
                    if (regFallbackOk)
                    {
                        actual = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                        verified = turnOn
                            ? actual != null && actual.ToString() == blankExpanded
                            : actual == null;
                        Log("[VERIFY] lnk_arrow_off (after reg import): desired=" + (turnOn ? "\"" + BlankIcoRelative + "\"" : "ABSENT") + ", actual=" + (actual != null ? "\"" + actual + "\"" : "ABSENT"));
                        ok = verified;
                        msg = verified ? "OK (reg import fallback)" : "verify failed after reg import";
                    }
                }

                if (ok && verified)
                {
                    if (item != null) { item.IsOn = turnOn; item.IsBlocked = false; }
                    MarkExplorerShellChanged();

                    // Refresh: SHChangeNotify + WM_SETTINGCHANGE broadcast + ie4uinit icon-cache layer
                    NotifyShellChange();
                    if (BroadcastSettingChange())
                    {
                        Log(">> Explorer refresh: WM_SETTINGCHANGE broadcast sent.");
                    }

                    // Return post-apply message for aggregated notice (P4)
                    return turnOn
                        ? "\u0E25\u0E39\u0E01\u0E23\u0E31\u0E1A shortcut \u0E17\u0E35\u0E48\u0E1E\u0E32\u0E2B\u0E19\u0E31\u0E07\u0E17\u0E35\u0E48\u0E42\u0E25\u0E22\u0E32\u0E23\u0E22\u0E4C\u0E23\u0E31\u0E1A\u0E17\u0E32\u0E07 logoff \u0E41\u0E25\u0E30 restart \u0E02\u0E32\u0E22\u0E07\u0E32\u0E19 (\u0E17\u0E35\u0E48\u0E01\u0E31\u0E19 Restart Explorer \u0E2A\u0E32\u0E02\u0E32\u0E27\u0E01\u0E35\u0E22)"
                        : "\u0E25\u0E39\u0E01\u0E23\u0E31\u0E1A shortcut \u0E01\u0E32\u0E23\u0E04\u0E32\u0E14\u0E17\u0E35\u0E48 logoff \u0E41\u0E25\u0E30 restart \u0E02\u0E32\u0E22\u0E07\u0E32\u0E19 (\u0E17\u0E35\u0E48\u0E01\u0E31\u0E19 Restart Explorer \u0E2A\u0E32\u0E02\u0E32\u0E27\u0E01\u0E35\u0E22)";
                }

                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log("BLOCKED: Shortcut Arrow Removal: " + msg);
                return null;
            }
            catch (Exception ex)
            {
                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log("BLOCKED: Shortcut Arrow Removal: " + ex.Message);
                return null;
            }
        }

'@

$content = $content.Substring(0, $startIdx) + $newMethod + $content.Substring($methodEnd)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done replacing ApplyShortcutArrow"
