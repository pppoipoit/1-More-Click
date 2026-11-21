# Try loading UIAutomation from GAC path
$paths = @(
    "C:\Windows\Microsoft.NET\Framework\v4.0.30319\UIAutomationClient.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\UIAutomationClient.dll",
    "C:\Windows\Microsoft.NET\Framework\v4.0.30319\UIAutomationTypes.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\UIAutomationTypes.dll"
)

foreach ($p in $paths) {
    if (Test-Path $p) {
        Write-Host "Found: $p"
        try {
            Add-Type -Path $p
            Write-Host "  Loaded OK"
        } catch {
            Write-Host "  Failed: $($_.Exception.Message)"
        }
    }
}

# Try with full type name
Write-Host "`nTrying full type names..."
try {
    $ae = [System.Windows.Automation.AutomationElement]::RootElement
    Write-Host "System.Windows.Automation.AutomationElement works! Children: $($ae.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.AutomationElement]::TrueCondition).Count)"
} catch {
    Write-Host "System.Windows.Automation.AutomationElement failed: $($_.Exception.Message)"
}

# Find 1MoreClick window
try {
    $desktop = [System.Windows.Automation.AutomationElement]::RootElement
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, "1 More Click v1.6.15 (b102)")
    $window = $desktop.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    if ($window -ne $null) {
        Write-Host "Window found! ProcessId: $($window.CurrentProcessId)"
        Write-Host "Window Name: $($window.CurrentName)"
    } else {
        Write-Host "Window not found with exact name"
        # Try partial match
        $condition2 = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::NameProperty, "1MoreClick")
        $window2 = $desktop.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition2)
        if ($window2 -ne $null) {
            Write-Host "Found with partial match: $($window2.CurrentName)"
        } else {
            Write-Host "Not found with partial match either"
        }
    }
} catch {
    Write-Host "Error finding window: $($_.Exception.Message)"
}