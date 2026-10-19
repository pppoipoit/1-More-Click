# UI Automation using .NET System.Windows.Automation
Write-Host "=== UI Automation (.NET) for 1MoreClick ==="

$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "1MoreClick process not found"
    exit 1
}

Write-Host "Process: PID=$($proc.Id), Title=$($proc.MainWindowTitle)"
Write-Host ""

# Load UIAutomationClient
Add-Type -AssemblyName System.Windows.Forms
try {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
} catch {
    Write-Host "Could not load UIAutomation: $($_.Exception.Message)"
}

try {
    # Use System.Windows.Automation
    $null = [System.Reflection.Assembly]::LoadWithPartialName("UIAutomationClient")
    $automation = New-Object -ComObject "UIAutomationClient.CUIAutomation"
    
    # Find the main window
    $hwnd = $proc.MainWindowHandle
    Write-Host "MainWindowHandle: $hwnd"
    
    if ($hwnd -ne 0) {
        $element = $automation.ElementFromHandle($hwnd)
        Write-Host "Root element found: $($element.Current.Name)"
        Write-Host ""
        
        # Find all toggle buttons and buttons
        Write-Host "--- Searching for ToggleButtons, Buttons, and CheckBoxes ---"
        $conditionFactory = $automation.CreateTrueCondition
        $walker = New-Object -ComObject "UIAutomationClient.CUIAutomation"
        
        # Walk the tree
        $treeWalker = $automation.RawViewWalker
        $child = $treeWalker.FirstChild($element)
        $children = @()
        while ($child -ne $null) {
            $controlType = $child.Current.ControlType
            $name = $child.Current.Name
            $automationId = $child.Current.AutomationId
            $className = $child.Current.ClassName
            $rect = $child.Current.BoundingRectangle
            
            $controlTypeName = switch ($controlType) {
                5026 "Button" { "Button" }
                5027 "ToggleButton" { "ToggleButton" }
                5028 "CheckBox" { "CheckBox" }
                5029 "Edit" { "Edit" }
                5030 "ListItem" { "ListItem" }
                5031 "TabItem" { "TabItem" }
                default { $controlType }
            }
            
            Write-Host "  [$controlTypeName] Name='$name' Id='$automationId' Class='$className' Rect=$rect"
            $children += $child
            
            $child = $treeWalker.NextSibling($child)
        }
        
        Write-Host ""
        Write-Host "Total children found: $($children.Count)"
        
        # Search for actctr-related or APPLY button
        Write-Host ""
        Write-Host "--- Filtering for relevant controls ---"
        foreach ($c in $children) {
            $name = $c.Current.Name
            $id = $c.Current.AutomationId
            if ($name -match "actctr|Security.*Maintenance|Notification|Apply" -or $id -match "actctr|Apply") {
                Write-Host "  MATCH: [$($c.Current.ControlType)] Name='$name' Id='$id'"
            }
        }
    }
} catch {
    Write-Host "Error: $($_.Exception.Message)"
    Write-Host $_.Exception.StackTrace
}
