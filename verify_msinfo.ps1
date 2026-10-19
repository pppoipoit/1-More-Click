Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
function Find-Text($root, $text){
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)
}
function Count-Cards($root){
  $cards = 0
  try{
    $all = $root.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)
    foreach($e in $all){
      try{
        $n = $e.Current.Name
        if($n -match "\.msc$|\.exe$|\.cpl$|perfmon"){ $cards++ }
      } catch {}
    }
  } catch { Write-Host "count err: $_" }
  return $cards
}
Write-Host "launching Portable exe..."
$p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
Write-Host ("pid=" + $p.Id)
Start-Sleep -Seconds 4
$root = $null
for($i=0;$i -lt 10;$i++){
  $cand = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
  if($cand -and $cand.MainWindowHandle -ne 0){
    $root = [Windows.Automation.AutomationElement]::FromHandle($cand.MainWindowHandle)
    break
  }
  Start-Sleep -Seconds 1
}
if(-not $root){ Write-Host "NO_MAIN_WINDOW"; exit 1 }
Write-Host ("title=" + $root.Current.Name)
Write-Host "clicking i_am_groot tab..."
$groot = Find-Text $root "i_am_groot"
Write-Host ("i_am_groot hits=" + $groot.Count)
if($groot.Count -gt 0){
  try{
    $pat = $groot[0].GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
    $pat.Select()
  } catch { Write-Host "select err: $_" }
}
Start-Sleep -Seconds 2
$c0 = Count-Cards $root
Write-Host ("cards_before_scroll=" + $c0)
Write-Host "trying PageDown x6 on Utilities list..."
for($k=0;$k -lt 6;$k++){
  [System.Windows.Forms.SendKeys]::SendWait("{PGDN}")
  Start-Sleep -Milliseconds 500
}
Start-Sleep -Seconds 1
$c1 = Count-Cards $root
Write-Host ("cards_after_scroll=" + $c1)
$ms = Find-Text $root "Microsoft System Info"
Write-Host ("msinfo_card_hits=" + $ms.Count)
if($ms.Count -gt 0){
  Write-Host "clicking Microsoft System Info card..."
  try{
    $ip = $ms[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)
    $ip.Invoke()
  } catch {
    Write-Host "invoke failed, trying mouse click via bounding rect"
    $r = $ms[0].Current.BoundingRectangle
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
    $sig = '[DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e);'
    $mt = Add-Type -MemberDefinition $sig -Name MClick -Namespace Win32 -PassThru
    $mt::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 100; $mt::mouse_event(0x04,0,0,0,0)
  }
  Start-Sleep -Seconds 2
}
Write-Host "looking for Run button..."
$run = Find-Text $root "Run Services"
Write-Host ("run_hits=" + $run.Count)
if($run.Count -gt 0){
  try{ $run[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "run invoked" } catch { Write-Host "run invoke err: $_" }
  Start-Sleep -Seconds 3
}
$mi = Get-Process msinfo32 -ErrorAction SilentlyContinue
if($mi){ Write-Host ("MSINFO32_RUNNING pid=" + $mi.Id) } else { Write-Host "MSINFO32_NOT_FOUND" }
Write-Host "scrollbar scan: listing VerticalScrollBar elements..."
try{
  $bars = $root.FindAll([Windows.Automation.TreeScope]::Descendants, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ScrollBar)))
  Write-Host ("scrollbars=" + $bars.Count)
  foreach($b in $bars){ try{ Write-Host ("  bar: " + $b.Current.ControlType.ProgrammaticName + " offscreen=" + $b.Current.IsOffscreen) } catch {} }
} catch { Write-Host "bar scan err: $_" }
Write-Host VERIFY_DONE
