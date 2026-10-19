# Check for debug_actctr.log and startup_os.log
Write-Host "=== Checking for debug_actctr.log ==="
$logPath = "Portable\debug_actctr.log"
if (Test-Path $logPath) {
    Write-Host "debug_actctr.log EXISTS:"
    Get-Content $logPath
} else {
    Write-Host "debug_actctr.log does NOT exist"
}

Write-Host ""
Write-Host "=== Checking startup_os.log for actctr entries ==="
$osLog = "Portable\startup_os.log"
if (Test-Path $osLog) {
    $content = Get-Content $osLog
    foreach ($line in $content) {
        if ($line -match "actctr|HideSCA|Security.Man") {
            Write-Host $line
        }
    }
} else {
    Write-Host "startup_os.log does NOT exist"
}

Write-Host ""
Write-Host "=== Log files in Portable/ ==="
$logs = Get-ChildItem "Portable\*.log" -ErrorAction SilentlyContinue
foreach ($log in $logs) {
    Write-Host "  $($log.Name) ($($log.Length) bytes, Modified: $($log.LastWriteTime))"
}
if ($logs.Count -eq 0) {
    Write-Host "  No .log files found"
}

Write-Host ""
Write-Host "=== Checking snapshot.json for actctr_off ==="
$snapPath = "Portable\snapshot.json"
if (Test-Path $snapPath) {
    $snap = Get-Content $snapPath -Raw | ConvertFrom-Json
    if ($snap.actctr_off -ne $null) {
        Write-Host "actctr_off in snapshot.json: $($snap.actctr_off)"
    } else {
        Write-Host "actctr_off not found in snapshot.json"
        Write-Host "Keys: $($snap.PSObject.Properties.Name -join ', ')"
    }
}
