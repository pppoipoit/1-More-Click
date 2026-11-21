# Check process integrity level
$process = Get-Process -Name '1MoreClick' -ErrorAction SilentlyContinue
if ($process) {
    Write-Host "=== Process Info ==="
    Write-Host "PID: $($process.Id)"
    Write-Host "Name: $($process.ProcessName)"
    Write-Host "MainWindowTitle: '$($process.MainWindowTitle)'"
    Write-Host "Responding: $($process.Responding)"
    
    # Try to get integrity level via WMI
    try {
        $proc = Get-CimInstance Win32_Process -Filter "ProcessId = $($process.Id)"
        Write-Host "WMI Process found: $($proc -ne $null)"
    } catch {
        Write-Host "WMI error: $($_.Exception.Message)"
    }
} else {
    Write-Host "Process not found"
}

# Check UAC settings
Write-Host "`n=== UAC Settings ==="
try {
    $lua = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' -Name 'EnableLUA' -ErrorAction SilentlyContinue
    Write-Host "EnableLUA: $($lua.EnableLUA)"
} catch { Write-Host "Cannot read EnableLUA" }
try {
    $consent = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' -Name 'ConsentPromptBehaviorAdmin' -ErrorAction SilentlyContinue
    Write-Host "ConsentPromptBehaviorAdmin: $($consent.ConsentPromptBehaviorAdmin)"
} catch { Write-Host "Cannot read ConsentPromptBehaviorAdmin" }
try {
    $install = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' -Name 'InstallVisualStyle' -ErrorAction SilentlyContinue
    Write-Host "InstallVisualStyle: $($install.InstallVisualStyle)"
} catch { Write-Host "Cannot read InstallVisualStyle" }

# Try loading UIAutomation
Write-Host "`n=== UI Automation Test ==="
try {
    Add-Type -AssemblyName UIAutomationClient
    Add-Type -AssemblyName UIAutomationTypes
    Write-Host "UIAutomation assemblies loaded"
    $ae = [Automation.AutomationElement]::RootElement
    Write-Host "RootElement accessible: $($ae -ne $null)"
} catch {
    Write-Host "UIAutomation error: $($_.Exception.Message)"
}
