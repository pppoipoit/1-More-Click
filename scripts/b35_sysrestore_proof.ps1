# B35 backend proof: direct DisableSR registry write + Get-ItemProperty verification
# This simulates exactly what ApplySystemRestore() now does (ON = DisableSR 0 = factory).
$ErrorActionPreference = 'Continue'
$key = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'

Write-Output "--- BEFORE ---"
$p = Get-ItemProperty $key -Name DisableSR -ErrorAction SilentlyContinue
if ($p) { Write-Output ("DisableSR = " + $p.DisableSR) } else { Write-Output "DisableSR = <absent>" }

Write-Output "--- WRITE DisableSR = 0 (ON / factory) ---"
New-ItemProperty -Path $key -Name DisableSR -Value 0 -PropertyType DWord -Force | Out-Null
Write-Output "write done (exit=$LASTEXITCODE)"

Write-Output "--- VERIFY (Get-ItemProperty) ---"
$v = Get-ItemProperty $key -Name DisableSR -ErrorAction SilentlyContinue
if ($v -and $v.DisableSR -eq 0) { Write-Output "VERIFIED: DisableSR=0" } else { Write-Output "VERIFY FAILED" }
