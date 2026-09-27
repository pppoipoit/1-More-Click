Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms

$ts = Get-Content 'tests\_verify_ts.txt' -Raw
$ts = $ts.Trim()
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
function FindByType($root, $ct){
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, $ct)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)
}
function FindTextLike($root, $sub){
  $res = @()
  foreach($t in (FindByType $root ([Windows.Automation.ControlType]::Text))){
    try{ if($t.Current.Name -like ("*"+$sub+"*")){ $res += $t } } catch{}
  }
  return ,$res
}
function FindBtnLike($root, $sub){
  $res = @()
  foreach($b in (FindByType $root ([Windows.Automation.ControlType]::Button))){
    try{ if($b.Current.Name -like ("*"+$sub+"*")){ $res += $b } } catch{}
  }
  return ,$res
}
function FindByAid($root, $aid){
  $res = @()
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $aid)
  foreach($e in $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)){ $res += $e }
  return ,$res
}
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);' -Name ClickUtilB -Namespace W32UtilB -PassThru | Out-Null
function ClickAtRect($r){
  $cx = [int]($r.X+$r.Width/2); $cy = [int]($r.Y+$r.Height/2)
  [W32UtilB.ClickUtilB]::SetCursorPos($cx,$cy) | Out-Null
  Start-Sleep -Milliseconds 250
  [W32UtilB.ClickUtilB]::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 150; [W32UtilB.ClickUtilB]::mouse_event(0x04,0,0,0,0)
  Start-Sleep -Milliseconds 250
}
function ElRect($el){ return $el.Current.BoundingRectangle }
function ElRC($el){ $r = ElRect $el; return ([int]$r.X).ToString()+","+([int]$r.Y).ToString()+","+([int]$r.Width).ToString()+","+([int]$r.Height).ToString() }

$pw = Get-Process 1MoreClick -ErrorAction SilentlyContinue
if(-not $pw){ Write-Host "FAIL_APP_NOT_RUNNING"; exit 1 }
$pw = $pw[0]
$root = [Windows.Automation.AutomationElement]::FromHandle($pw.MainWindowHandle)
$wr = $root.Current.BoundingRectangle
$winL = [int]$wr.X; $winT = [int]$wr.Y; $winW = [int]$wr.Width; $winR = $winL + $winW
Write-Host ("window=" + $winL + "," + $winT + "," + $winW)
$leftColW = $winW * 0.735

Write-Host "== SCREEN 2 (builder) =="
# NOTE: WPF strips "_" from Content (access-key) so UIA Name is createplist / RABBITRUN etc.
$c1 = FindBtnLike $root "createplist"
$c2 = FindBtnLike $root "exportplist"
$c3 = FindBtnLike $root "importplist"
Write-Host ("create=" + $c1.Count + " export=" + $c2.Count + " import=" + $c3.Count)
if($c1.Count -lt 1){ Write-Host "BUILDER_NOT_ACTIVE (screen1 still?)" }
foreach($b in $c1){ Write-Host ("  create r=" + (ElRC $b)) }
foreach($b in $c2){ Write-Host ("  export r=" + (ElRC $b)) }
foreach($b in $c3){ Write-Host ("  import r=" + (ElRC $b)) }

$title = FindTextLike $root "Auto_Pilot"
Write-Host ("titleHits=" + $title.Count)
foreach($t in $title){ Write-Host ("  title r=" + (ElRC $t) + " name=" + $t.Current.Name) }

$srcTxt = FindText $root "SOURCE"
$plTxt = FindText $root "PLIST"
Write-Host ("SOURCEhits=" + $srcTxt.Count + " PLISThits=" + $plTxt.Count)
foreach($t in $srcTxt){ Write-Host ("  SOURCE r=" + (ElRC $t)) }
foreach($t in $plTxt){ Write-Host ("  PLIST r=" + (ElRC $t)) }

$lists = FindByType $root ([Windows.Automation.ControlType]::List)
Write-Host ("listCount=" + $lists.Count)
foreach($l in $lists){ Write-Host ("  list r=" + (ElRC $l)) }
$trees = FindByType $root ([Windows.Automation.ControlType]::Tree)
Write-Host ("treeCount=" + $trees.Count)
foreach($t in $trees){ Write-Host ("  tree r=" + (ElRC $t)) }

# select a drive in the tree so breadcrumb + file list show content (mock-like)
$drive = $null
$items = FindByType $root ([Windows.Automation.ControlType]::TreeItem)
foreach($t in $items){ try{ if($t.Current.Name -like "*(*)*" -and $t.Current.Name -ne "This PC"){ $drive = $t; break } } catch{} }
if($drive){ Write-Host ("selecting drive: " + $drive.Current.Name); ClickAtRect (ElRect $drive); Start-Sleep -Seconds 2 }
else { Write-Host "no drive treeitem found" }

$bc = FindTextLike $root "This PC"
Write-Host ("breadcrumbHits=" + $bc.Count)
foreach($t in $bc){ Write-Host ("  bc r=" + (ElRC $t) + " name=" + $t.Current.Name) }

$add = FindBtnLike $root "ADD"
$rem = FindBtnLike $root "REMOVE"
$sav = FindBtnLike $root "SAVE"
$rab = FindBtnLike $root "RABBITRUN"
$sna = FindBtnLike $root "SNAILTURBO"
$exp2 = @()
foreach($b in (FindBtnLike $root "Export")){ try{ if($b.Current.Name -notlike "*plist*"){ $exp2 += $b } } catch{} }
Write-Host ("ADD=" + $add.Count + " REMOVE=" + $rem.Count + " SAVE=" + $sav.Count + " RABBIT=" + $rab.Count + " SNAIL=" + $sna.Count + " logExport=" + $exp2.Count)
foreach($b in $add){ Write-Host ("  ADD r=" + (ElRC $b)) }
foreach($b in $rem){ Write-Host ("  REMOVE r=" + (ElRC $b)) }
foreach($b in $sav){ Write-Host ("  SAVE r=" + (ElRC $b)) }
foreach($b in $rab){ Write-Host ("  RABBIT r=" + (ElRC $b)) }
foreach($b in $sna){ Write-Host ("  SNAIL r=" + (ElRC $b)) }

$hint = FindTextLike $root "SNAIL_TURBO"
$hintEntry = $null
foreach($t in $hint){ try{ if($t.Current.ControlType.ProgrammaticName -like "*Text*"){ $hintEntry = $t; break } } catch{} }
Write-Host ("hintTextHits=" + $hint.Count)
foreach($t in $hint){ Write-Host ("  hint r=" + (ElRC $t)) }

$fl = FindText $root "FOREGROUND LOG"
if($fl.Count -gt 0){ $r = ElRect $fl[0]; Write-Host ("fgLog r=" + $r.X + "," + $r.Y + "," + $r.Width + "," + $r.Height) }

Shot ("tests\ui_autopilot_builder_" + $ts + ".png")
Write-Host "SCRIPT_B_PART1_DONE"

# ── pixel checks on the builder screenshot (layout boundaries vs mock) ──
$bmp = [Drawing.Bitmap]::FromFile((Resolve-Path ("tests\ui_autopilot_builder_" + $ts + ".png")))
function AvgRegion($bmp, $x0, $y0, $w, $h){
  $sr=0; $sg=0; $sb=0; $n=0
  for($y=$y0; $y -lt ($y0+$h); $y+=6){ for($x=$x0; $x -lt ($x0+$w); $x+=6){
    if($x -ge 0 -and $y -ge 0 -and $x -lt $bmp.Width -and $y -lt $bmp.Height){
      $c = $bmp.GetPixel($x,$y); $sr+=[int]$c.R; $sg+=[int]$c.G; $sb+=[int]$c.B; $n++
    }
  }}
  if($n -eq 0){ return @(0,0,0) }
  return @([int]($sr/$n), [int]($sg/$n), [int]($sb/$n))
}
$divX = [int]($winL + $winW * 0.735)   # left/right column boundary
$la = AvgRegion $bmp ($divX-160) ($winT+180) 140 300   # left of divider (card area)
$ra = AvgRegion $bmp ($divX+20)  ($winT+180) 140 300   # right of divider (log area)
$delta = [math]::Abs($la[0]-$ra[0]) + [math]::Abs($la[1]-$ra[1]) + [math]::Abs($la[2]-$ra[2])
Write-Host ("PX_leftRGB=" + $la[0] + "," + $la[1] + "," + $la[2] + " rightRGB=" + $ra[0] + "," + $ra[1] + "," + $ra[2] + " delta=" + $delta)
Write-Host ("PX_split_visible=" + ($delta -ge 6))
# distinct-color count inside left content card (rendered UI, not blank)
$seen = @{}
for($y=($winT+150); $y -lt ($winT+650); $y+=8){ for($x=($winL+40); $x -lt $divX; $x+=8){
  if($x -ge 0 -and $y -ge 0 -and $x -lt $bmp.Width -and $y -lt $bmp.Height){
    $c = $bmp.GetPixel($x,$y)
    $k = ([int]($c.R/16)).ToString() + "," + ([int]($c.G/16)).ToString() + "," + ([int]($c.B/16)).ToString()
    $seen[$k] = 1
  }
}}
Write-Host ("PX_leftcard_distinctColors=" + $seen.Count + " rendered=" + ($seen.Count -gt 30))
$bmp.Dispose()


# ── Regression checks: cycle through other 4 tabs (by AutomationId, labels differ) ──
$tabsToTest = [ordered]@{ startup="TabStart"; utilities="TabUtil"; locations="TabLoc"; background_cfg="TabCfg" }
foreach($tname in $tabsToTest.Keys){
  $tFound = FindByAid $root $tabsToTest[$tname]
  if($tFound.Count -gt 0){
    ClickAtRect (ElRect $tFound[0])
    Start-Sleep -Milliseconds 900
    Shot ("tests\ui_regress_" + $tname + "_" + $ts + ".png")
    Write-Host ("regress_shot_" + $tname + "=OK")
  } else {
    Write-Host ("regress_shot_" + $tname + "=NOT_FOUND")
  }
}
# return to auto_pilot before teardown
$back = FindByAid $root "TabFg"
if($back.Count -gt 0){ ClickAtRect (ElRect $back[0]); Start-Sleep -Milliseconds 600 }

# ── teardown ──
Get-Process 1MoreClick -ErrorAction SilentlyContinue | Stop-Process -Force
Write-Host "app_stopped=True"
Write-Host "SCRIPT_B_ALL_DONE"

