# UI Automation script for 1MoreClick actctr_off toggle
Write-Host "=== UI Automation: Finding 1MoreClick controls ==="

try {
    # Load UI Automation assemblies
    Add-Type -AssemblyName System.Windows.Forms
    
    # Find the 1MoreClick process and its window
    $proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
    if (-not $proc) {
        Write-Host "1MoreClick process not found"
        exit
    }
    
    Write-Host "Process: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"
    Write-Host "MainWindowHandle: $($proc.MainWindowHandle)"
    Write-Host ""
    
    # Try to bring window to foreground
    $hwnd = $proc.MainWindowHandle
    if ($hwnd -ne 0) {
        Write-Host "Main window handle: $hwnd"
    } else {
        Write-Host "MainWindowHandle is 0 - window might not be realized yet"
        # Try to find all windows for this process
        $allProcs = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
    }
    
    # Use SendMessage to get window info
    $signature = @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public class Win32 {
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool EnableWindow(IntPtr hWnd, bool bEnable);
    [DllImport("user32.dll")]
    public static extern IntPtr GetParent(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")]
    public static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool EnumChildWindows(IntPtr hWndParent, EnumChildProc lpEnumFunc, IntPtr lParam);
    public delegate bool EnumChildProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern int GetDlgCtrlID(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern int GetDlgCtrlID_2(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")]
    public static extern int SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);
}
public struct RECT {
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}
'@
    Add-Type $signature -Language CSharp
    
    if ($hwnd -ne 0) {
        # Restore and bring to front
        [Win32]::ShowWindow($hwnd, 5) | Out-Null  # SW_SHOW
        [Win32]::SetForegroundWindow($hwnd) | Out-Null
        Write-Host "Window brought to foreground"
    }
    
    # Try to send keys to toggle actctr_off and click Apply All
    # We'll use SendKeys to navigate the UI
    Start-Sleep -Milliseconds 500
    
    Write-Host ""
    Write-Host "=== Attempting SendKeys navigation ==="
    Write-Host "Sending Ctrl+Tab to cycle through tabs..."
    
    # Send Ctrl+Tab multiple times to reach the BackgroundCfgTab (Tab 4)
    # The app starts on Tab 0, so we need 4 Ctrl+Tabs to reach Tab 4
    [System.Windows.Forms.SendKeys]::SendWait("^{TAB}^{TAB}^{TAB}^{TAB}")
    Start-Sleep -Milliseconds 500
    
    Write-Host "Sent Ctrl+Tab x4 to reach BackgroundCfgTab"
    Write-Host ""
    Write-Host "=== ACTIONS NEEDED MANUALLY ==="
    Write-Host "1. In the System Settings category, find 'Security & Maintenance Notification' toggle"
    Write-Host "2. Toggle it to ON position (click the toggle)"
    Write-Host "3. Press APPLY ALL button"
    Write-Host "4. Then toggle it back to OFF position"
    Write-Host "5. Press APPLY ALL button again"
    Write-Host ""
    
} catch {
    Write-Host "Error: $($_.Exception.Message)"
    Write-Host $_.Exception.StackTrace
}

# Check Security and Maintenance Checks subkeys
Write-Host "--- HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance ---"
$samBase = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance"
if (Test-Path $samBase) {
    $props = Get-ItemProperty -Path $samBase -ErrorAction SilentlyContinue
    Write-Host "Key EXISTS. Properties:"
    if ($props) {
        foreach ($p in $props.PSObject.Properties) {
            if ($p.Name -notmatch "^PS") {
                Write-Host "  $($p.Name) = $($p.Value)"
            }
        }
    }
} else {
    Write-Host "Key does NOT exist"
}
Write-Host ""

# Check Checks subkeys
Write-Host "--- Security and Maintenance\Checks subkeys ---"
$checksBase = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks"
if (Test-Path $checksBase) {
    $children = Get-ChildItem -Path $checksBase -ErrorAction SilentlyContinue
    foreach ($child in $children) {
        Write-Host "  $($child.PSChildName)"
        try {
            $p = Get-ItemProperty -Path $child.PSPath -ErrorAction SilentlyContinue
            if ($p -and $p.PSObject.Properties.Name -contains "CheckSetting") {
                $hex = if ($p.CheckSetting -is [byte[]]) { ($p.CheckSetting | ForEach-Object { $_.ToString("X2") }) -join " " } else { $p.CheckSetting.ToString() }
                Write-Host "    CheckSetting = $hex"
            }
        } catch {}
    }
} else {
    Write-Host "Checks key does NOT exist"
}
Write-Host ""

# Check the exact SecurityAndMaintenance notification channel
Write-Host "--- Notification channel: Windows.SystemToast.SecurityAndMaintenance ---"
$samNotif = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance"
if (Test-Path $samNotif) {
    $props = Get-ItemProperty -Path $samNotif -ErrorAction SilentlyContinue
    Write-Host "Key EXISTS"
    if ($props -and $props.PSObject.Properties.Name -contains "Enabled") {
        Write-Host "  Enabled = $($props.Enabled)"
    } else {
        Write-Host "  Enabled = NOT SET"
    }
    # List ALL values
    foreach ($p in $props.PSObject.Properties) {
        if ($p.Name -notmatch "^PS") {
            Write-Host "  $($p.Name) = $($p.Value)"
        }
    }
} else {
    Write-Host "Key does NOT exist"
}
Write-Host ""

# Check the parent Notifications\Settings for any Security-related keys
Write-Host "--- All notification subkeys containing 'Security' or 'Maintenance' ---"
$notifSettings = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
if (Test-Path $notifSettings) {
    Get-ChildItem -Path $notifSettings -ErrorAction SilentlyContinue | Where-Object {
        $_.PSChildName -match "Security|Maintenance|Health"
    } | ForEach-Object {
        Write-Host "  $($_.PSChildName)"
        $p = Get-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue
        if ($p -and $p.PSObject.Properties.Name -contains "Enabled") {
            Write-Host "    Enabled = $($p.Enabled)"
        } else {
            Write-Host "    Enabled = NOT SET"
        }
    }
}
Write-Host ""

# Check if there is a DisableNotificationCenter policy
Write-Host "--- DisableNotificationCenter policy ---"
$explorerPolicies = "HKCU:\Software\Policies\Microsoft\Windows\Explorer"
if (Test-Path $explorerPolicies) {
    $props = Get-ItemProperty -Path $explorerPolicies -ErrorAction SilentlyContinue
    foreach ($p in $props.PSObject.Properties) {
        if ($p.Name -notmatch "^PS") {
            Write-Host "  $($p.Name) = $($p.Value)"
        }
    }
} else {
    Write-Host "HKCU\...\Policies\Microsoft\Windows\Explorer does NOT exist"
}
Write-Host ""

Write-Host "=========================================="
Write-Host "DONE"
Write-Host "=========================================="
