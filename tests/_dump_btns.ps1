Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$pw = Get-Process 1MoreClick -ErrorAction SilentlyContinue
if(-not $pw){ Write-Host "NO_APP"; exit 1 }
$root = [Windows.Automation.AutomationElement]::FromHandle($pw[0].MainWindowHandle)
$cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
$i = 0
foreach($b in $root.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)){
  $i++
  try{
    $r = $b.Current.BoundingRectangle
    Write-Host ("B" + $i + " name=[" + $b.Current.Name + "] aid=[" + $b.Current.AutomationId + "] off=" + $b.Current.IsOffscreen + " r=" + [int]$r.X + "," + [int]$r.Y + "," + [int]$r.Width + "," + [int]$r.Height)
  } catch { Write-Host ("B" + $i + " ERR " + $_.Exception.Message) }
}
Write-Host ("TOTAL=" + $i)
Write-Host "DUMP_DONE"
