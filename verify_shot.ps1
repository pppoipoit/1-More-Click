Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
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
$procs = Get-Process 1MoreClick -ErrorAction SilentlyContinue
if(-not $procs){ Write-Host "app not running, launching..."; $p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru; Start-Sleep -Seconds 4 } else { $p = $procs[0]; Write-Host ("reusing pid=" + $p.Id) }
$root = $null
for($i=0;$i -lt 10;$i++){
  $cand = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
  if($cand -and $cand.MainWindowHandle -ne 0){ $root = [Windows.Automation.AutomationElement]::FromHandle($cand.MainWindowHandle); break }
  Start-Sleep -Seconds 1
}
Write-Host ("title=" + $root.Current.Name)
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);' -Name Win32FG -Namespace W32
[W32.Win32FG]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
$groot = Find-Text $root "i_am_groot"
Write-Host ("i_am_groot hits=" + $groot.Count)
if($groot.Count -gt 0){
  $r = $groot[0].Current.BoundingRectangle
  Write-Host ("tab rect: " + $r)
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
  $mt = Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e);' -Name MClick2 -Namespace Win32 -PassThru
  $mt::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; $mt::mouse_event(0x04,0,0,0,0)
}
Start-Sleep -Seconds 2
Shot "shot_top.png"
Write-Host "scroll down with wheel via SendKeys End..."
[Windows.Forms.SendKeys]::SendWait("{END}")
Start-Sleep -Seconds 1
Shot "shot_bottom.png"
Write-Host "scrollbar elements:"
$bars = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ScrollBar)))
Write-Host ("scrollbars=" + $bars.Count)
foreach($b in $bars){ try{ $r=$b.Current.BoundingRectangle; Write-Host ("  rect=" + $r + " offscreen=" + $b.Current.IsOffscreen) } catch {} }
$ms = Find-Text $root "Microsoft System Info"
Write-Host ("msinfo_card_hits=" + $ms.Count)
foreach($m in $ms){ try{ Write-Host ("  card rect=" + $m.Current.BoundingRectangle + " offscreen=" + $m.Current.IsOffscreen) } catch {} }
if($ms.Count -gt 0){
  $vis = $ms | Where-Object { try{ -not $_.Current.IsOffscreen } catch { $false } }
  Write-Host ("visible msinfo cards=" + @($vis).Count)
  if(@($vis).Count -gt 0){
    $r = $vis[0].Current.BoundingRectangle
    [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
    $mt::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; $mt::mouse_event(0x04,0,0,0,0)
    Write-Host "clicked msinfo card"
    Start-Sleep -Seconds 1
    Shot "shot_clicked.png"
  }
}
$run = Find-Text $root "Run Services"
Write-Host ("run_hits=" + $run.Count)
if($run.Count -gt 0){
  try{ $run[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "run invoked" } catch { Write-Host ("run invoke err: " + $_.Exception.Message) }
  Start-Sleep -Seconds 4
  Shot "shot_run.png"
}
$mi = Get-Process msinfo32 -ErrorAction SilentlyContinue
if($mi){ Write-Host ("MSINFO32_RUNNING pid=" + ($mi | Select-Object -ExpandProperty Id)) } else { Write-Host "MSINFO32_NOT_FOUND" }
Write-Host SHOT_DONE
