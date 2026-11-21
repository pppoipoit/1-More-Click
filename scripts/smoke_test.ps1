$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
Write-Host "Launching: $exe"
$proc = Start-Process -FilePath $exe -WindowStyle Hidden -PassThru
Write-Host ("Process started, PID: " + $proc.Id)
Start-Sleep -Seconds 5
if ($proc.HasExited) {
    Write-Host ("Process exited with code: " + $proc.ExitCode)
} else {
    Write-Host "Process still running"
}

if (Test-Path 'e:/Project/1 More Click/1 More Click v0.5/Portable/crash.log') {
    Write-Host "CRASH LOG DETECTED!"
    Get-Content 'e:/Project/1 More Click/1 More Click v0.5/Portable/crash.log' -Head 20
} else {
    Write-Host "No crash.log - good"
}

# Check for startup_os.log
if (Test-Path 'e:/Project/1 More Click/1 More Click v0.5/Portable/startup_os.log') {
    Write-Host "--- startup_os.log ---"
    Get-Content 'e:/Project/1 More Click/1 More Click v0.5/Portable/startup_os.log'
}

Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
Write-Host "Smoke test done"
