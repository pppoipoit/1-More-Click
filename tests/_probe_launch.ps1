Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -AssemblyName System.Drawing, System.Windows.Forms

function Find-Text($root, $text){
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, $text)
  return $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)
}

Write-Host "== ENV PROBE =="
$uac = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' -ErrorAction SilentlyContinue
Write-Host ("EnableLUA=" + $uac.EnableLUA + " ConsentPromptBehaviorAdmin=" + $uac.ConsentPromptBehaviorAdmin + " PromptOnSecureDesktop=" + $uac.PromptOnSecureDesktop)
$sb = [Windows.Forms.Screen]::PrimaryScreen.Bounds
Write-Host ("Screen=" + $sb.Width + "x" + $sb.Height)

$existing = Get-Process 1MoreClick -ErrorAction SilentlyContinue
$launched = $false
if($existing){
  $p = $existing[0]
  Write-Host ("Already running pid=" + $p.Id)
} else {
  $p = Start-Process -FilePath "Portable\1MoreClick.exe" -PassThru
  $launched = $true
  Write-Host ("Launched pid=" + $p.Id)
}

$root = $null
for($i=0;$i -lt 25;$i++){
  Start-Sleep -Seconds 1
  $cand = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
  if($cand -and $cand.MainWindowHandle -ne 0){
    $root = [Windows.Automation.AutomationElement]::FromHandle($cand.MainWindowHandle)
    break
  }
}
if(-not $root){
  Write-Host "PROBE_FAIL: window not found (possible UAC block)"
  $c = Get-Process consent -ErrorAction SilentlyContinue
  if($c){ Write-Host "consent.exe running => UAC prompt is waiting" }
  exit 1
}
Write-Host ("Window title=" + $root.Current.Name)
Write-Host ("Window rect=" + $root.Current.BoundingRectangle)

# click auto_pilot tab
$t = Find-Text $root "auto_pilot"
Write-Host ("auto_pilot hits=" + $t.Count)
if($t.Count -gt 0){
  $r = $t[0].Current.BoundingRectangle
  Write-Host ("tab rect=" + $r)
  [Windows.Forms.Cursor]::Position = New-Object Drawing.Point([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2))
  $mt = Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern void mouse_event(int f,int x,int y,int d,int e);' -Name MClickP -Namespace W32P -PassThru
  $mt::mouse_event(0x02,0,0,0,0); Start-Sleep -Milliseconds 120; $mt::mouse_event(0x04,0,0,0,0)
  Start-Sleep -Seconds 2
}

# screenshot full screen
$b = New-Object Drawing.Bitmap([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width, [Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
$g = [Drawing.Graphics]::FromImage($b)
$g.CopyFromScreen(0,0,0,0,$b.Size)
$g.Dispose()
$b.Save('tests\probe_autopilot.png', [Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
Write-Host "shot saved: tests\probe_autopilot.png"

# UIA dump of old autopilot page markers
$fh = Find-Text $root "FOREGROUND LOG"
if($fh.Count -gt 0){ Write-Host ("FOREGROUND LOG rect=" + $fh[0].Current.BoundingRectangle) }
$bw = Find-Text $root "Browse .txt / .md"
Write-Host ("browse hits=" + $bw.Count)
if($bw.Count -gt 0){ Write-Host ("browse rect=" + $bw[0].Current.BoundingRectangle) }
$sq = Find-Text $root "START FOREGROUND RUN"
Write-Host ("start hits=" + $sq.Count)
if($sq.Count -gt 0){ Write-Host ("start rect=" + $sq[0].Current.BoundingRectangle) }

if($launched){ Stop-Process -Id $p.Id -Force; Write-Host "stopped probe instance" } else { Write-Host "left existing instance running" }
Write-Host "PROBE_DONE"
