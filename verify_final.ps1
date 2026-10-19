Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);' -Name WinG6 -Namespace W32
function Shot($path){
  $b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
  $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0,0,0,0,$b.Size)
  $g.Dispose(); $b.Save($path, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
  Write-Host ("shot: " + $path)
}
function Find-Auto($root, $id){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
  return $root.FindFirst([Windows.Automation.TreeScope]::Descendants, $c)
}
Get-Process 1MoreClick,msinfo32 -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
$p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
Write-Host ("pid=" + $p.Id)
Start-Sleep -Seconds 6
[W32.WinG6]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.WinG6]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.WinG6]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Write-Host ("title=" + $root.Current.Name)

# ===== PART 1: Tab 4 gpedit =====
$tab = Find-Auto $root "TabCfg"
if($tab){ try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabCfg selected" }catch{} }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$radios = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::RadioButton)))
foreach($r in $radios){ try{ if($r.Current.Name -match "System Settings"){ $r.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "System Settings selected" } }catch{} }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$logPane = $root.FindFirst([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, "LogScroll")))
if($logPane){ ($logPane.Current.Name -split "`n") | Where-Object { $_ -match "gpedit" } | ForEach-Object { Write-Host ("LOG> " + $_.Trim()) } }

$c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, "Enable Group Policy Editor (Windows Home Edition)")
$hits = $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
Write-Host ("GPEDIT_LABEL_HITS=" + $hits.Count)
if($hits.Count -gt 0){
  $lr = $hits[0].Current.BoundingRectangle
  $bandYmin = $lr.Y - 12; $bandYmax = $lr.Y + $lr.Height + 12
  $btns = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)))
  foreach($b in $btns){
    try{
      $r = $b.Current.BoundingRectangle
      if($r.Y -ge $bandYmin -and ($r.Y+$r.Height) -le $bandYmax -and $r.X -gt $lr.X + 300){
        $tp = $b.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
        Write-Host ("GPEDIT_TOGGLE rect=" + $r + " EN=" + $b.Current.IsEnabled + " STATE=" + $tp.Current.ToggleState)
      }
    }catch{}
  }
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($lr.X + 900), [int]($lr.Y + $lr.Height/2))
  Start-Sleep -Seconds 4
  $deskKids = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
  foreach($t in $deskKids){ try{ if($t.Current.ControlType.ProgrammaticName -eq "ControlType.ToolTip"){ Write-Host ("GPEDIT_TOOLTIP=[" + $t.Current.Name + "]") } }catch{} }
  Shot "final_gpedit.png"
}
[Windows.Forms.Cursor]::Position = New-Object Drawing.Point(10, 700); Start-Sleep -Milliseconds 500

# ===== PART 2: Tab 2 (i_am_groot) 15 cards + msinfo32 =====
$tab = Find-Auto $root "TabUtil"
if($tab){ try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabUtil selected" }catch{} }
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$names = @("Registry Edit","DirectX Diagnostic","System Config","Windows Version","System Services","Group Policy","Task Manager","Disk Management","System Properties","Device Manager","Resource Monitor","Event Viewer","Reliability Monitor","Advanced Firewall","Microsoft System Info")
$seen = @{}
[Windows.Forms.SendKeys]::SendWait("{HOME}"); Start-Sleep -Milliseconds 600
foreach($n in $names){ $h = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $n))); if($h.Count -gt 0){ $seen[$n]=1 } }
[Windows.Forms.SendKeys]::SendWait("{END}"); Start-Sleep -Milliseconds 900
foreach($n in $names){ if(-not $seen.ContainsKey($n)){ $h = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $n))); if($h.Count -gt 0){ $seen[$n]=1 } } }
Write-Host ("CARDS_FOUND=" + $seen.Count + "/15")
foreach($n in $names){ if(-not $seen.ContainsKey($n)){ Write-Host ("[MISS] " + $n) } }
$bars = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ScrollBar)))
Write-Host ("SCROLLBARS=" + $bars.Count)
$ms = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, "Microsoft System Info")))
if($ms.Count -gt 0){
  $mr = $ms[0].Current.BoundingRectangle
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($mr.X+$mr.Width/2), [int]($mr.Y+$mr.Height/2))
  [W32.WinG6]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32.WinG6]::mouse_event(0x04,0,0,0,0)
  Write-Host "clicked Microsoft System Info"
  Start-Sleep -Milliseconds 800
  $btn = Find-Auto $root "ExecuteBtn"
  if($btn){ try{ $btn.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "ExecuteBtn invoked" }catch{ Write-Host ("exec err "+$_.Exception.Message) } }
  Start-Sleep -Seconds 5
  $mi = Get-Process msinfo32 -ErrorAction SilentlyContinue
  if($mi){ Write-Host ("MSINFO32_RUNNING pid=" + ($mi.Id -join ",")) } else { Write-Host "MSINFO32_NOT_FOUND" }
}
Shot "final_groot.png"
Write-Host DONEFINAL
