# Rule 03/05 helper - smoke test the deployed Portable exe: alive? title? crash events?
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'Portable\1MoreClick.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw ("MISSING: " + $exe) }

$before = @{}
try { Get-WinEvent -FilterHashtable @{ LogName='Application'; ProviderName='.NET Runtime' } -MaxEvents 30 -ErrorAction SilentlyContinue |
      ForEach-Object { $before[$_.RecordId] = $true } } catch { }

$p = Start-Process -FilePath $exe -PassThru
Start-Sleep -Seconds 6
$alive = -not $p.HasExited
$title = ''
try { $fresh = Get-Process -Id $p.Id -ErrorAction Stop; $title = $fresh.MainWindowTitle } catch { }
Write-Output ("PID      : " + $p.Id)
Write-Output ("ALIVE    : " + $alive)
Write-Output ("TITLE    : " + $title)
Write-Output ("VERSION  : " + (Get-Content -LiteralPath (Join-Path $root 'Portable\version.json') -Raw))

$crash = 0
try {
    $ev = Get-WinEvent -FilterHashtable @{ LogName='Application'; ProviderName='.NET Runtime' } -MaxEvents 30 -ErrorAction SilentlyContinue
    foreach ($e in $ev) { if (-not $before.ContainsKey($e.RecordId)) { $crash++ } }
} catch { }
Write-Output ("CRASH_EVENTS = " + $crash)

if ($alive) { Stop-Process -Id $p.Id -Force }
Write-Output ("KILLED   : " + $alive)
if ((-not $alive) -or $crash -gt 0) { exit 1 } else { exit 0 }