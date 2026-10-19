Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);' -Name WinG3 -Namespace W32
function Find-Auto($root, $id){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
  return $root.FindFirst([Windows.Automation.TreeScope]::Descendants, $c)
}
function Shot($path){
  $b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
  $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0,0,0,0,$b.Size)
  $g.Dispose(); $b.Save($path, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
  Write-Host ("shot: " + $path)
}
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
$p=$procs[0]; Write-Host ("reusing pid="+$p.Id)
[W32.WinG3]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG3]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.WinG3]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$tab = Find-Auto $root "TabCfg"
if($tab){ try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabCfg selected" }catch{} }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$all = $root.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)
Write-Host ("total descendants="+$all.Count)
$rows=@()
foreach($e in $all){
  try{
    $ct=$e.Current.ControlType.ProgrammaticName
    $n=$e.Current.Name
    if($ct -eq "ControlType.CheckBox" -or $ct -eq "ControlType.Custom"){
      $rows+=$e
      try{ Write-Host ("ROW CT="+$ct+" EN="+$e.Current.IsEnabled+" OFF="+$e.Current.IsOffscreen+" NAME=["+$n+"] AID="+$e.Current.AutomationId+" rect="+$e.Current.BoundingRectangle) }catch{}
    }
  }catch{}
}
Write-Host ("row-ish="+$rows.Count)
Shot "g_top.png"
[Windows.Forms.SendKeys]::SendWait("{END}"); Start-Sleep -Milliseconds 800
Shot "g_bottom.png"
[Windows.Forms.SendKeys]::SendWait("{HOME}"); Start-Sleep -Milliseconds 500
Write-Host DONEG3
