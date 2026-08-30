# B35 patch part C: UI-SYNC helper + OriDef refresh loop + BCDEDIT crash-correlation logs
$ErrorActionPreference = 'Stop'
$file = "src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
$stamp = Get-Date -Format "yyyyMMdd_HHmm"
Copy-Item $file "backups\BackgroundCfgTab_xaml_cs_p2_$stamp.bak" -Force

$text = [System.IO.File]::ReadAllText($file)
function Normalize-CRLF([string]$s) { return $s.Replace("`r`n", "`n").Replace("`n", "`r`n") }
function Replace-Count([string]$hay, [string]$old, [string]$new, [int]$expected, [string]$tag) {
    $count = 0; $idx = 0
    while (($idx = $hay.IndexOf($old, $idx)) -ge 0) { $count++; $idx += $old.Length }
    if ($count -ne $expected) { throw "$tag : expected $expected occurrence(s), found $count - ABORT" }
    return $hay.Replace($old, $new)
}

# R4: UpdateToggleUI helper after SetItemOnOff
$old = @'
        private void SetItemOnOff(string id, bool isOn)
        {
            var item = _allItems.FirstOrDefault(i => i.Id == id);
            if (item != null) item.IsOn = isOn;
        }
'@
$new = @'
        private void SetItemOnOff(string id, bool isOn)
        {
            var item = _allItems.FirstOrDefault(i => i.Id == id);
            if (item != null) item.IsOn = isOn;
        }

        /// <summary>
        /// B35 UI-SYNC: refreshes a toggle's UI after a live re-query (OriDef post-batch).
        /// Forces the IsOn PropertyChanged notification even when the value did not change
        /// (a plain same-value assignment raises no PropertyChanged, so WPF would not
        /// repaint), clears the PENDING chip, and re-syncs the merged-row child mapping
        /// so the next RenderList shows truthful toggles.
        /// </summary>
        private void UpdateToggleUI(string id, bool isOn)
        {
            var item = _allItems.FirstOrDefault(i => i.Id == id);
            if (item == null) return;

            item.IsPending = false;
            if (item.IsOn != isOn)
            {
                item.IsOn = isOn; // raises PropertyChanged normally
            }
            else
            {
                item.IsOn = !isOn; // two-step write FORCES PropertyChanged either way
                item.IsOn = isOn;
            }
            if (IsChildOfMergedRow(id))
                item.ParentMergedRowId = GetParentMergedRowId(id);
            Log($"[UI-SYNC] {id} refreshed to IsOn={isOn}");
        }
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 1 "R4 UpdateToggleUI"

# R5: OriDef refresh loop -> route through UpdateToggleUI
$old = @'
                bool oriLiveIsOn = ComputeLiveIsOnForExport(oriCmdItem, out _);
                oriCmdItem.IsOn = oriLiveIsOn;
                oriCmdItem.IsPending = false;
                Log($"[ORIDEF-REFRESH] {oriCmdId}: IsOn={oriLiveIsOn}");
'@
$new = @'
                bool oriLiveIsOn = ComputeLiveIsOnForExport(oriCmdItem, out _);
                // B35 UI-SYNC: route through UpdateToggleUI - forces the IsOn PropertyChanged
                // notification (even when unchanged) so the toggle UI really refreshes.
                UpdateToggleUI(oriCmdId, oriLiveIsOn);
                Log($"[ORIDEF-REFRESH] {oriCmdId}: IsOn={oriLiveIsOn}");
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 1 "R5 OriDef refresh loop"

# R6: [BCDEDIT] log before every bcdedit /timeout write (2 sites: ApplySystemStartupDelay + SysDef)
$old = @'
            var (ok, msg) = ProcessHelper.RunCommand($"bcdedit /timeout {timeout}");
'@
$new = @'
            Log($"[BCDEDIT] Executing bcdedit /timeout {timeout}");
            var (ok, msg) = ProcessHelper.RunCommand($"bcdedit /timeout {timeout}");
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 2 "R6 BCDEDIT log x2"

# R7: OriDef bcdedit site
$old = @'
                    var (ok, msg) = ProcessHelper.RunCommand("bcdedit /timeout 30");
'@
$new = @'
                    Log("[BCDEDIT] Executing bcdedit /timeout 30");
                    var (ok, msg) = ProcessHelper.RunCommand("bcdedit /timeout 30");
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 1 "R7 OriDef BCDEDIT log"

# Write back, preserving UTF-16 LE BOM
[System.IO.File]::WriteAllText($file, $text, [System.Text.Encoding]::Unicode)

# Verify markers present after round-trip
$check = [System.IO.File]::ReadAllText($file)
$markers = @(
    'private void UpdateToggleUI(string id, bool isOn)',
    'UpdateToggleUI(oriCmdId, oriLiveIsOn)',
    '[UI-SYNC] {id} refreshed to IsOn=',
    '[BCDEDIT] Executing bcdedit /timeout 30',
    '[BCDEDIT] Executing bcdedit /timeout {timeout}'
)
foreach ($m in $markers) {
    if (-not $check.Contains($m)) { throw "VERIFY FAILED: marker missing -> $m" }
}
Write-Output "PATCH C OK: all markers verified"

# R3b: refresh the stale summary doc line (contains an em-dash -> line-based patch)
$lines = [System.IO.File]::ReadAllLines($file)
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i].Contains("Win32_ShadowStorage check with DisableSR fallback")) {
        $lines[$i] = "        /// <summary>Reads System Protection ON/OFF for the system drive (C:) - DisableSR registry value FIRST (B35: the app writes DisableSR directly, so it is authoritative), Win32_ShadowStorage check as fallback.</summary>"
        Write-Output "R3b: summary doc line updated"
        break
    }
}
[System.IO.File]::WriteAllLines($file, $lines, [System.Text.Encoding]::Unicode)

# Verify markers present after round-trip
$check = [System.IO.File]::ReadAllText($file)
$markers = @(
    '[SYSPROTECT] Executing direct registry write',
    'B35 OriDef factory correction (PM-verified): C: = ON (factory)',
    'B35 primary: DisableSR == 0',
    'DisableSR registry value FIRST'
)
foreach ($m in $markers) {
    if (-not $check.Contains($m)) { throw "VERIFY FAILED: marker missing -> $m" }
}
Write-Output "PATCH A OK: all markers verified"
