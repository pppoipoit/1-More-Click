# B1c - actctr_off: move the Toggle onto the proven HideSCAHealth key.
# BackgroundCfgTab.xaml.cs is UTF-16 BE + BOM (FE FF) and MUST stay that way.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'

$lines = New-Object System.Collections.Generic.List[string]
foreach ($l in [System.IO.File]::ReadAllLines($src)) { $lines.Add($l) }
Write-Output ("loaded lines = " + $lines.Count)

function CountOf([string]$pat) {
    $c = 0
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i].Contains($pat)) { $c++ } }
    return $c
}
function FindUnique([string]$pat) {
    $c = CountOf $pat
    if ($c -ne 1) { throw ("anchor not unique (count=" + $c + "): " + $pat) }
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i].Contains($pat)) { return $i } }
    return -1
}
function FindMethodEnd([int]$startIdx) {
    for ($i = $startIdx + 1; $i -lt $lines.Count; $i++) { if ($lines[$i] -eq '        }') { return $i } }
    throw ("method end not found after line " + ($startIdx + 1))
}
function Block([string]$hereDoc) {
    $arr = @($hereDoc -split "\r?\n")
    if ($arr.Count -gt 0 -and $arr[0] -eq '') { $arr = @($arr[1..($arr.Count - 1)]) }
    while ($arr.Count -gt 1 -and $arr[$arr.Count - 1] -eq '') { $arr = @($arr[0..($arr.Count - 2)]) }
    return $arr
}
function ReplaceRange([int]$a, [int]$b, [string]$hereDoc) {
    $nl = Block $hereDoc
    $lines.RemoveRange($a, ($b - $a + 1))
    for ($j = $nl.Count - 1; $j -ge 0; $j--) { $lines.Insert($a, $nl[$j]) }
}
function InsertAfter([int]$idx, [string]$hereDoc) {
    $nl = Block $hereDoc
    for ($j = $nl.Count - 1; $j -ge 0; $j--) { $lines.Insert($idx + 1, $nl[$j]) }
}

# ============ PATCH 1: constants next to the existing UAC/SecMaint keys ============
$kIdx = FindUnique 'private const string SecurityMaintenanceChecksBase'
$block1 = @'

        // B1c (PM-verified): HideSCAHealth is the proven switch for the Security &
        // Maintenance (Action Center) notification. HKCU => a plain write is enough,
        // no take-ownership/ACL bypass needed (unlike the HKLM service keys).
        private const string ActctrPolicyKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        private const string ActctrValueName = "HideSCAHealth";
'@
InsertAfter $kIdx $block1
Write-Output "PATCH 1 done (ActctrPolicyKey / ActctrValueName)"

# ============ PATCH 2: ComputeActctrIsOn -> read HideSCAHealth ============
$s2 = FindUnique '        private bool ComputeActctrIsOn()'
$e2 = FindMethodEnd $s2
Write-Output ("PATCH 2 range = lines " + ($s2 + 1) + ".." + ($e2 + 1))
$block2 = @'
        private bool ComputeActctrIsOn()
        {
            try
            {
                // B1c: HideSCAHealth is the proven switch (see ActctrPolicyKey).
                //   1 = notifications disabled (OFF), 0 = enabled (ON).
                //   Missing value = Windows factory state = notifications enabled = ON.
                var raw = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
                bool isOn = !ValueEquals(raw, 1);
                Log($"[LOAD] actctr_off: {ActctrValueName}={raw ?? "null"} -> IsOn={isOn}");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($"[LOAD] actctr_off: ERROR reading registry: {ex.Message}");
                return true;
            }
        }
'@
ReplaceRange $s2 $e2 $block2
Write-Output "PATCH 2 done (ComputeActctrIsOn)"

# ============ PATCH 3: ApplyActctrToggle -> write HideSCAHealth, verified ============
$s3 = FindUnique '        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)'
$e3 = FindMethodEnd $s3
Write-Output ("PATCH 3 range = lines " + ($s3 + 1) + ".." + ($e3 + 1))
$block3 = @'
        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            try
            {
                DebugActctrLog("--- ApplyActctrToggle START ---");
                DebugActctrLog($"Requested state: {(turnOn ? "ON/enabled" : "OFF/disabled")}");

                // B1c (PM-verified key): HideSCAHealth - 1 = disable the Security &
                // Maintenance notification, 0 = enable it. HKCU => plain WriteValue.
                int desired = turnOn ? 0 : 1;
                var (ok, msg) = RegistryHelper.WriteValue(
                    "HKCU", ActctrPolicyKey, ActctrValueName, desired, "DWORD", broadcast: false);

                // H2 hardening: never trust the writer - read the value back and compare.
                var verify = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
                bool verified = ok && ValueEquals(verify, desired);

                if (verified)
                {
                    item.IsOn = turnOn;
                    Log($">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desired} (registry verified).");
                    DebugActctrLog($"Wrote + verified {ActctrValueName}={desired}");
                    if (!turnOn)
                        Log(">> Note: the Security & Maintenance notification change takes effect after a sign-out or an explorer restart.");
                }
                else
                {
                    item.IsOn = !turnOn;
                    var reason = ok
                        ? $"registry still shows '{verify ?? "null"}' instead of '{desired}'"
                        : msg;
                    Log($"BLOCKED: {item.Label}: {ClassifyWriteFailure(item, reason)}");
                    DebugActctrLog($"FAILED: ok={ok}, verify={verify ?? "null"}, msg={msg}");
                }

                DebugActctrLog("--- ApplyActctrToggle END ---");
            }
            catch (Exception ex)
            {
                Log($"[APPLY] actctr_off: EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"StackTrace: {ex.StackTrace}");
                item.IsOn = !turnOn;
            }
        }
'@
ReplaceRange $s3 $e3 $block3
Write-Output "PATCH 3 done (ApplyActctrToggle)"

# ============ write back as UTF-16 BE + BOM (identical to the existing file) ============
$enc = New-Object System.Text.UnicodeEncoding($true, $true)
[System.IO.File]::WriteAllLines($src, $lines.ToArray(), $enc)
Write-Output ("WROTE total lines = " + $lines.Count)

$b = [System.IO.File]::ReadAllBytes($src)
Write-Output ("FirstBytes: " + (($b[0..5] | ForEach-Object { $_.ToString('X2') }) -join ' '))
Write-Output ("Size: " + $b.Length)