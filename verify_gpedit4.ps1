Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);' -Name WinG4 -Namespace W32
function Shot($path){
  $b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
  $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0,0,0,0,$b.Size)
  $g.Dispose(); $b.Save($path, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
  Write-Host ("shot: " + $path)
}
Get-Process 1MoreClick,msinfo32 -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
$p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
Write-Host ("pid=" + $p.Id)
Start-Sleep -Seconds 5
[W32.WinG4]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG4]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.WinG4]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Write-Host ("title=" + $root.Current.Name)
# select TabCfg
$tab = $root.FindFirst([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, "TabCfg")))
if($tab){ try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabCfg selected" }catch{ Write-Host ("sel err "+$_.Exception.Message) } }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
# click System Settings category radio
$all = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::RadioButton)))
Write-Host ("radios=" + $all.Count)
foreach($r in $all){
  try{
    $n = $r.Current.Name
    Write-Host ("  radio=[" + $n + "]")
    if($n -match "System Settings"){
      $r.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
      Write-Host "  -> System Settings selected"
    }
  }catch{}
}
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
# find the new gpedit label
$c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, "Enable Group Policy Editor (Windows Home Edition)")
$hits = $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
Write-Host ("gpedit_label_hits=" + $hits.Count)
if($hits.Count -gt 0){
  $lbl = $hits[0]
  Write-Host ("  label rect=" + $lbl.Current.BoundingRectangle + " off=" + $lbl.Current.IsOffscreen)
  # walk up to the row container
  $walker = [Windows.Automation.TreeWalker]::ControlViewWalker
  $row = $lbl
  for($i=0; $i -lt 8; $i++){
    $row = $walker.GetParent($row)
    if($row -eq $null -or $row.Equals([Windows.Automation.AutomationElement]::RootElement)){ break }
    Write-Host ("  up["+$i+"] CT=" + $row.Current.ControlType.ProgrammaticName + " EN=" + $row.Current.IsEnabled + " AID=" + $row.Current.AutomationId)
  }
  # row element: find toggle inside it
  $togs = $row.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)))
  foreach($t in $togs){ try{ Write-Host ("  row-btn EN=" + $t.Current.IsEnabled) }catch{} }
  Write-Host ("ROW_ENABLED=" + $row.Current.IsEnabled)
  # hover to trigger tooltip
  $r2 = $lbl.Current.BoundingRectangle
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r2.X+$r2.Width/2), [int]($r2.Y+$r2.Height/2))
  Start-Sleep -Milliseconds 300
  [W32.WinG4]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 100; [W32.WinG4]::mouse_event(0x04,0,0,0,0)
  Start-Sleep -Seconds 3
  $tips = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ToolTip)))
  Write-Host ("tooltips=" + $tips.Count)
  foreach($t in $tips){ try{ Write-Host ("  TOOLTIP=[" + $t.Current.Name + "]") }catch{} }
  $tipsD = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
  foreach($t in $tipsD){ try{ if($t.Current.ControlType.ProgrammaticName -eq "ControlType.ToolTip"){ Write-Host ("  DESKTOP-TOOLTIP=[" + $t.Current.Name + "]") } }catch{} }
}
Shot "gpedit_state.png"
# also capture the LOAD log line from startup log
Get-Content Portable\startup_os.log -Tail 5 -ErrorAction SilentlyContinue
Write-Host DONEG4
