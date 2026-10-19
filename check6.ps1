Write-Host "dump styles"
$raw = [IO.File]::ReadAllBytes("src\1MoreClick.App\Resources\Styles.xaml")
Write-Host ("bytes=" + $raw.Length + " b0=" + $raw[0] + " b1=" + $raw[1])
$t = [IO.File]::ReadAllText("src\1MoreClick.App\Resources\Styles.xaml")
$lines = $t -split "`n"
Write-Host ("lines=" + $lines.Count)
$out = New-Object System.Collections.Generic.List[string]
for($i=0;$i -lt $lines.Count;$i++){
  $l = $lines[$i]
  if($l -match "CustomScrollBar|CustomScrollViewer|TerminalBox|ComputedVertical|Opacity|IsMouseOver|IsDragging|Thumb|PART_Track|ScrollBar"){
    $x = ($i+1).ToString() + " : " + $l.Trim()
    if($x.Length -gt 220){ $x = $x.Substring(0,220) }
    $out.Add($x)
  }
}
[IO.File]::WriteAllLines("styles_spec.txt", $out, [Text.Encoding]::UTF8)
Write-Host ("wrote " + $out.Count)
