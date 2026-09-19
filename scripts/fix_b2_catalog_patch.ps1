# B2 - RegistryCatalog.cs patches (Bug 2 Fix #1 + Fix #3 + Bug 1c catalog alignment).
# RegistryCatalog.cs is UTF-8 WITHOUT BOM - it must stay that way.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src\1MoreClick.App\Models\RegistryCatalog.cs'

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
function Block([string]$hereDoc) {
    $arr = @($hereDoc -split "\r?\n")
    if ($arr.Count -gt 0 -and $arr[0] -eq '') { $arr = @($arr[1..($arr.Count - 1)]) }
    while ($arr.Count -gt 1 -and $arr[$arr.Count - 1] -eq '') { $arr = @($arr[0..($arr.Count - 2)]) }
    return $arr
}
# Replaces $count lines starting at $idx with the here-doc block.
function ReplaceEntry([int]$idx, [int]$count, [string]$hereDoc) {
    $nl = Block $hereDoc
    $lines.RemoveRange($idx, $count)
    for ($j = $nl.Count - 1; $j -ge 0; $j--) { $lines.Insert($idx, $nl[$j]) }
}
# Guard: the entry we are about to replace must END with a SupportedOS= line.
function AssertEntryEnd([int]$idx, [int]$count) {
    $last = $lines[$idx + $count - 1]
    if (-not $last.Contains('SupportedOS=')) {
        throw ("entry-end guard failed at line " + ($idx + $count) + ": " + $last)
    }
}

# ============ PATCH A: actctr_off -> proven HideSCAHealth key (Bug 1c) ============
$aIdx = FindUnique '            new RegistryEntry { Id="actctr_off", Category="system",'
AssertEntryEnd $aIdx 5
$blockA = @'
            // B1c (PM-verified key): the proven switch for the Security & Maintenance
            // (Action Center) notification is HideSCAHealth (DWORD) under
            // HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer.
            //   1 = disable/hide the notification, 0 = enable it.
            //   Missing value = Windows factory state = notifications enabled => ON.
            // HKCU => plain write, no ACL bypass needed. Applied ONLY on APPLY ALL
            // via ApplyActctrToggle (DeferredQueue rule 07).
            new RegistryEntry { Id="actctr_off", Category="system",
                Label="Security & Maintenance Notification",
                Hive="HKCU", Key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer",
                ValueName="HideSCAHealth", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
'@
ReplaceEntry $aIdx 5 $blockA
Write-Output "PATCH A done (actctr_off -> HideSCAHealth)"

# ============ PATCH B: wu_os -> add win11 (Bug 2 Fix #1) ============
$bIdx = FindUnique '            new RegistryEntry { Id="wu_os", Category="wu",'
AssertEntryEnd $bIdx 5
$blockB = @'
            // B2-Fix1 (PM decision): NoAutoUpdate under ...\WindowsUpdate\AU is a valid
            // Windows 11 policy - the row must NOT be grayed/disabled on Win11.
            // SupportedOS was wrongly missing "win11" (every other WU row has it).
            new RegistryEntry { Id="wu_os", Category="wu",
                Label="Windows \"OS Update\" (NoAutoUpdate)",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU",
                ValueName="NoAutoUpdate", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true, MicrosoftDefault=0,
                SupportedOS=new[]{"win7","win10","win11"} },
'@
ReplaceEntry $bIdx 5 $blockB
Write-Output "PATCH B done (wu_os + win11)"

# ============ PATCH C: wu_latest -> MicrosoftDefault=null (Bug 2 Fix #3) ============
$cIdx = FindUnique '            new RegistryEntry { Id="wu_latest", Category="wu",'
AssertEntryEnd $cIdx 5
$blockC = @'
            // B2-Fix3 (PM decision, Windows Update Category List.md): the factory state of
            // IsContinuousInnovationOptedIn is ABSENT -> MicrosoftDefault = null so OriDef
            // DELETEs the value instead of writing the number 0.
            new RegistryEntry { Id="wu_latest", Category="wu",
                Label="\"Get the Latest\" Updates (IsContinuousInnovationOptedIn)",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",
                ValueName="IsContinuousInnovationOptedIn", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=null,
                SupportedOS=new[]{"win10","win11"} },
'@
ReplaceEntry $cIdx 5 $blockC
Write-Output "PATCH C done (wu_latest MicrosoftDefault=null)"

# ============ PATCH D: wu_msprod -> MicrosoftDefault=null (Bug 2 Fix #3) ============
$dIdx = FindUnique '            new RegistryEntry { Id="wu_msprod", Category="wu",'
AssertEntryEnd $dIdx 5
$blockD = @'
            // B2-Fix3 (PM decision, Windows Update Category List.md): the factory state of
            // AllowMUUpdateService is ABSENT -> MicrosoftDefault = null so OriDef DELETEs
            // the value instead of writing the number 0.
            new RegistryEntry { Id="wu_msprod", Category="wu",
                Label="\"Microsoft Products\" Updates (AllowMUUpdateService)",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",
                ValueName="AllowMUUpdateService", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=null,
                SupportedOS=new[]{"win7","win10","win11"} },
'@
ReplaceEntry $dIdx 5 $blockD
Write-Output "PATCH D done (wu_msprod MicrosoftDefault=null)"

# ============ write back as UTF-8 WITHOUT BOM (identical to the existing file) ============
$enc = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllLines($src, $lines.ToArray(), $enc)
Write-Output ("WROTE total lines = " + $lines.Count)

$b = [System.IO.File]::ReadAllBytes($src)
Write-Output ("FirstBytes: " + (($b[0..5] | ForEach-Object { $_.ToString('X2') }) -join ' '))
Write-Output ("Size: " + $b.Length)