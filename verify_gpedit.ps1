Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);' -Name WinG -Namespace W32
function Find-Name($root, $text){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
}
function Walk($el, $depth){
  try{
    $kids = $el.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
    foreach($k in $kids){
      try{
        $n=""; $aid=""; $ct=""; $en=""; $tog=""
        try{ $n=$k.Current.Name }catch{}
        try{ $aid=$k.Current.AutomationId }catch{}
        try{ $ct=$k.Current.ControlType.ProgrammaticName }catch{}
        try{ $en=$k.Current.IsEnabled }catch{}
        if($n -match "Group Policy|gpedit|WINDOWS"){
          Write-Host ("DEPTH="+$depth+" CT="+$ct+" AID="+$aid+" EN="+$en+" NAME=["+$n+"]")
          try{
            $tp=$k.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
            Write-Host ("  TOGGLES=" + $tp.Current.ToggleState)
          }catch{ Write-Host ("  tog-err="+$_.Exception.Message) }
          try{ Write-Host ("  help=["+$k.Current.HelpText+"]") }catch{}
        }
      }catch{}
      if($depth -lt 8){ Walk $k ($depth+1) }
    }
  }catch{}
}
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
if($procs){ $p=$procs[0]; Write-Host ("reusing pid="+$p.Id) }
else { $p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru; Write-Host ("pid="+$p.Id); Start-Sleep -Seconds 4 }
Start-Sleep -Seconds 1
[W32.WinG]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.WinG]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Write-Host ("title="+$root.Current.Name)
Write-Host "=== direct label hits ==="
foreach($t in @("Enable Group Policy Editor (Windows Home Edition)","Group Policy Editor","gpedit_home")){
  $h = Find-Name $root $t
  Write-Host ($t+" hits="+$h.Count)
  foreach($x in $h){ try{ Write-Host ("  rect="+$x.Current.BoundingRectangle+" offscreen="+$x.Current.IsOffscreen+" enabled="+$x.Current.IsEnabled) }catch{} }
}
Write-Host "=== walking tree for Policy hits (depth<=8) ==="
Walk $root 0
Write-Host DONEG
