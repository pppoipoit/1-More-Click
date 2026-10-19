Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);' -Name WinG5 -Namespace W32
function Shot($path){
  $b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
  $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0,0,0,0,$b.Size)
  $g.Dispose(); $b.Save($path, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
  Write-Host ("shot: " + $path)
}
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
$p=$procs[0]; Write-Host ("reusing pid="+$p.Id)
[W32.WinG5]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG5]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.WinG5]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
# 1) read pipeline log (LogScroll pane carries the whole log text as Name)
$logPane = $root.FindFirst([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, "LogScroll")))
if($logPane){ $lt = $logPane.Current.Name; $lines = $lt -split "`n" | Where-Object { $_ -match "gpedit" }; Write-Host ("gpedit log lines: " + $lines.Count); foreach($l in $lines){ Write-Host ("LOG> " + $l.Trim()) } }
else { Write-Host "NO_LOGPANE" }
# 2) locate gpedit label + its row rect
$c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, "Enable Group Policy Editor (Windows Home Edition)")
$hits = $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
Write-Host ("label_hits=" + $hits.Count)
$lr = $hits[0].Current.BoundingRectangle
Write-Host ("label_rect=" + $lr)
# row = border around label; toggle sits at right edge of same y-band
$bandYmin = $lr.Y - 12; $bandYmax = $lr.Y + $lr.Height + 12
$btns = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)))
Write-Host ("buttons=" + $btns.Count)
$found=0
foreach($b in $btns){
  try{
    $r = $b.Current.BoundingRectangle
    if($r.Y -ge $bandYmin -and ($r.Y+$r.Height) -le $bandYmax -and $r.X -gt $lr.X + 300){
      $found++
      $en = $b.Current.IsEnabled
      Write-Host ("CAND-TOGGLE rect=" + $r + " EN=" + $en)
      try{
        $tp = $b.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
        Write-Host ("  TOGGLE_STATE=" + $tp.Current.ToggleState)
      }catch{ Write-Host ("  no-toggle-pattern") }
    }
  }catch{}
}
Write-Host ("toggles_in_band=" + $found)
# 3) hover mid-row for tooltip (row is right of label, left column)
$hx = $lr.X + 900; $hy = $lr.Y + $lr.Height/2
[Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]$hx, [int]$hy)
Start-Sleep -Seconds 4
$deskKids = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
foreach($t in $deskKids){ try{ if($t.Current.ControlType.ProgrammaticName -eq "ControlType.ToolTip"){ Write-Host ("TOOLTIP=[" + $t.Current.Name + "]") } }catch{} }
$tipsIn = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ToolTip)))
Write-Host ("tooltips_in_app=" + $tipsIn.Count)
foreach($t in $tipsIn){ try{ Write-Host ("  TIP=[" + $t.Current.Name + "]") }catch{} }
Shot "gpedit_state2.png"
Write-Host DONEG5
