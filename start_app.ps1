Write-Host "=== Starting 1MoreClick ==="
Start-Process "E:\Project\1 More Click\1 More Click v0.5\Portable\1MoreClick.exe" -WindowStyle Normal
Write-Host "StartProcess called"

# Wait for the app to initialize
Start-Sleep -Seconds 5

# Check if the process is running
$procs = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if ($procs) {
    Write-Host "App IS running!"
    foreach ($p in $procs) {
        Write-Host "  PID: $($p.Id), Started: $($p.StartTime)"
    }
} else {
    Write-Host "App NOT found - may have crashed"
    
    # Check for crash log
    $crashLog = "E:\Project\1 More Click\1 More Click v0.5\Portable\crash.log"
    if (Test-Path $crashLog) {
        Write-Host "Crash log found:"
        Get-Content $crashLog
    } else {
        Write-Host "No crash log"
    }
    
    # Check startup log
    $startupLog = "E:\Project\1 More Click\1 More Click v0.5\Portable\startup_os.log"
    if (Test-Path $startupLog) {
        Write-Host "Startup log last 10 lines:"
        Get-Content $startupLog -Tail 10
    }
}

Write-Host "=== Done ==="