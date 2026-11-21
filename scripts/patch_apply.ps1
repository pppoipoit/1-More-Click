$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find ApplyShortcutArrow method
$startIdx = $content.IndexOf('private void ApplyShortcutArrow')
if ($startIdx -lt 0) { Write-Host "ApplyShortcutArrow not found at all"; exit 1 }

# Go back to the comment line before the method
$commentIdx = $content.LastIndexOf('// EXECUTE', $startIdx)
if ($commentIdx -ge 0) { $startIdx = $commentIdx }

# Find the end of the method - look for the next method after ApplyShortcutArrow
$afterStart = $content.Substring($startIdx)
$braceCount = 0
$methodEnd = -1
for ($i = 0; $i -lt $afterStart.Length; $i++) {
    if ($afterStart[$i] -eq '{') { $braceCount++ }
    elseif ($afterStart[$i] -eq '}') {
        $braceCount--
        if ($braceCount -eq 0) {
            $methodEnd = $startIdx + $i + 1
            break
        }
    }
}

if ($methodEnd -lt 0) {
    Write-Host "ERROR: Could not find end of ApplyShortcutArrow method"
    exit 1
}

Write-Host ("ApplyShortcutArrow method spans from index " + $startIdx + " to " + $methodEnd)
Write-Host ("Current method length: " + ($methodEnd - $startIdx) + " chars")

# New method implementation
$newMethod = @'
// EXECUTE (APPLY ALL only): ON = write Shell Icons "29" = blank icon path (hide arrow);
// OFF = delete "29" value (restore arrow). HKLM hive, Registry64 view (no WOW6432 redirect).
        private void ApplyShortcutArrow(bool turnOn)
        {
            var item = _allItems.FirstOrDefault(i => IsShortcutArrowItem(i));
            try
            {
                Log("[EXPLORER] Shortcut arrow: " + (turnOn ? "ON" : "OFF"));

                // Primary write: HKLM Shell Icons "29" = blank path (ExpandString)
                var (ok, msg) = turnOn
                    ? RegistryHelper.WriteValue("HKLM", ShellIconsKey, ShellIconsValueName, BlankIcoRelative, "ExpandString", broadcast: false)
                    : RegistryHelper.DeleteValue("HKLM", ShellIconsKey, ShellIconsValueName);

                // Read-back verify
                var actual = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                bool verified = turnOn
                    ? actual != null && actual.ToString() == BlankIcoRelative
                    : actual == null;
                Log("[VERIFY] lnk_arrow_off: desired=" + (turnOn ? "\"" + BlankIcoRelative + "\"" : "ABSENT") + ", actual=" + (actual != null ? "\"" + actual + "\"" : "ABSENT"));

                // Fallback: reg import if primary write/verify failed
                if (!ok || !verified)
                {
                    Log("[EXPLORER] Primary write failed (ok=" + ok + ", verified=" + verified + "); trying reg import fallback...");
                    var regFallbackOk = TryRegImportFallback(turnOn);
                    if (regFallbackOk)
                    {
                        // Re-verify after fallback
                        actual = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                        verified = turnOn
                            ? actual != null && actual.ToString() == BlankIcoRelative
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

                    // Refresh: SHChangeNotify + WM_SETTINGCHANGE broadcast
                    NotifyShellChange();
                    if (BroadcastSettingChange())
                    {
                        Log(">> Explorer refresh: WM_SETTINGCHANGE broadcast sent.");
                    }

                    // Consent-gated Explorer restart (one dialog per apply batch)
                    AskExplorerRestartConsent();
                    return;
                }

                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log("BLOCKED: Shortcut Arrow Removal: " + msg);
            }
            catch (Exception ex)
            {
                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log("BLOCKED: Shortcut Arrow Removal: " + ex.Message);
            }
        }

'@

$content = $content.Substring(0, $startIdx) + $newMethod + $content.Substring($methodEnd)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done replacing ApplyShortcutArrow"
