# Fixed: Use ControlType.Id and proper filtering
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
    [DllImport("user32.dll")]
    public static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
}
'@
Add-Type $sig -Language CSharp

[Win32]::ShowWindow($hwnd, 5) | Out-Null
[Win32]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 300

# Function to click at coordinates
function Click-At([int]$x, [int]$y) {
    [Win32]::SetCursorPos($x, $y)
    [Win32]::mouse_event(0x0002, $x, $y, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 50
    [Win32]::mouse_event(0x0004, $x, $y, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 150
}

# Function to enumerate ALL controls with correct ControlType
function Get-AllControls {
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
    $trueCond = [System.Windows.Automation.Condition]::TrueCondition
    $all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $trueCond)
    $result = @()
    for ($i = 0; $i -lt $all.Count; $i++) {
        $el = $all.Item($i)
        $result += [PSCustomObject]@{
            Name = $el.Current.Name
            AID = $el.Current.AutomationId
            Class = $el.Current.ClassName
            CType = $el.Current.ControlType.Id
            CTypeName = $el.Current.ControlType.LocalizedControlType
            Rect = $el.Current.BoundingRectangle
            Enabled = $el.Current.IsEnabled
            Offscreen = $el.Current.IsOffscreen
            Element = $el
        }
    }
    return $result
}

# Get current controls
$controls = Get-AllControls
Write-Host "Total controls: $($controls.Count)"

# Find the System Settings RadioButton (CatSystem)
Write-Host ""
Write-Host "--- Finding CatSystem RadioButton ---"
$catSystem = $controls | Where-Object { $_.AID -eq "CatSystem" }
if ($catSystem) {
    Write-Host "Found CatSystem at Rect=$($catSystem.Rect)"
    $rect = $catSystem.Rect
    $cx = [int]($rect.X + $rect.Width / 2)
    $cy = [int]($rect.Y + $rect.Height / 2)
    Write-Host "Clicking at ($cx, $cy) to select System Settings..."
    Click-At $cx $cy
    Start-Sleep -Milliseconds 500
}

# Re-enumerate after clicking CatSystem
$controls2 = Get-AllControls
Write-Host ""
Write-Host "--- After clicking CatSystem: $($controls2.Count) controls ---"

# Show ToggleButtons
Write-Host ""
Write-Host "--- ToggleButtons ---"
$controls2 | Where-Object { $_.CType -eq 5027 } | ForEach-Object {
    Write-Host "  Name='$($_.Name)' AID='$($_.AID)' Rect=$($_.Rect) Enabled=$($_.Enabled)"
}

# Show all controls with meaningful names in the right panel
Write-Host ""
Write-Host "--- Controls with names in content area (x>500) ---"
$controls2 | Where-Object { $_.Rect.X -gt 500 -and $_.Name -ne "" } | ForEach-Object {
    Write-Host "  [$($_.CTypeName)] Name='$($_.Name)' AID='$($_.AID)' Rect=$($_.Rect) Enabled=$($_.Enabled)"
}

# Show ALL controls with non-empty AID
Write-Host ""
Write-Host "--- All controls with AutomationId ---"
$controls2 | Where-Object { $_.AID -ne "" } | ForEach-Object {
    Write-Host "  [$($_.CTypeName)] Name='$($_.Name)' AID='$($_.AID)' Rect=$($_.Rect)"
}

# Check if debug_actctr.log exists after interaction
Write-Host ""
Write-Host "=== Debug log check ==="
$logPath = "E:\Project\1 More Click\1 More Click v0.5\Portable\debug_actctr.log"
if (Test-Path $logPath) {
    Write-Host "debug_actctr.log EXISTS:"
    Get-Content $logPath
} else {
    Write-Host "debug_actctr.log does NOT exist (no toggle applied via UI yet)"
}

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) { Write-Host "1MoreClick not found"; exit 1 }
Write-Host "Process: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"

$hwnd = $proc.MainWindowHandle

# Win32 helpers for mouse click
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

[Win32]::ShowWindow($hwnd, 5) | Out-Null
[Win32]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 300

# Click on TabCfg tab header (approximately center of the tab header rectangle)
# From previous output: TabCfg Rect='650,199,94,42'
# Center would be (650+47, 199+21) = (697, 220)
Write-Host "Clicking on TabCfg tab header at (697, 220)..."
[Win32]::SetCursorPos(697, 220)
[Win32]::mouse_event(0x0002, 697, 220, 0, [UIntPtr]::Zero)  # LEFT DOWN
Start-Sleep -Milliseconds 100
[Win32]::mouse_event(0x0004, 697, 220, 0, [UIntPtr]::Zero)  # LEFT UP

Start-Sleep -Milliseconds 500
Write-Host "Tab switched. Waiting for content to render..."

# Now enumerate ALL controls (including unnamed ones)
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
$trueCond = [System.Windows.Automation.Condition]::TrueCondition
$allDescendants = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $trueCond)
Write-Host "Total descendants after clicking TabCfg: $($allDescendants.Count)"
Write-Host ""

# Show ALL controls
Write-Host "--- ALL controls (including unnamed) ---"
$toggleButtons = @()
$buttons = @()
$expanders = @()

for ($i = 0; $i -lt $allDescendants.Count; $i++) {
    $el = $allDescendants.Item($i)
    $name = $el.Current.Name
    $aid = $el.Current.AutomationId
    $ctype = $el.Current.ControlType
    $rect = $el.Current.BoundingRectangle
    $enabled = $el.Current.IsEnabled
    $offscreen = $el.Current.IsOffscreen
    $className = $el.Current.ClassName

    $typeName = switch ($ctype) {
        5026 { "Button" }
        5027 { "ToggleButton" }
        5028 { "CheckBox" }
        5029 { "Edit" }
        5030 { "ListItem" }
        5031 { "TabItem" }
        5046 { "ComboBox" }
        5048 { "Custom" }
        5035 { "Pane" }
        5039 { "Table" }
        default { "Type:$ctype" }
    }

    Write-Host "  [$typeName] Name='$name' AID='$aid' Class='$className' Enabled=$enabled Offscreen=$offscreen Rect='$rect'"

    if ($ctype -eq 5027) { $toggleButtons += [PSCustomObject]@{Name=$name; AID=$aid; Element=$el; Rect=$rect} }
    if ($ctype -eq 5026) { $buttons += [PSCustomObject]@{Name=$name; AID=$aid; Element=$el; Rect=$rect} }
}

Write-Host ""
Write-Host "--- ToggleButtons found: $($toggleButtons.Count) ---"
$toggleButtons | ForEach-Object {
    Write-Host "  Name='$($_.Name)' AID='$($_.AID)' Rect=$($_.Rect)"
}

Write-Host ""
Write-Host "--- Buttons found: $($buttons.Count) ---"
$buttons | ForEach-Object {
    Write-Host "  Name='$($_.Name)' AID='$($_.AID)' Rect=$($_.Rect)"
}
