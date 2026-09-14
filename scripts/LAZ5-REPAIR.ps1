#Requires -RunAsAdministrator
# LAZ5-REPAIR: aggressive Windows Update component repair.
# Elevated only. May take 10-20 minutes. Do NOT interrupt.
$ErrorActionPreference = 'Continue'
$TimeStamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$LogFile = Join-Path $PSScriptRoot "LAZ5-REPAIR_$TimeStamp.log"
if ([string]::IsNullOrWhiteSpace($PSScriptRoot)) { $LogFile = Join-Path $env:TEMP "LAZ5-REPAIR_$TimeStamp.log" }
$global:Laz5Results = @()
function Write-Laz5 { param([string]$Message)
  $line = "[LAZ5] $Message"; Write-Output $line
  try { Add-Content -Path $LogFile -Value ("{0} {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $line) -Encoding UTF8 } catch {} }
function Add-Laz5Result { param([string]$Step,[string]$Status,[string]$Detail)
  $global:Laz5Results += [pscustomobject]@{ Step=$Step; Status=$Status; Detail=$Detail }
  Write-Laz5 ("{0}: {1} - {2}" -f $Step,$Status,$Detail) }
Write-Laz5 "=== LAZ5-REPAIR START $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') ==="
Write-Laz5 "Log file: $LogFile"
Write-Warning "This may take 10-20 minutes. Do NOT interrupt."
Write-Laz5 "WARN owner: This may take 10-20 minutes. Do NOT interrupt."
# --- 1. DISM (timeout 600s) ---
try {
  Write-Laz5 "Step 1/7: DISM /Online /Cleanup-Image /RestoreHealth (timeout 600s)..."
  $psi = New-Object System.Diagnostics.ProcessStartInfo
  $psi.FileName = "$env:SystemRoot\System32\DISM.exe"
  $psi.Arguments = "/Online /Cleanup-Image /RestoreHealth"
  $psi.UseShellExecute = $false; $psi.RedirectStandardOutput = $true
  $psi.RedirectStandardError = $true; $psi.CreateNoWindow = $true
  $p = [System.Diagnostics.Process]::Start($psi)
  $exited = $p.WaitForExit(600000)
  if (-not $exited) { try { $p.Kill() } catch {}
    Add-Laz5Result -Step 'DISM RestoreHealth' -Status 'TIMEOUT' -Detail 'exceeded 600s, killed' }
  else { $out = ($p.StandardOutput.ReadToEnd() + $p.StandardError.ReadToEnd()).Trim()
    $tail = if ($out.Length -gt 500) { $out.Substring($out.Length-500) } else { $out }
    if ($p.ExitCode -eq 0) { Add-Laz5Result -Step 'DISM RestoreHealth' -Status 'PASS' -Detail ("exit=0 "+$tail) }
    else { Add-Laz5Result -Step 'DISM RestoreHealth' -Status 'FAIL' -Detail ("exit="+$p.ExitCode+" "+$tail) } }
} catch { Add-Laz5Result -Step 'DISM RestoreHealth' -Status 'FAIL' -Detail ("exception: "+$_.Exception.Message) }
# --- 2. SFC ---
try {
  Write-Laz5 "Step 2/7: sfc /scannow ..."
  $psi2 = New-Object System.Diagnostics.ProcessStartInfo
  $psi2.FileName = "$env:SystemRoot\System32\sfc.exe"; $psi2.Arguments = "/scannow"
  $psi2.UseShellExecute = $false; $psi2.RedirectStandardOutput = $true
  $psi2.RedirectStandardError = $true; $psi2.CreateNoWindow = $true
  $p2 = [System.Diagnostics.Process]::Start($psi2); $p2.WaitForExit()
  $out2 = ($p2.StandardOutput.ReadToEnd() + $p2.StandardError.ReadToEnd()).Trim()
  $tail2 = if ($out2.Length -gt 500) { $out2.Substring($out2.Length-500) } else { $out2 }
  if ($p2.ExitCode -eq 0) { Add-Laz5Result -Step 'SFC scannow' -Status 'PASS' -Detail ("exit=0 "+$tail2) }
  else { Add-Laz5Result -Step 'SFC scannow' -Status 'FAIL' -Detail ("exit="+$p2.ExitCode+" "+$tail2) }
} catch { Add-Laz5Result -Step 'SFC scannow' -Status 'FAIL' -Detail ("exception: "+$_.Exception.Message) }
# --- 3. Stop all WU services ---
$WuServices = @('wuauserv','cryptsvc','UsoSvc','WaaSMedicSvc')
foreach ($svc in $WuServices) {
  try { $s = Get-Service -Name $svc -ErrorAction Stop
    if ($s.Status -eq 'Stopped') { Add-Laz5Result -Step ("Stop "+$svc) -Status 'OK-SKIP' -Detail 'already stopped' }
    else { Stop-Service -Name $svc -Force -ErrorAction Stop; Start-Sleep -Seconds 2
      $after = (Get-Service -Name $svc).Status
      if ($after -eq 'Stopped') { Add-Laz5Result -Step ("Stop "+$svc) -Status 'PASS' -Detail 'stopped' }
      else { Add-Laz5Result -Step ("Stop "+$svc) -Status 'FAIL' -Detail ("still "+$after) } }
  } catch { Add-Laz5Result -Step ("Stop "+$svc) -Status 'FAIL' -Detail $_.Exception.Message } }
# --- 4. Delete SoftwareDistribution + catroot2 (force, no backup) ---
$Targets = @((Join-Path $env:SystemRoot 'SoftwareDistribution'),(Join-Path $env:SystemRoot 'System32\catroot2'))
foreach ($t in $Targets) { $leaf = Split-Path $t -Leaf
  try { if (-not (Test-Path $t)) { Add-Laz5Result -Step ("Delete "+$leaf) -Status 'OK-SKIP' -Detail ("not found: "+$t) }
    else { Remove-Item -Path (Join-Path $t '*') -Recurse -Force -ErrorAction Stop
      $left = @(Get-ChildItem -Path $t -Force -ErrorAction SilentlyContinue).Count
      if ($left -eq 0) { Add-Laz5Result -Step ("Delete "+$leaf) -Status 'PASS' -Detail ("emptied force no-backup: "+$t) }
      else { Add-Laz5Result -Step ("Delete "+$leaf) -Status 'FAIL' -Detail ($left.ToString()+" items remain: "+$t) } }
  } catch { Add-Laz5Result -Step ("Delete "+$leaf) -Status 'FAIL' -Detail ("exception: "+$_.Exception.Message) } }
# --- 5. Re-register wuauserv DLLs ---
$Dlls = @('wuapi.dll','wuaueng.dll','wuaueng1.dll','wucltui.dll','wups.dll','wups2.dll','wuweb.dll')
foreach ($dll in $Dlls) {
  try { $pr = New-Object System.Diagnostics.ProcessStartInfo
    $pr.FileName = "$env:SystemRoot\System32\regsvr32.exe"; $pr.Arguments = "/s $dll"
    $pr.UseShellExecute = $false; $pr.RedirectStandardOutput = $true
    $pr.RedirectStandardError = $true; $pr.CreateNoWindow = $true
    $q = [System.Diagnostics.Process]::Start($pr); $q.WaitForExit(60000)
    if ($q.ExitCode -eq 0) { Add-Laz5Result -Step ("regsvr32 "+$dll) -Status 'PASS' -Detail 'exit=0' }
    else { Add-Laz5Result -Step ("regsvr32 "+$dll) -Status 'FAIL' -Detail ("exit="+$q.ExitCode) }
  } catch { Add-Laz5Result -Step ("regsvr32 "+$dll) -Status 'FAIL' -Detail ("exception: "+$_.Exception.Message) } }
# --- 6. Start services back ---
foreach ($svc in $WuServices) {
  try { $s2 = Get-Service -Name $svc -ErrorAction Stop
    if ($s2.Status -eq 'Running') { Add-Laz5Result -Step ("Start "+$svc) -Status 'OK-SKIP' -Detail 'already running' }
    else { Start-Service -Name $svc -ErrorAction Stop; Start-Sleep -Seconds 2
      $af2 = (Get-Service -Name $svc).Status
      if ($af2 -eq 'Running') { Add-Laz5Result -Step ("Start "+$svc) -Status 'PASS' -Detail 'running' }
      else { Add-Laz5Result -Step ("Start "+$svc) -Status 'FAIL' -Detail ("still "+$af2) } }
  } catch { Add-Laz5Result -Step ("Start "+$svc) -Status 'FAIL' -Detail $_.Exception.Message } }
# --- 7. Summary to pipeline log ---
$pass = @($global:Laz5Results | Where-Object { $_.Status -eq 'PASS' -or $_.Status -eq 'OK-SKIP' }).Count
$fail = @($global:Laz5Results | Where-Object { $_.Status -eq 'FAIL' -or $_.Status -eq 'TIMEOUT' }).Count
Write-Laz5 "=== LAZ5-REPAIR SUMMARY: $pass pass/skip, $fail fail ==="
foreach ($r in $global:Laz5Results) { Write-Laz5 (" - {0}: {1} ({2})" -f $r.Step,$r.Status,$r.Detail) }
Write-Laz5 "=== LAZ5-REPAIR END $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') ==="
Write-Laz5 "Log saved: $LogFile"
