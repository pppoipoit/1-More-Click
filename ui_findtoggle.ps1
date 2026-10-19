# Find toggle buttons by searching ALL controls with ProgrammaticName
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) { Write-Host "1MoreClick not found"; exit 1 }

$hwnd = $proc.MainWindowHandle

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
    [DllImport("user32.d")]
    public static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
}
'@
Add-Type $sig -Language CSharp

[Win32]::ShowWindow($hwnd, 5) | Out-Null
[Win32]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 300

# Navigate to BackgroundCfgTab
[System.Windows.Forms.SendKeys]::SendWait("^{TAB}{TAB}^{TAB}^{TAB}")
Start-Sleep -Milliseconds 500

# Click on TabCfg
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
$trueCond = [System.Windows.Automation.Condition]::TrueCondition
$all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $trueCond)

Write-Host "Looking for TabCfg RadioButton..."
for ($i = 0; $i -lt $all.Count; $i++) {
    $el = $all.Item($i)
    if ($el.Current.AutomationId -eq "TabCfg") {
        $rec = $el.Current.BoundingRectangle
        $cx = [int]($rec.X + $rec.Width / 2)
        $cy = [int]($rec.Y + $rec.Height / 2)
        Write-Host "Clicking TabCfg at ($cx, $cy)"
        [Win32]::SetCursorPos($cx, $cy)
        [Win32]::mouse_event(0x0002, $cx, $cy, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 50
        [Win32]::mouse_event(0x0004, $cx, $cy, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 500
        break
    }
}

# Click on CatSystem (System Settings)
$all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $trueCond)
Write-Host "Looking for CatSystem RadioButton..."
for ($i = 0; $i -lt $all.Count; $i++) {
    $el = $all.Item($i)
    if ($el.Current.AutomationId -eq "CatSystem") {
        $rec = $el.Current.BoundingRectangle
        $cx = [int]($rec.X + $rec.Width / 2)
        $cy = [int]($rec.Y + $rec.Height / 2)
        Write-Host "Clicking CatSystem at ($cx, $cy)"
        [Win32]::SetCursorPos($cx, $cy)
        [Win32]::mouse_event(0x0002, $cx, $cy, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 50
        [Win32]::mouse_event(0x0004, $cx, $cy, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 500
        break
    }
}

# Re-enumerate ALL controls
$all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $trueCond)
Write-Host ""
Write-Host "Total descendants: $($all.Count)"
Write-Host ""
Write-Host "--- ALL controls with ToggleButton or Button type ---"
for ($i = 0; $i -lt $all.Count; $i++) {
    $el = $all.Item($i)
    $ctype = $el.Current.ControlType
    $pn = $ctype.ProgrammaticName
    if ($pn -match "ToggleButton|Button|CheckBox") {
        $name = $el.Current.Name
        $aid = $el.Current.AutomationId
        $rect = $el.Current.BoundingRectangle
        $enabled = $el.Current.IsEnabled
        Write-Host "  [$pn] Name='$name' AID='$aid' Rect=$rect Enabled=$enabled"
    }
}

# Also show ALL controls without filter (to find unnamed toggle buttons)
Write-Host ""
Write-Host "--- ALL controls (no filter) ---"
for ($i = 0; $i -lt $all.Count; $i++) {
    $el = $all.Item($i)
    $pn = $el.Current.ControlType.ProgrammaticName
    $name = $el.Current.Name
    $aid = $el.Current.AutomationId
    $rect = $el.Current.BoundingRectangle
    $enabled = $el.Current.IsEnabled
    if ($rect.X -gt 500 -and $rect.Y -gt 250 -and $rect.Y -lt 1000) {
        Write-Host "  [$pn] Name='$name' AID='$aid' Rect=$rect Enabled=$enabled"
    }
}
