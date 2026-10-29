$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$i = $c.IndexOf('IsActctrItem')
Write-Host 'Index: ' + $i
if($i -ge 0) {
    # Find the line
    $lineStart = $c.LastIndexOf("\n", $i) + 1
    $lineEnd = $c.IndexOf("\n", $i)
    if($lineEnd -lt 0) { $lineEnd = $c.Length }
    Write-Host $c.Substring($lineStart, $lineEnd - $lineStart)
}