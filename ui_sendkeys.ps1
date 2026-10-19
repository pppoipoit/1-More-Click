# SendKeys approach to interact with 1MoreClick
Add-Type -AssemblyName System.Windows.Forms

Write-Host "=== 1MoreClick UI Interaction via SendKeys ==="

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "1MoreClick process not found - starting it..."
    Start-Process "Portable\1MoreClick.exe" -Wait -Seconds 5
    $proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
}

if ($proc) {
    Write-Host "Process found: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"
    $hwnd = $proc.MainWindowHandle
    Write-Host "MainWindowHandle: $hwnd"
    
    # Bring to foreground
    $sig = @'
using System;
using System.Runtime.InteropServices;
public class Win32 {
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
}
'@
    Add-Type $sig -Language CSharp
    [Win32]::ShowWindow($hwnd, 5) | Out-Null
    [Win32]::SetForegroundWindow($hwnd) | Out-Null
    
    Start-Sleep -Milliseconds 500
    
    # Navigate through tabs to reach Tab 4 (BackgroundCfgTab)
    # Tab index: 0=Startup, 1=Utilities, 2=Locations, 3=BackgroundCfg, 4=Foreground
    # Send Ctrl+Tab 4 times
    Write-Host "Navigating to BackgroundCfgTab (Tab 4) via Ctrl+Tab x4..."
    [System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
    Start-Sleep -Milliseconds 200
    [System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
    Start-Sleep -Milliseconds 200
    [System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
    Start-Sleep -Milliseconds 200
    [System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
    Start-Sleep -Milliseconds 500
    Write-Host "Reached BackgroundCfgTab"
    
    # Now we need to find the actctr_off toggle.
    # The toggle is in the "System Settings" section of the BackgroundCfgTab.
    # Let's try Tab navigation to find it.
    Write-Host ""
    Write-Host "Pressing Tab to navigate through controls..."
    Write-Host "(Toggle the actctr_off switch MANUALLY if needed)"
    Write-Host ""
    
    # We'll capture the registry state before and after
    Write-Host "=== BEFORE: Toggle state check ==="
    $explorerKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
    $val = Get-ItemProperty -Path $explorerKey -Name "HideSCAHealth" -ErrorAction SilentlyContinue
    Write-Host "HideSCAHealth = $($val.HideSCAHealth)"
    
    $samKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance"
    if (Test-Path $samKey) {
        $samVal = Get-ItemProperty -Path $samKey -ErrorAction SilentlyContinue
        Write-Host "Windows.SystemToast.SecurityAndMaintenance\Enabled = $($samVal.Enabled)"
    }
    
    Write-Host ""
    Write-Host "=== Please toggle actctr_off to ON, then press APPLY ALL ==="
    Write-Host "=== Then toggle back to OFF, then press APPLY ALL ==="
    Write-Host "=== Then run reg_diag3.ps1 to check results ==="
} else {
    Write-Host "Could not find or start 1MoreClick"
}
