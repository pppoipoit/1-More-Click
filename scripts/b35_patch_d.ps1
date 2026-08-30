# B35 patch D: ApplySystemRestore uses WriteValueWithAclBypass (plain write first,
# SeTakeOwnershipPrivilege retry as fallback - rule 06 fallback strategy).
$ErrorActionPreference = 'Stop'
$file = "src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
$stamp = Get-Date -Format "yyyyMMdd_HHmm"
Copy-Item $file "backups\BackgroundCfgTab_xaml_cs_p3_$stamp.bak" -Force

$text = [System.IO.File]::ReadAllText($file)
function Normalize-CRLF([string]$s) { return $s.Replace("`r`n", "`n").Replace("`n", "`r`n") }

$old = @'
            var (ok, msg) = RegistryHelper.WriteValue("HKLM", SystemRestoreKey, "DisableSR", targetVal, "DWORD", broadcast: false);
'@
$new = @'
            // WriteValueWithAclBypass: plain write first; if the key denies access it
            // enables SeTakeOwnershipPrivilege, takes ownership, grants Admins
            // FullControl and retries (fallback strategy - rule 06).
            var (ok, msg) = RegistryHelper.WriteValueWithAclBypass("HKLM", SystemRestoreKey, "DisableSR", targetVal, "DWORD", broadcast: false);
'@
$count = ([regex]::Matches($text, [regex]::Escape((Normalize-CRLF $old)))).Count
if ($count -ne 1) { throw "patch D: expected 1 occurrence, found $count - ABORT" }
$text = $text.Replace((Normalize-CRLF $old), (Normalize-CRLF $new))
[System.IO.File]::WriteAllText($file, $text, [System.Text.Encoding]::Unicode)

$check = [System.IO.File]::ReadAllText($file)
if (-not $check.Contains('WriteValueWithAclBypass("HKLM", SystemRestoreKey, "DisableSR"')) { throw "patch D verify failed" }
Write-Output "PATCH D OK: DisableSR write now uses WriteValueWithAclBypass"
