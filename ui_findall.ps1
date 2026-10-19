# UI Automation with FindAll approach + SendKeys fallback
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms

Write-Host "=== UI Automation: FindAll approach ==="

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "1MoreClick not found"
    exit 1
}
Write-Host "Process: PID=$($proc.Id)"

# Navigate to BackgroundCfgTab
$hwnd = $proc.MainWindowHandle
Add-Type -AssemblyName System.Windows.Forms

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Win32 {
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")]
    public static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
}
public struct RECT {
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}
'@
Add-Type $sig -Language CSharp

[Win32]::ShowWindow($hwnd, 5) | Out-Null
[Win32]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 500

# Send Ctrl+Tab x4 to reach BackgroundCfgTab
Write-Host "Navigating to BackgroundCfgTab (Ctrl+Tab x4)..."
[System.Windows.Forms.SendKeys]::SendWait("^{TAB}{TAB}^{TAB}^{TAB}")
Start-Sleep -Milliseconds 500

# Try FindAll with TreeScope.Descendants
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
Write-Host "Root element: $($root.Current.Name)"

$trueCond = [System.Windows.Automation.Condition]::TrueCondition
$allDescendants = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $trueCond)
Write-Host "Total descendants found: $($allDescendants.Count)"

# Enumerate and filter
Write-Host ""
Write-Host "--- All descendants with names ---"
$relevant = @()
for ($i = 0; $i -lt $allDescendants.Count; $i++) {
    $el = $allDescendants.Item($i)
    $name = $el.Current.Name
    $aid = $el.Current.AutomationId
    $ctype = $el.Current.ControlType
    $rect = $el.Current.BoundingRectangle
    if ($name -or $aid) {
        $typeName = switch ($ctype) {
            5026 { "Button" }
            5027 { "ToggleButton" }
            5028 { "CheckBox" }
            5029 { "Edit" }
            5030 { "ListItem" }
            5031 { "TabItem" }
            5046 { "ComboBox" }
            5048 { "Custom" }
            default { "Type:$ctype" }
        }
        Write-Host "  [$typeName] '$name' AID='$aid' Rect='$rect'"
        if ($name -match "Security|Apply|actctr|Notification|toggle" -or $aid -match "actctr|actctr") {
            $relevant += $el
        }
    }
}

Write-Host ""
Write-Host "--- Relevant controls ---"
foreach ($r in $relevant) {
    Write-Host "Name='$($r.Current.Name)' AID='$($r.Current.AutomationId)' Type=$($r.Current.ControlType)"
}

# Also try SendKeys approach: Tab through and try to toggle
if ($relevant.Count -eq 0) {
    Write-Host ""
    Write-Host "No relevant controls found via UIA. Trying SendKeys approach..."
    Write-Host "Sending Tab x20 to cycle through controls..."
    for ($i = 0; $i -lt 20; $i++) {
        [System.Windows.Forms.SendKeys]::SendWait("{TAB}")
        Start-Sleep -Milliseconds 100
    }
    Write-Host "Sending Space to toggle..."
    [System.Windows.Forms.SendKeys]::SendWait(" ")
    Start-Sleep -Milliseconds 500
    Write-Host "Checking for debug_actctr.log..."
    $logPath = "E:\Project\1 More Click\1 More Click v0.5\Portable\debug_actctr.log"
    if (Test-Path $logPath) {
        Write-Host "debug_actctr.log CREATED!"
        Get-Content $logPath
    } else {
        Write-Host "debug_actctr.log still not found"
    }
}
