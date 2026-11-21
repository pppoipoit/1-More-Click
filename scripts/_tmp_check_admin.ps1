$id = [System.Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [System.Security.Principal.WindowsPrincipal]::new($id)
Write-Host "IsAdmin: $($principal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator))"
Write-Host "User: $($id.Name)"
$exe = 'd:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
Write-Host "Exe exists: $(Test-Path $exe)"
if (Test-Path $exe) { Write-Host "Exe size: $((Get-Item $exe).Length) bytes" }
# Check for any existing log files
$logFile = 'd:/Project/1 More Click/1 More Click v0.5/Portable/debug_actctr.log'
Write-Host "Debug log exists: $(Test-Path $logFile)"
if (Test-Path $logFile) { Get-Content $logFile | Select-Object -Last 20 }
$crashLog = 'd:/Project/1 More Click/1 More Click v0.5/Portable/crash.log'
Write-Host "Crash log exists: $(Test-Path $crashLog)"