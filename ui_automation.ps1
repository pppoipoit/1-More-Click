# UI Automation: Enumerate 1MoreClick controls and try to toggle actctr_off
Write-Host "=== UI Automation for 1MoreClick ==="

# Load UI Automation
Add-Type -AssemblyName System.Windows.Forms

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "1MoreClick process not found - please run Portable\1MoreClick.exe first"
    exit 1
}

Write-Host "Process found: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"

# Define Win32 functions
$sig = @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class Win32 {
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool EnumChildWindows(IntPtr hWndParent, EnumChildProc lpEnumFunc, IntPtr lParam);
    public delegate bool EnumChildProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")]
    public static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
}
'@
Add-Type $sig -Language CSharp

$hwnd = $proc.MainWindowHandle
if ($hwnd -eq 0) {
    Write-Host "MainWindowHandle is 0"
    exit 1
}

Write-Host "MainWindowHandle: $hwnd"

# Bring to foreground
[Win32]::ShowWindow($hwnd, 5) | Out-Null
[Win32]::SetForegroundWindow($hwnd) | Out-Null
Write-Host "Window brought to foreground"

Start-Sleep -Milliseconds 500

# Enumerate child windows
Write-Host ""
Write-Host "--- Enumerating child windows ---"
$childWindows = @()
$enumCallback = New-Object Win32+EnumChildProc {
    param([IntPtr]$hWnd, [IntPtr]$lParam)
    $len = [Win32]::GetWindowTextLength($hWnd)
    if ($len -gt 0) {
        $sb = New-Object System.Text.StringBuilder($len + 1)
        [Win32]::GetWindowText($hWnd, $sb, $sb.Capacity) | Out-Null
        $text = $sb.ToString()
    } else {
        $text = "<no text>"
    }
    $classSb = New-Object System.Text.StringBuilder(256)
    [Win32]::GetClassName($hWnd, $classSb, $classSb.Capacity) | Out-Null
    $className = $classSb.ToString()
    
    if ($text -ne "<no text>" -and $text.Length -gt 0) {
        $childWindows += [PSCustomObject]@{
            hWnd = $hWnd
            Text = $text
            Class = $className
        }
    }
    return $true
}

[Win32]::EnumChildWindows($hwnd, $enumCallback, [IntPtr]::Zero) | Out-Null

Write-Host "Found $($childWindows.Count) child windows with text"
foreach ($w in $childWindows) {
    Write-Host "  [$($w.Class)] $($w.Text)"
}

# Try to find the APPLY ALL button and actctr_off toggle
Write-Host ""
Write-Host "--- Looking for relevant controls ---"
$applyMatch = $childWindows | Where-Object { $_.Text -match "Apply|APPLY|apply" }
$toggleMatch = $childWindows | Where-Object { $_.Text -match "Security.*Maintenance|actctr" }

Write-Host "APPLY buttons found:"
foreach ($b in $applyMatch) {
    Write-Host "  [$($b.Class)] $($b.Text) (hWnd=$($b.hWnd))"
}

Write-Host "Toggle-like controls:"
foreach ($t in $childWindows) {
    if ($t.Class -eq "ToggleButton" -or $t.Class -eq "Button" -or $t.Text -match "Notification") {
        Write-Host "  [$($t.Class)] $($t.Text) (hWnd=$($t.hWnd))"
    }
}
