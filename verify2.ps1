Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e);' -Name Win3 -Namespace W32
function Find-Text($root, $text){
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)
}
function Shot($path){
  $b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
  $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0,0,0,0,$b.Size)
  $g.Dispose()
  $b.Save($path, [Drawing.Imaging.ImageFormat]::Png)
  $b.Dispose()
  Write-Host ("shot: " + $path)
}
Get-Process 1MoreClick -ErrorAction SilentlyContinue | Stop-Process -Force
Get-Process msinfo32 -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
$p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
Write-Host ("pid=" + $p.Id)
Start-Sleep -Seconds 4
[W32.Win3]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[W32.Win3]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Write-Host ("title=" + $root.Current.Name)
$names = @("Registry Edit","DirectX Diagnostic","System Config","Windows Version","System Services","Group Policy","Task Manager","Disk Management","System Properties","Device Manager","Resource Monitor","Event Viewer","Reliability Monitor","Advanced Firewall","Microsoft System Info")
$found = 0
foreach($n in $names){
  $h = Find-Text $root $n
  $c = $h.Count
  Write-Host ("card [" + $n + "] hits=" + $c)
  if($c -gt 0){ $found++ }
}
Write-Host ("CARDS_FOUND=" + $found + "/15")
$groot = Find-Text $root "i_am_groot"
if($groot.Count -gt 0){
  $r = $groot[0].Current.BoundingRectangle
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
  [W32.Win3]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32.Win3]::mouse_event(0x04,0,0,0,0)
  Write-Host "clicked i_am_groot"
}
Start-Sleep -Seconds 2
$root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
Shot "shot2_top.png"
[Windows.Forms.SendKeys]::SendWait("{END}")
Start-Sleep -Seconds 1
Shot "shot2_bottom.png"
$ms = Find-Text $root "Microsoft System Info"
Write-Host ("msinfo hits=" + $ms.Count)
foreach($m in $ms){ try{ Write-Host ("  rect=" + $m.Current.BoundingRectangle + " offscreen=" + $m.Current.IsOffscreen) } catch {} }
$vis = @($ms | Where-Object { try{ -not $_.Current.IsOffscreen } catch { $false } })
Write-Host ("visible msinfo=" + $vis.Count)
if($vis.Count -gt 0){
  $r = $vis[0].Current.BoundingRectangle
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
  [W32.Win3]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32.Win3]::mouse_event(0x04,0,0,0,0)
  Write-Host "clicked msinfo card"
  Start-Sleep -Seconds 1
  Shot "shot2_clicked.png"
  $run = Find-Text $root "Run Services"
  Write-Host ("run hits=" + $run.Count)
  if($run.Count -gt 0){
    try{ $run[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "run invoked" } catch { Write-Host ("run err: " + $_.Exception.Message) }
    Start-Sleep -Seconds 4
    Shot "shot2_run.png"
  }
}
$mi = Get-Process msinfo32 -ErrorAction SilentlyContinue
if($mi){ Write-Host ("MSINFO32_RUNNING pid=" + ($mi.Id -join ",")) } else { Write-Host "MSINFO32_NOT_FOUND" }
Write-Host DONEV2
