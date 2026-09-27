Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
$ts = Get-Date -Format 'yyyyMMdd_HHmmss'
Set-Content -Path 'tests\_verify_ts.txt' -Value $ts
Write-Host ("TS=" + $ts)
function Shot($path){
  $b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
  $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0,0,0,0,$b.Size)
  $g.Dispose()
  $b.Save($path, [Drawing.Imaging.ImageFormat]::Png)
  $b.Dispose()
  Write-Host ("shot: " + $path)
}
function FindText($root, $text){
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)
}
function FindAllBtns($root){
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)
}
function FindBtnLike($root, $sub){
  $res = @()
  foreach($b in (FindAllBtns $root)){
    try{ if($b.Current.Name -like ("*"+$sub+"*")){ $res += $b } } catch{}
  }
  return ,$res
}
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);' -Name ClickUtilA -Namespace W32UtilA -PassThru | Out-Null
function ClickAtRect($r){
  $cx = [int]($r.X+$r.Width/2); $cy = [int]($r.Y+$r.Height/2)
  [W32UtilA.ClickUtilA]::SetCursorPos($cx,$cy) | Out-Null
  Start-Sleep -Milliseconds 250
  [W32UtilA.ClickUtilA]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32UtilA.ClickUtilA]::mouse_event(0x04,0,0,0,0)
  Start-Sleep -Milliseconds 250
}
function ElRect($el){ return $el.Current.BoundingRectangle }

Get-Process 1MoreClick -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
$p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
Write-Host ("pid=" + $p.Id)
$root = $null
for($i=0;$i -lt 15;$i++){
  Start-Sleep -Seconds 1
  $c = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
  if($c -and $c.MainWindowHandle -ne 0){ $root = [Windows.Automation.AutomationElement]::FromHandle($c.MainWindowHandle); break }
}
if(-not $root){ Write-Host "FAIL_NO_WINDOW"; exit 1 }
$wr = $root.Current.BoundingRectangle
Write-Host ("window=" + $wr)
Write-Host ("title=" + $root.Current.Name)
[W32UtilA.ClickUtilA]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Milliseconds 800
Shot ("tests\ui_startup_" + $ts + ".png")

# click auto_pilot tab (parent RadioButton, not inner Text)
$tab = FindText $root "auto_pilot"
Write-Host ("tabHits=" + $tab.Count)
if($tab.Count -gt 0){
  $w = [Windows.Automation.TreeWalker]::ControlViewWalker
  $par = $w.GetParent($tab[0])
  ClickAtRect (ElRect $par)
  Start-Sleep -Seconds 2
}

Write-Host "== SCREEN 1 (empty state) =="
$winL = [int]$wr.X; $winW = [int]$wr.Width
$leftColW = $winW * 0.735
$browse = FindBtnLike $root "Browse"
Write-Host ("S1_browseBtns=" + $browse.Count)
foreach($b in $browse){ $r = ElRect $b; Write-Host ("  browse r=" + $r.X + "," + $r.Y + "," + $r.Width + "," + $r.Height) }
$starts = FindBtnLike $root "START FOREGROUND RUN"
Write-Host ("S1_startBtns=" + $starts.Count)
foreach($b in $starts){ $r = ElRect $b; Write-Host ("  start r=" + $r.X + "," + $r.Y + "," + $r.Width + "," + $r.Height) }
$create1 = FindBtnLike $root "createplist"
Write-Host ("S1_createPlistBtns=" + $create1.Count)
$fg1 = FindText $root "FOREGROUND LOG"
Write-Host ("S1_fgLogHits=" + $fg1.Count)
if($fg1.Count -gt 0){ $r = ElRect $fg1[0]; Write-Host ("  fgLog r=" + $r.X + "," + $r.Y + "," + $r.Width + "," + $r.Height) }
if($browse.Count -ge 1){
  $br = ElRect $browse[0]
  Write-Host ("CHECK_S1_browse_rightside=" + (([int]$br.X) -gt ($winL + $leftColW*0.5)) + " insideLeftCol=" + (([int]($br.X + $br.Width)) -lt ($winL + $leftColW + 10)))
}
if($starts.Count -ge 1){
  $sr = ElRect $starts[0]
  Write-Host ("CHECK_S1_start_wide=" + ([int]$sr.Width -ge 600) + " w=" + [int]$sr.Width + " refLeftColW=" + [int]$leftColW)
}
Write-Host ("CHECK_S1_single_browse=" + ($browse.Count -eq 1) + " single_start=" + ($starts.Count -eq 1) + " noCreateBtn=" + ($create1.Count -eq 0))
Shot ("tests\ui_autopilot_empty_" + $ts + ".png")

# ── open Browse dialog and load the test list ──
if($browse.Count -lt 1){ Write-Host "FAIL_noBrowseBtn" }
else {
  [W32UtilA.ClickUtilA]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
  Start-Sleep -Milliseconds 500
  ClickAtRect (ElRect $browse[0])
  $dlgWin = $null
  for($k=0;$k -lt 6;$k++){
    Start-Sleep -Milliseconds 500
    $root = [Windows.Automation.AutomationElement]::FromHandle((Get-Process -Id $p.Id).MainWindowHandle)
    $kids = $root.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
    foreach($kk in $kids){ try{ if($kk.Current.ControlType.ProgrammaticName -like "*Window*"){ $dlgWin = $kk; break } } catch{} }
    if($dlgWin){ break }
  }
  Write-Host ("dlgFound=" + ($dlgWin -ne $null))
  if($dlgWin){ try{ Write-Host ("dlgName=[" + $dlgWin.Current.Name + "]") } catch{} }
  $path = "E:\Project\1 More Click\1 More Click v0.5\tests\autopilot_test_list.txt"
  if($dlgWin){
    [Windows.Forms.SendKeys]::SendWait("%n")
    Start-Sleep -Milliseconds 300
    [Windows.Forms.SendKeys]::SendWait($path)
    Start-Sleep -Milliseconds 500
    Shot ("tests\ui_dialog_pathset_" + $ts + ".png")
    [Windows.Forms.SendKeys]::SendWait("{ENTER}")
  } else {
    Write-Host "FAIL_DIALOG"
  }
  Start-Sleep -Seconds 3
  $root2 = [Windows.Automation.AutomationElement]::FromHandle((Get-Process -Id $p.Id).MainWindowHandle)
  $cp = FindBtnLike $root2 "createplist"
  Write-Host ("afterLoad_createPlistBtns=" + $cp.Count)
  Shot ("tests\ui_autopilot_loaded_" + $ts + ".png")
}
Write-Host "SCRIPT_A_DONE"



