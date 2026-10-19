Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h); [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int hh,int f);' -Name Win4 -Namespace W32
function Find-Name($root, $text){
  $c = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $c)
}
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
Write-Host "minimizing Qwen/obstructors..."
foreach($pr in (Get-Process | Where-Object { $_.MainWindowTitle -match "Qwen|Chrome|Edge" })){
  try{ [W32.Win4]::ShowWindow($pr.MainWindowHandle, 6) | Out-Null; Write-Host ("min: " + $pr.ProcessName + " " + $pr.MainWindowTitle) } catch {}
}
Get-Process 1MoreClick -ErrorAction SilentlyContinue | Stop-Process -Force
Get-Process msinfo32 -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
$p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
Write-Host ("pid=" + $p.Id)
Start-Sleep -Seconds 4
[W32.Win4]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.Win4]::BringWindowToTop($p.MainWindowHandle) | Out-Null
[W32.Win4]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Write-Host ("title=" + $root.Current.Name)
$tab = Find-Auto $root "TabUtil"
if($tab){ Write-Host "found TabUtil by AutomationId"; try{ $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Write-Host "TabUtil selected" } catch { Write-Host ("sel err: "+$_.Exception.Message) } }
else {
  $g = Find-Name $root "i_am_groot"
  Write-Host ("i_am_groot name hits=" + $g.Count)
  if($g.Count -gt 0){
    $r = $g[0].Current.BoundingRectangle
    [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
    [W32.Win4]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32.Win4]::mouse_event(0x04,0,0,0,0)
  }
}
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$names = @("Registry Edit","DirectX Diagnostic","System Config","Windows Version","System Services","Group Policy","Task Manager","Disk Management","System Properties","Device Manager","Resource Monitor","Event Viewer","Reliability Monitor","Advanced Firewall","Microsoft System Info")
$seen = @{}
Shot "v_top.png"
[Windows.Forms.SendKeys]::SendWait("{HOME}"); Start-Sleep -Milliseconds 600
foreach($n in $names){ if((Find-Name $root $n).Count -gt 0){ $seen[$n]=1 } }
[Windows.Forms.SendKeys]::SendWait("{END}"); Start-Sleep -Milliseconds 800
Shot "v_bottom.png"
foreach($n in $names){ if((Find-Name $root $n).Count -gt 0){ $seen[$n]=1 } }
Write-Host ("UNION_CARDS_FOUND=" + $seen.Count + "/15")
foreach($n in $names){ if($seen.ContainsKey($n)){ Write-Host ("[OK] " + $n) } else { Write-Host ("[MISS] " + $n) } }
$bars = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ScrollBar)))
Write-Host ("scrollbars=" + $bars.Count)
foreach($b in $bars){ try{ Write-Host ("  rect=" + $b.Current.BoundingRectangle + " offscreen=" + $b.Current.IsOffscreen) } catch {} }
$ms = Find-Name $root "Microsoft System Info"
Write-Host ("msinfo hits=" + $ms.Count)
$vis = @($ms | Where-Object { try{ -not $_.Current.IsOffscreen } catch { $false } })
Write-Host ("visible msinfo=" + $vis.Count)
if($vis.Count -gt 0){
  $r = $vis[0].Current.BoundingRectangle
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
  [W32.Win4]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32.Win4]::mouse_event(0x04,0,0,0,0)
  Write-Host "clicked msinfo card"
  Start-Sleep -Seconds 1
  Shot "v_clicked.png"
  $run = Find-Name $root "Run Services"
  Write-Host ("run hits=" + $run.Count)
  $btn = Find-Auto $root "ExecuteBtn"
  if($btn){ Write-Host "found ExecuteBtn"; try{ $btn.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "ExecuteBtn invoked" } catch { Write-Host ("exec err: "+$_.Exception.Message) } }
  elseif($run.Count -gt 0){ try{ $run[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "run invoked" } catch { Write-Host ("run err: "+$_.Exception.Message) } }
  Start-Sleep -Seconds 4
  Shot "v_run.png"
}
$mi = Get-Process msinfo32 -ErrorAction SilentlyContinue
if($mi){ Write-Host ("MSINFO32_RUNNING pid=" + ($mi.Id -join ",")) } else { Write-Host "MSINFO32_NOT_FOUND" }
Write-Host DONEV3
