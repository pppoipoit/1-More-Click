Write-Host "=== STEP 1: Kill leftover smoke process ==="
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
if ($procs) {
    $procs | Format-Table Id, ProcessName, StartTime -AutoSize | Out-String | Write-Host
    foreach ($p in $procs) {
        try {
            Stop-Process -Id $p.Id -Force -ErrorAction Stop
            Write-Host ("Killed PID " + $p.Id)
        } catch {
            Write-Host ("FAILED to kill PID " + $p.Id + ": " + $_.Exception.Message)
        }
    }
} else {
    Write-Host "No 1MoreClick process found"
}

Start-Sleep -Seconds 2

$remaining = Get-Process 1MoreClick -ErrorAction SilentlyContinue
if ($remaining) {
    Write-Host "STILL RUNNING:"
    $remaining | Format-Table Id, ProcessName -AutoSize | Out-String | Write-Host
} else {
    Write-Host "CONFIRMED: No 1MoreClick process holds the exe"
}

Write-Host ""
Write-Host "=== File lock check ==="
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
Write-Host "Portable exe exists: $(Test-Path 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe')"
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/1MoreClick.exe'
Write-Host "OUTPUT_READY exe exists: $(Test-Path 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/1MoreClick.exe')"
