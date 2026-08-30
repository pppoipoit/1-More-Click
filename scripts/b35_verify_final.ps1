# B35 final verification of all changes in BackgroundCfgTab.xaml.cs
$file = "src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
$text = [System.IO.File]::ReadAllText($file)

$mustHave = @(
    'private void ApplySystemRestore(bool isOn)',
    '[SYSPROTECT] Executing direct registry write',
    'B35 fix (PM-verified Win11 bug)',
    'B35 OriDef factory correction (PM-verified): C: = ON (factory)',
    'ApplySystemRestore(true);',
    'B35 primary: DisableSR == 0',
    'private void UpdateToggleUI(string id, bool isOn)',
    'UpdateToggleUI(oriCmdId, oriLiveIsOn)',
    '[UI-SYNC] {id} refreshed to IsOn=',
    '[BCDEDIT] Executing bcdedit /timeout {timeout}',
    '[BCDEDIT] Executing bcdedit /timeout 30',
    'DisableSR registry value FIRST'
)
$mustNotHave = @(
    'Enable-ComputerRestore',
    'Disable-ComputerRestore',
    'oriSysRestoreFailed'
)
$fail = $false
foreach ($m in $mustHave) {
    $n = ([regex]::Matches($text, [regex]::Escape($m))).Count
    Write-Output ("HAVE  x{0}  {1}" -f $n, $m)
    if ($n -eq 0) { $fail = $true }
}
foreach ($m in $mustNotHave) {
    $n = ([regex]::Matches($text, [regex]::Escape($m))).Count
    # Note: cmdlet names may legitimately appear inside B35 comments (explanatory);
    # only flag real code usage (quoted in PowerShell script strings).
    $codeUsage = ([regex]::Matches($text, '(?m)^[^/\r\n]*"' + $m)).Count
    Write-Output ("ABSent x{0} (code) x{1} (any)  {2}" -f $codeUsage, $n, $m)
    if ($codeUsage -gt 0) { $fail = $true }
}

# UpdateToggleUI must exist exactly once (duplicate check)
$n = ([regex]::Matches($text, [regex]::Escape('private void UpdateToggleUI'))).Count
if ($n -ne 1) { Write-Output "ERROR: UpdateToggleUI declared $n times"; $fail = $true }
$bytes = [System.IO.File]::ReadAllBytes($file)
if ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) { Write-Output "BOM: UTF-16 LE OK" } else { Write-Output "ERROR: BOM lost"; $fail = $true }
if ($fail) { throw "VERIFICATION FAILED" }
Write-Output "ALL B35 CHANGES VERIFIED IN BackgroundCfgTab.xaml.cs"
