Write-Host "=== 1MoreClick Process Investigation ==="
$procs = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue

if ($procs -eq $null) {
    Write-Host "No 1MoreClick processes found"
    exit 0
}

Write-Host "Total processes: $($procs.Count)"
foreach ($p in $procs) {
    Write-Host ""
    Write-Host "PID: $($p.Id)"
    Write-Host "StartTime: $($p.StartTime)"
    Write-Host "WorkingSet: $([math]::Round($p.WorkingSet64/1MB, 1)) MB"
    
    try {
        $proc = Get-WmiObject -Class Win32_Process -Filter "ProcessId=$($p.Id)"
        if ($proc) {
            Write-Host "CommandLine: $($proc.CommandLine)"
        }
    } catch {
        Write-Host "CommandLine: (unable to get)"
    }
}
Write-Host ""
Write-Host "=== Checking debug_actctr.log in Portable ==="
$logPath = "E:\Project\1 More Click\1 More Click v0.5\Portable\debug_actctr.log"
if (Test-Path $logPath) {
    Write-Host "EXISTS:"
    Get-Content $logPath
} else {
    Write-Host "does NOT exist"
}

Write-Host ""
Write-Host "=== Built binary location ==="
$builtExe = "E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\bin\Debug\net48\net48\1MoreClick.exe"
Write-Host "Exists: $(Test-Path $builtExe)"
Write-Host "Length: $((Get-Item $builtExe).Length) bytes"