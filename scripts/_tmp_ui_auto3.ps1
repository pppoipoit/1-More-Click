# Load UIAutomation from GAC
Add-Type -Path "C:\Windows\Microsoft.NET\assembly\GAC_MSIL\UIAutomationClient\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationClient.dll"
Add-Type -Path "C:\Windows\Microsoft.NET\assembly\GAC_MSIL\UIAutomationTypes\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationTypes.dll"
Write-Host "UIAutomation assemblies loaded from GAC"

# Find 1MoreClick window
$desktop = [System.Windows.Automation.AutomationElement]::RootElement
$condition = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::NameProperty, "1 More Click v1.6.15 (b102)")
$window = $desktop.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)

if ($window -eq $null) {
    # Try partial match
    $condition2 = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, "1MoreClick")
    $window = $desktop.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition2)
}

if ($window -eq $null) {
    Write-Host "Window not found"
    exit
}

Write-Host "Window found: $($window.CurrentName)"
Write-Host "ProcessId: $($window.CurrentProcessId)"

# Get all top-level children
$children = $window.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.AutomationElement]::TrueCondition)
Write-Host "Top-level children count: $($children.Count)"
foreach ($child in $children) {
    Write-Host "  CtrlType: $($child.CurrentControlType.ProgrammaticName) Name: '$($child.CurrentName)' Class: $($child.CurrentClassName) AutomationId: $($child.CurrentAutomationId)"
}