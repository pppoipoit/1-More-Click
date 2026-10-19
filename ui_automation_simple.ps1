# Simplified UI Automation for 1MoreClick
Write-Host "=== UI Automation for 1MoreClick ==="

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "1MoreClick process not found"
    exit 1
}
Write-Host "Process: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"
Write-Host "MainWindowHandle: $($proc.MainWindowHandle)"
Write-Host ""

Add-Type -AssemblyName System.Windows.Forms

$hwnd = $proc.MainWindowHandle
if ($hwnd -ne 0) {
    # Bring window to foreground
    $sig = @'
using System;
using System.Runtime.InteropServices;
public class Win32 {
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool SetFocus(IntPtr hWnd);
}
'@
    Add-Type $sig -Language CSharp
    [Win32]::ShowWindow($hwnd, 5) | Out-Null
    [Win32]::SetForegroundWindow($hwnd) | Out-Null
    [Win32]::SetFocus($hwnd) | Out-Null
    Write-Host "Window brought to foreground"
    Start-Sleep -Milliseconds 500

    Write-Host "Sending Ctrl+Tab x4 to reach BackgroundCfgTab (Tab 4)..."
    [System.Windows.Forms.SendKeys]::SendWait("^{TAB}^{TAB}^{TAB}^{TAB}")
    Start-Sleep -Milliseconds 500
    Write-Host "Tabs sent"

    # Now try to find controls using UI Automation COM object
    try {
        $auto = New-Object -ComObject "UIAutomationClient.CUIAutomation"
        $el = $auto.ElementFromHandle($hwnd)
        Write-Host ""
        Write-Host "Root element: $($el.Current.Name)"

        # Walk children
        Write-Host ""
        Write-Host "--- Child elements (depth 1) ---"
        $walker = $auto.RawViewWalker
        $child = $walker.FirstChild($el)
        $idx = 0
        while ($child -ne $null) {
            Write-Host "[$idx] Type=$($child.Current.ControlType) Name='$($child.Current.Name)' AID='$($child.Current.AutomationId)' Class='$($child.Current.ClassName)'"
            $idx++
            $child = $walker.NextSibling($child)
        }
        Write-Host "Total depth-1 children: $idx"
    } catch {
        Write-Host "UI Automation error: $($_.Exception.Message)"
    }
}
