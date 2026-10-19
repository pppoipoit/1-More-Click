Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);' -Name WinG7 -Namespace W32
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
$p=$procs[0]
[W32.WinG7]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG7]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
function Find-Auto($root, $id){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
  return $root.FindFirst([Windows.Automation.TreeScope]::Descendants, $c)
}
$tab = Find-Auto $root "TabCfg"
if($tab){ try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabCfg selected" }catch{} }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$radios = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::RadioButton)))
foreach($r in $radios){ try{ if($r.Current.Name -match "System Settings"){ $r.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "System Settings selected" } }catch{} }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, "Enable Group Policy Editor (Windows Home Edition)")
$hits = $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
Write-Host ("hits=" + $hits.Count)
$lr = $hits[0].Current.BoundingRectangle
Write-Host ("label rect=" + $lr)
# move mouse ONTO the row center then park (no click)
[Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($lr.X + 600), [int]($lr.Y + 8))
Start-Sleep -Seconds 6
function Scan-Tips($label){
  $deskKids = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
  foreach($t in $deskKids){ try{ if($t.Current.ControlType.ProgrammaticName -eq "ControlType.ToolTip"){ Write-Host ($label + "=[" + $t.Current.Name + "]") } }catch{} }
  $inApp = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ToolTip)))
  foreach($t in $inApp){ try{ Write-Host ($label + "-inapp=[" + $t.Current.Name + "]") }catch{} }
}
Scan-Tips "TIP_ROW_CENTER"
[Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($lr.X + 1310), [int]($lr.Y + 12))
Start-Sleep -Seconds 6
Scan-Tips "TIP_ROW_RIGHT"
[Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($lr.X + 60), [int]($lr.Y + 8))
Start-Sleep -Seconds 6
Scan-Tips "TIP_ON_LABEL"
Write-Host DONETIP
