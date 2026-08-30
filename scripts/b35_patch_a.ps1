# B35 patch part 1: System Restore direct registry write (R1-R3)
# Target: src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs (UTF-16 LE BOM preserved)
$ErrorActionPreference = 'Stop'
$file = "src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"

$stamp = Get-Date -Format "yyyyMMdd_HHmm"
$backupFile = "backups\BackgroundCfgTab_xaml_cs_$stamp.bak"
Copy-Item $file $backupFile -Force
Write-Output "backup: $backupFile"

$text = [System.IO.File]::ReadAllText($file)
function Normalize-CRLF([string]$s) { return $s.Replace("`r`n", "`n").Replace("`n", "`r`n") }
function Replace-Count([string]$hay, [string]$old, [string]$new, [int]$expected, [string]$tag) {
    $count = 0; $idx = 0
    while (($idx = $hay.IndexOf($old, $idx)) -ge 0) { $count++; $idx += $old.Length }
    if ($count -ne $expected) { throw "$tag : expected $expected occurrence(s), found $count - ABORT" }
    return $hay.Replace($old, $new)
}

# R1: ApplySystemRestore -> direct DisableSR registry write
$old = @'
            // H1 hardening: enable/disable PER DRIVE with an individual try/catch each.
            // A single failed drive (e.g. shadow-storage provider error) never aborts the
            // remaining drives. Failed drives are reported in the summary and reflected
            // in the sys_protect chip (BLOCKED) via _sysRestoreFailedDrives.
            int okDrives = 0;
            var failedDrives = new List<string>();
            foreach (var drive in fixedDrives)
            {
                try
                {
                    var cmdlet = isOn ? "Enable-ComputerRestore" : "Disable-ComputerRestore";
                    var script = $"{cmdlet} -Drive '{drive}';";
                    Log($"[APPLY] SystemRestore: {(isOn ? "Enable" : "Disable")} protection on '{drive}'");
                    var (ok, msg) = ProcessHelper.RunPowerShell(script);
                    Log((ok ? ">> OK: " : ">> FAILED: ") + msg);
                    if (ok) okDrives++;
                    else failedDrives.Add($"{drive}: {msg}");
                }
                catch (Exception ex)
                {
                    failedDrives.Add($"{drive}: {ex.Message}");
                }
            }

            if (failedDrives.Count == 0)
            {
                _sysRestoreFailedDrives.Clear();
                SetItemOnOff("sys_protect", isOn);
            }
            else
            {
                // Partial success still counts as blocked for the chip - truthful reporting.
                _sysRestoreFailedDrives.Clear();
                _sysRestoreFailedDrives.AddRange(failedDrives);
                var item = _allItems.FirstOrDefault(i => i.Id == "sys_protect");
                if (item != null) item.IsBlocked = true;
                Log($">> SystemRestore BLOCKED ({failedDrives.Count} drive(s)): {string.Join(" | ", failedDrives)}");
            }
        }
'@
# The source file uses a real em dash (U+2014) in that comment line; this script is
# saved without a BOM so PS 5.1 would misparse a literal em dash - build it safely:
$old = $old.Replace("chip - truthful", "chip " + [char]0x2014 + " truthful")
$new = @'
            // B35 fix (PM-verified Win11 bug): the Enable/Disable-ComputerRestore cmdlet
            // runs without error but the registry never changes. Replaced with a DIRECT
            // registry write of DisableSR (HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\
            // SystemRestore), system drive C: only:
            //   ON  = DisableSR 0 (factory, C: protected)
            //   OFF = DisableSR 1 (all drives stay disabled)
            int targetVal = isOn ? 0 : 1;
            Log("[SYSPROTECT] Executing direct registry write: HKLM\\" + SystemRestoreKey + "\\DisableSR = " + targetVal);

            var (ok, msg) = RegistryHelper.WriteValue("HKLM", SystemRestoreKey, "DisableSR", targetVal, "DWORD", broadcast: false);
            Log("[SYSPROTECT] C: DisableSR=" + targetVal + (isOn ? " (factory)" : "") + (ok ? "" : " -> WRITE FAILED: " + msg));

            // PM-required proof: verify with Get-ItemProperty after the write.
            bool verified = false;
            if (ok)
            {
                try
                {
                    var (vOk, vMsg) = ProcessHelper.RunPowerShell(
                        "$p = Get-ItemProperty 'HKLM:\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\SystemRestore' -Name DisableSR -ErrorAction SilentlyContinue; " +
                        "if ($p) { 'DisableSR=' + $p.DisableSR } else { 'DisableSR=MISSING' }");
                    var vText = (vMsg ?? "").Trim();
                    if (vOk && vText.Contains("DisableSR=" + targetVal))
                    {
                        verified = true;
                        Log(">> [SYSPROTECT] verified via Get-ItemProperty: " + vText);
                    }
                    else
                    {
                        Log(">> [SYSPROTECT] VERIFY MISMATCH (ok=" + vOk + "): " + (vText.Length == 0 ? "<no output>" : vText));
                    }
                }
                catch (Exception verifyEx)
                {
                    Log(">> [SYSPROTECT] verify exception: " + verifyEx.Message);
                }
            }

            if (ok && verified)
            {
                _sysRestoreFailedDrives.Clear();
                SetItemOnOff("sys_protect", isOn);
            }
            else
            {
                // Truthful reporting: write/verify failure -> chip BLOCKED.
                _sysRestoreFailedDrives.Clear();
                _sysRestoreFailedDrives.Add("C: DisableSR write/verify failed (target=" + targetVal + ")");
                var item = _allItems.FirstOrDefault(i => i.Id == "sys_protect");
                if (item != null) item.IsBlocked = true;
                Log(">> SystemRestore BLOCKED: DisableSR did not verify (target=" + targetVal + ")");
            }
        }
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 1 "R1 ApplySystemRestore"

# R2: OriDef sys_protect -> route through ApplySystemRestore(true)
$old = @'
                if (item.Id == "sys_protect")
                {
                    // B33 OriDef factory correction (PM-verified): Enable-ComputerRestore on
                    // the system drive (C:) ONLY; Disable-ComputerRestore on all other fixed
                    // drives. Per-drive try/catch - one failed drive never aborts the rest.
                    Log("[ORIDEF] sys_protect: C:=ON (factory), others=OFF");
                    var oriSysRestoreFailed = new List<string>();
                    foreach (var drive in GetFixedDriveRoots())
                    {
                        bool enableDrive = drive.Equals(@"C:\", StringComparison.OrdinalIgnoreCase)
                            || drive.Equals("C:", StringComparison.OrdinalIgnoreCase);
                        try
                        {
                            var cmdlet = enableDrive ? "Enable-ComputerRestore" : "Disable-ComputerRestore";
                            Log($"[APPLY] SystemRestore (OriDef): {cmdlet} on '{drive}'");
                            var (driveOk, driveMsg) = ProcessHelper.RunPowerShell($"{cmdlet} -Drive '{drive}';");
                            Log((driveOk ? ">> OK: " : ">> FAILED: ") + driveMsg);
                            if (!driveOk) oriSysRestoreFailed.Add($"{drive}: {driveMsg}");
                        }
                        catch (Exception driveEx)
                        {
                            oriSysRestoreFailed.Add($"{drive}: {driveEx.Message}");
                        }
                    }
                    if (oriSysRestoreFailed.Count > 0)
                    {
                        // Truthful reporting: partial failure -> chip BLOCKED, same as ApplySystemRestore.
                        _sysRestoreFailedDrives.Clear();
                        _sysRestoreFailedDrives.AddRange(oriSysRestoreFailed);
                        item.IsBlocked = true;
                        Log($">> SystemRestore (OriDef) BLOCKED ({oriSysRestoreFailed.Count} drive(s)): {string.Join(" | ", oriSysRestoreFailed)}");
                    }
                    continue;
                }
'@
$new = @'
                if (item.Id == "sys_protect")
                {
                    // B35 OriDef factory correction (PM-verified): C: = ON (factory) via a
                    // DIRECT DisableSR registry write - the Win11 Enable-ComputerRestore
                    // cmdlet runs without error but never changes the registry. Other fixed
                    // drives stay disabled (DisableSR semantics).
                    Log("[ORIDEF] sys_protect: C:=ON (factory), others stay disabled");
                    ApplySystemRestore(true);
                    continue;
                }
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 1 "R2 OriDef sys_protect"

# R3: IsSystemDriveProtected -> DisableSR first, ShadowStorage fallback
$old = @'
            try
            {
                var (ok, msg) = ProcessHelper.RunPowerShell(
                    "$ss = Get-CimInstance Win32_ShadowStorage -ErrorAction SilentlyContinue | Where-Object { $_.Volume -like 'C:*' }; " +
                    "if ($ss) { 'PROTECTION_ON' } else { 'PROTECTION_OFF' }");
                if (ok)
                {
                    if (msg.Contains("PROTECTION_ON")) return true;
                    if (msg.Contains("PROTECTION_OFF")) return false;
                }
                // Fallback: DisableSR == 0 means System Protection is enabled.
                var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                return disableSR == null || Convert.ToInt32(disableSR) == 0;
            }
            catch { return false; }
'@
$new = @'
            try
            {
                // B35 primary: DisableSR == 0 means System Protection is enabled (factory).
                // The app now WRITES DisableSR directly, so the registry is authoritative.
                var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                if (disableSR != null) return Convert.ToInt32(disableSR) == 0;

                // Fallback (value absent): Win32_ShadowStorage check.
                var (ok, msg) = ProcessHelper.RunPowerShell(
                    "$ss = Get-CimInstance Win32_ShadowStorage -ErrorAction SilentlyContinue | Where-Object { $_.Volume -like 'C:*' }; " +
                    "if ($ss) { 'PROTECTION_ON' } else { 'PROTECTION_OFF' }");
                if (ok)
                {
                    if (msg.Contains("PROTECTION_ON")) return true;
                    if (msg.Contains("PROTECTION_OFF")) return false;
                }
                // Missing value + inconclusive query = factory assumption (ON).
                return true;
            }
            catch { return false; }
'@
$text = Replace-Count $text (Normalize-CRLF $old) (Normalize-CRLF $new) 1 "R3 IsSystemDriveProtected"

[System.IO.File]::WriteAllText($file, $text, [System.Text.Encoding]::Unicode)
Write-Output "part A: R1-R3 written (UTF-16 LE BOM preserved)"

