$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::UTF8)
$nm = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\scripts\applyactctr_newmethod.txt', [Text.Encoding]::UTF8)
$si = $c.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)')
if ($si -lt 0) { 'Method not found'; exit 1 }
$em = 'DebugActctrLog("--- ApplyActctrToggle END ---");'
$emi = $c.IndexOf($em, $si)
if ($emi -lt 0) { 'End marker not found'; exit 1 }
$bi = $c.IndexOf('}', $emi)
if ($bi -lt 0) { 'Closing brace not found'; exit 1 }
$ei = $bi + 1
'Found at ' + $si + ' to ' + $ei
$nc = $c.Substring(0, $si) + $nm + $c.Substring($ei)
[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $nc, [Text.Encoding]::UTF8)
'Replaced successfully!'