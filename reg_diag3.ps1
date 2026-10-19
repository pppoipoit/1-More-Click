# Comprehensive actctr_off diagnosis
Write-Host "=========================================="
Write-Host "Comprehensive actctr_off Diagnosis"
Write-Host "=========================================="
Write-Host ""

# 1. Process check
Write-Host "--- 1. Process Check ---"
$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if ($proc) {
    Write-Host "1MoreClick.exe is RUNNING (PID: $($proc.Id))"
} else {
    Write-Host "1MoreClick.exe is NOT running"
}
Write-Host ""

# 2. HideSCAHealth state
Write-Host "--- 2. HideSCAHealth ---"
$explorerKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
if (Test-Path $explorerKey) {
    $val = Get-ItemProperty -Path $explorerKey -Name "HideSCAHealth" -ErrorAction SilentlyContinue
    if ($val) {
        Write-Host "HideSCAHealth = $($val.HideSCAHealth)"
    } else {
        Write-Host "HideSCAHealth = ABSENT"
    }
} else {
    Write-Host "Explorer Policies key does NOT exist"
}
Write-Host ""

# 3. Notification channels
Write-Host "--- 3. Notification Channels ---"
$notifRoot = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
$samKeys = @("Windows.SystemToast.SecurityAndManagement", "Windows.SystemToast.SecurityAndMaintenance")
foreach ($keyName in $samKeys) {
    $fullPath = Join-Path $notifRoot $keyName
    Write-Host "Key: $keyName"
    if (Test-Path $fullPath) {
        $props = Get-ItemProperty -Path $fullPath -ErrorAction SilentlyContinue
        if ($props -and $props.PSObject.Properties.Name -contains "Enabled") {
            Write-Host "  Enabled = $($props.Enabled)"
        } else {
            Write-Host "  Enabled = NOT SET"
        }
        $subs = Get-ChildItem -Path $fullPath -ErrorAction SilentlyContinue
        if ($subs) {
            foreach ($sub in $subs) {
                $sp = Get-ItemProperty -Path $sub.PSPath -ErrorAction SilentlyContinue
                $enabled = "NOT SET"
                if ($sp -and $sp.PSObject.Properties.Name -contains "Enabled") {
                    $enabled = $sp.Enabled
                }
                Write-Host "  $($sub.PSChildName) -> Enabled=$enabled"
            }
        }
    } else {
        Write-Host "  Key does NOT exist"
    }
    Write-Host ""
}

# 4. DisableNotificationCenter
Write-Host "--- 4. DisableNotificationCenter ---"
$discPath = "HKCU:\Software\Policies\Microsoft\Windows\Explorer"
if (Test-Path $discPath) {
    $props = Get-ItemProperty -Path $discPath -ErrorAction SilentlyContinue
    if ($props -and $props.PSObject.Properties.Name -contains "DisableNotificationCenter") {
        Write-Host "DisableNotificationCenter = $($props.DisableNotificationCenter)"
    } else {
        Write-Host "DisableNotificationCenter = NOT SET"
    }
} else {
    Write-Host "Key does NOT exist"
}
Write-Host ""

# 5. Process enumeration for UI automation
Write-Host "--- 5. Process Enumeration ---"
try {
    Add-Type -AssemblyName System.Windows.Forms
    $procs = [System.Diagnostics.Process]::GetProcessesByName("1MoreClick")
    Write-Host "Found $($procs.Count) process(es)"
    if ($procs.Count -gt 0) {
        Write-Host "PID: $($procs[0].Id)"
        Write-Host "MainWindowTitle: $($procs[0].MainWindowTitle)"
    }
} catch {
    Write-Host "Error: $($_.Exception.Message)"
}
Write-Host ""

Write-Host "=========================================="
Write-Host "END OF DIAGNOSIS"
Write-Host "=========================================="
