Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);' -Name WinG2 -Namespace W32
function Find-Auto($root, $id){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
  return $root.FindFirst([Windows.Automation.TreeScope]::Descendants, $c)
}
function Find-Name($root, $text){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
}
function DumpKids($el, $label){
  Write-Host ("--- children of "+$label+" ---")
  try{
    $kids = $el.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
    Write-Host ("kidcount="+$kids.Count)
    $i=0
    foreach($k in $kids){
      try{
        $n=""; $aid=""; $ct=""; $en=""
        try{ $n=$k.Current.Name }catch{}
        try{ $aid=$k.Current.AutomationId }catch{}
        try{ $ct=$k.Current.ControlType.ProgrammaticName }catch{}
        try{ $en=$k.Current.IsEnabled }catch{}
        Write-Host ("["+$i+"] CT="+$ct+" AID="+$aid+" EN="+$en+" NAME=["+$n+"]")
      }catch{}
      $i++
      if($i -gt 60){ break }
    }
  }catch{ Write-Host ("dump err "+$_.Exception.Message) }
}
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
$p=$procs[0]; Write-Host ("reusing pid="+$p.Id)
[W32.WinG2]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG2]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.WinG2]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Write-Host ("title="+$root.Current.Name)
$tab = Find-Auto $root "TabCfg"
if($tab){ Write-Host "found TabCfg"; try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabCfg selected" }catch{ Write-Host ("sel err "+$_.Exception.Message) } }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
foreach($t in @("Enable Group Policy Editor (Windows Home Edition)","Group Policy Editor","gpedit_home","System Settings","TARGET OS")){
  $h = Find-Name $root $t
  Write-Host ($t+" hits="+$h.Count)
  foreach($x in $h){ try{ Write-Host ("  rect="+$x.Current.BoundingRectangle+" off="+$x.Current.IsOffscreen+" en="+$x.Current.IsEnabled) }catch{} }
}
$all = $root.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)
Write-Host ("total descendants="+$all.Count)
$pol=@()
foreach($e in $all){ try{ if($e.Current.Name -match "Policy|gpedit|Group"){ $pol+=$e } }catch{} }
Write-Host ("policy-ish="+$pol.Count)
foreach($e in $pol){ try{ Write-Host ("CT="+$e.Current.ControlType.ProgrammaticName+" AID="+$e.Current.AutomationId+" EN="+$e.Current.IsEnabled+" NAME=["+$e.Current.Name+"] rect="+$e.Current.BoundingRectangle+" off="+$e.Current.IsOffscreen) }catch{} }
Write-Host DONEG2
