# B33 patch: BackgroundCfgTab.xaml.cs (UTF-16 LE + BOM) - OriDef factory corrections + dialog button order
$ErrorActionPreference = 'Stop'
$path = 'e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
$content = [System.IO.File]::ReadAllText($path)   # auto-detects UTF-16 BOM
$t = $content.Replace("`r`n", "`n")

function Apply([string]$label, [string]$old, [string]$new, [ref]$text) {
    $old = $old.Replace("`r`n", "`n").TrimEnd("`n")
    $new = $new.Replace("`r`n", "`n").TrimEnd("`n")
    $count = ([regex]::Matches($text.Value, [regex]::Escape($old))).Count
    if ($count -ne 1) { throw "$label : expected 1 occurrence, found $count - ABORT" }
    $text.Value = $text.Value.Replace($old, $new)
    Write-Output "OK: $label"
}

# ---------- R1 (B2): sys_protect OriDef = C: ON only, other fixed drives OFF ----------
$old1 = @'
                if (item.Id == "sys_protect")
                {
                    Log(">> [ORIDEF] sys_protect: Enable Computer Restore on fixed drives (MS default = protected)");
                    ApplySystemRestore(true);
                    continue;
                }
'@
$new1 = @'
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
Write-Output 'R1 patterns loaded'

# ---------- R2 (B6): POST-ORIDEF LIVE RE-QUERY ----------
$old2 = @'
            }
            // v1.6.2 OriDef/DeadEnd conflict fix: factory restore invalidates any extreme
'@
$new2 = @'
            }

            // B33 POST-ORIDEF LIVE RE-QUERY: command-type items have no single registry
            // value the generic OriDef path can verify. Re-query live state and refresh
            // toggle IsOn truthfully (sec_devdrive / sec_exclusion have no safe query ->
            // last-applied state is reported as-is).
            foreach (var oriCmdId in new[] { "sys_protect", "bcd_timeout", "sec_devdrive", "sec_exclusion" })
            {
                var oriCmdItem = _allItems.FirstOrDefault(i => i.Id == oriCmdId);
                if (oriCmdItem == null) continue;
                bool oriLiveIsOn = ComputeLiveIsOnForExport(oriCmdItem, out _);
                oriCmdItem.IsOn = oriLiveIsOn;
                oriCmdItem.IsPending = false;
                Log($"[ORIDEF-REFRESH] {oriCmdId}: IsOn={oriLiveIsOn}");
            }

            // v1.6.2 OriDef/DeadEnd conflict fix: factory restore invalidates any extreme
'@

# ---------- R3 (C): ModernMessageDialog comment ----------
$old3 = @'
            // Primary action is buttonLabels[0]; it gets the accent background and
            // decides Confirmed=true. Visual order is right-to-left per convention.
'@
$new3 = @'
            // Primary action is buttonLabels[0]; it gets the accent background and
            // decides Confirmed=true. B33 button-order fix: primary = LEFT, secondary/cancel = RIGHT.
'@

# ---------- R4 (C): remove Array.Reverse -> primary renders LEFT ----------
$old4 = @'
                buttons[i] = b;
            }
            Array.Reverse(buttons);
            Body.Children.Add(MakeButtonRow(buttons));
'@
$new4 = @'
                buttons[i] = b;
            }
            // B33: Array.Reverse removed - primary (buttonLabels[0]) now renders LEFT.
            Body.Children.Add(MakeButtonRow(buttons));
'@

# ---------- R5 (C): MakeButtonRow margin normalize (position/margin only) ----------
$old5 = @'
            foreach (var b in buttons) row.Children.Add(b);
            return row;
'@
$new5 = @'
            // B33 button-order fix (position/margin only): gap BETWEEN buttons; the
            // first (primary) button sits flush - clear its leading 8px margin.
            for (int btnIdx = 0; btnIdx < buttons.Length; btnIdx++)
            {
                buttons[btnIdx].Margin = btnIdx == 0 ? new Thickness(0) : new Thickness(8, 0, 0, 0);
                row.Children.Add(buttons[btnIdx]);
            }
            return row;
'@

$tt = $t
Apply 'R1 (B2) sys_protect OriDef C:=ON others=OFF' $old1 $new1 ([ref]$tt)
Apply 'R2 (B6) POST-ORIDEF LIVE RE-QUERY' $old2 $new2 ([ref]$tt)
Apply 'R3 (C) ModernMessageDialog comment' $old3 $new3 ([ref]$tt)
Apply 'R4 (C) remove Array.Reverse' $old4 $new4 ([ref]$tt)
Apply 'R5 (C) MakeButtonRow margins' $old5 $new5 ([ref]$tt)

$out = $tt.Replace("`n", "`r`n")
[System.IO.File]::WriteAllText($path, $out, (New-Object System.Text.UnicodeEncoding($false, $true)))
Write-Output 'WROTE: UTF-16 LE + BOM preserved'
Write-Output ('Size: ' + (Get-Item -LiteralPath $path).Length)


