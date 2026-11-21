$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Change ApplySystemAction to return string? (post-apply message from ApplyShortcutArrow)
$startIdx = $content.IndexOf('private void ApplySystemAction(string action, bool isOn)')
if ($startIdx -lt 0) { Write-Host "ERROR: ApplySystemAction not found"; exit 1 }

# Find end of method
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
if ($methodEnd -lt 0) { Write-Host "ERROR: Could not find end of ApplySystemAction"; exit 1 }

$newMethod = @'
// Returns post-apply message for aggregated notice, or null if none.
        private string? ApplySystemAction(string action, bool isOn)
        {
            switch (action)
            {
                case "sys_protect":   ApplySystemRestore(isOn);     break;
                case "no_remote":     ApplyNoRemote(isOn);          break;
                case "best_appear":   ApplyBestAppearance(isOn);    break;
                case "no_autoreboot": ApplyNoAutoReboot(isOn);      break;
                case "startup_delay": ApplySystemStartupDelay(isOn); break;
                case "sleep_mode":    ApplySleepMode(isOn);         break;
                case "autoplay_off":  ApplyAutoPlay(isOn);          break;
                // ── B-5: Explorer additions ─────────────────────────────────────────
                case "shortcut_arrow":  return ApplyShortcutArrow(isOn);
                case "classic_context": ApplyClassicContextMenu(isOn); break;
            }
            return null;
        }

'@

$content = $content.Substring(0, $startIdx) + $newMethod + $content.Substring($methodEnd)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done changing ApplySystemAction to return string?"
