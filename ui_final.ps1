# Load UI Automation assemblies
try {
    Add-Type -AssemblyName UIAutomationClient
    Add-Type -AssemblyName UIAutomationTypes
} catch {}

# Also try loading by specific names
try {
    [void][System.Windows.Automation.AutomationElement]
    $hasUIA = $true
} catch {
    $hasUIA = $false
}

Write-Host "UIAutomation available: $hasUIA"

# Find the process
$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "1MoreClick not found"
    exit 1
}
Write-Host "Process: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"

# Load Win32 helpers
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
}
'@
Add-Type $sig -Language CSharp

$hwnd = $proc.MainWindowHandle
[Win32]::ShowWindow($hwnd, 5) | Out-Null
[Win32]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 500

# Navigate to BackgroundCfgTab
Write-Host "Navigating to BackgroundCfgTab (Ctrl+Tab x4)..."
[System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
Start-Sleep -Milliseconds 200
[System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
Start-Sleep -Milliseconds 200
[System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
Start-Sleep -Milliseconds 200
[System.Windows.Forms.SendKeys]::SendWait("^{TAB}")
Start-Sleep -Milliseconds 500
Write-Host "Done navigating"

if ($hasUIA) {
    Write-Host "Using UI Automation to find controls..."
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
    Write-Host "Root element: $($root.Current.Name)"

    $controls = @()
    function Find-Controls {
        param($el)
        try {
            $name = $el.Current.Name
            $aid = $el.Current.AutomationId
            $cname = $el.Current.ClassName
            $ctype = $el.Current.ControlType
            $enabled = $el.Current.IsEnabled
            $rect = $el.Current.BoundingRectangle

            if ($name -or $aid) {
                $controls += [PSCustomObject]@{
                    Name = $name
                    AID = $aid
                    Class = $cname
                    Type = $ctype
                    Rect = $rect
                    Enabled = $enabled
                    Element = $el
                }
            }

            $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
            $child = $walker.GetFirstChild($el)
            while ($child) {
                Find-Controls $child
                $child = $walker.GetNextSibling($child)
            }
        } catch {}
    }

    Find-Controls $root

    Write-Host "Total controls found: $($controls.Count)"
    Write-Host ""

    # Show relevant controls
    Write-Host "--- ToggleButton / Button / CheckBox ---"
    $controls | Where-Object { $_.Type -in @(5026, 5027, 5028) } | ForEach-Object {
        Write-Host "  [$($_.Type)] '$($_.Name)' AID='$($_.AID)' Enabled=$($_.Enabled) Rect=$($_.Rect)"
    }

    Write-Host ""
    Write-Host "--- Controls matching Security/Apply/actctr ---"
    $controls | Where-Object { $_.Name -match "Security|Apply|actctr|Notification" } | ForEach-Object {
        Write-Host "  [$($_.Type)] '$($_.Name)' AID='$($_.AID)' Rect=$($_.Rect)"
    }
} else {
    Write-Host "UI Automation not available. Using SendKeys approach."
    Write-Host "Sending Tab x30 + Space to try to reach actctr toggle..."
    for ($i = 0; $i -lt 30; $i++) {
        [System.Windows.Forms.SendKeys]::SendWait("{TAB}")
        Start-Sleep -Milliseconds 100
    }
    Write-Host "Trying Space to toggle..."
    [System.Windows.Forms.SendKeys]::SendWait(" ")
}
