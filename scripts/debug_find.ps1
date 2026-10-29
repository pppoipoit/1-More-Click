$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$i = $c.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)')
Write-Host 'Index: ' + $i

$endMarker = 'DebugActctrLog("--- ApplyActctrToggle END ---");'
$endMarkerIdx = $c.IndexOf($endMarker, $i)
Write-Host 'End marker index: ' + $endMarkerIdx

if ($endMarkerIdx -ge 0) {
    $braceIdx = $c.IndexOf('}', $endMarkerIdx)
    Write-Host 'Closing brace index: ' + $braceIdx
    $endIdx = $braceIdx + 1
    Write-Host 'End index: ' + $endIdx
    $methodLen = $endIdx - $i
    Write-Host 'Method length: ' + $methodLen
    $method = $c.Substring($i, $methodLen)
    Write-Host 'First 200 chars of method:'
    Write-Host $method.Substring(0, [Math]::Min(200, $method.Length))
}