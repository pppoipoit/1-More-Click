Write-Host "=== B2 full ==="
$u = [IO.File]::ReadAllText("src\1MoreClick.App\Views\UtilitiesTab.xaml")
$i = 0
foreach($l in ($u -split "`r`n")){ $i++; if($l -match "ScrollViewer|ScrollBar|ItemsControl|UniformGrid|VerticalScroll"){ Write-Host "$i : $($l.Trim())" } }
Write-Host "=== C2 full ==="
$b = [IO.File]::ReadAllText("src\1MoreClick.App\Views\BackgroundCfgTab.xaml")
$i = 0
foreach($l in ($b -split "`r`n")){ $i++; if($l -match "ScrollViewer|ScrollBar"){ Write-Host "$i : $($l.Trim())" } }
Write-Host "=== D2 custom scrollbar spec ==="
$s = [IO.File]::ReadAllText("src\1MoreClick.App\Resources\Styles.xaml")
$i = 0
foreach($l in ($s -split "`r`n")){
  $i++
  if($l -match "x:Key=.CustomScrollBar|TargetType=.ScrollBar|CustomScrollViewer|ComputedVertical|Opacity|IsMouseOver|IsDragging|Visibility"){
    $t = $l.Trim()
    if($t.Length -gt 200){ $t = $t.Substring(0,200) }
    Write-Host "$i : $t"
  }
}
Write-Host "=== G exe string scan (utf8/ascii raw) ==="
foreach($e in @("Portable\1MoreClick.exe","src\1MoreClick.App\obj\Release\net48\1MoreClick.exe")){
  $bytes = [IO.File]::ReadAllBytes($e)
  $raw = [Text.Encoding]::UTF8.GetString($bytes)
  $m1 = $raw.Contains("msinfo32"); $m2 = $raw.Contains("System Info"); $m3 = $raw.Contains("Advanced Firewall"); $m4 = $raw.Contains("Reliability")
  Write-Host "$e utf8: msinfo32=$m1 sysinfo=$m2 advfw=$m3 reliab=$m4"
  $asc = ""
  foreach($by in $bytes){ if($by -ge 32 -and $by -le 126){ $asc += [char]$by } elseif($by -eq 10 -or $by -eq 13){ $asc += "`n" } }
  Write-Host "  ascii-fold: msinfo32=$($asc.Contains('msinfo32')) advfw=$($asc.Contains('Advanced Firewall')) reliab=$($asc.Contains('Reliability'))"
}
Write-Host "=== H baml sizes ==="
Get-ChildItem "src\1MoreClick.App\obj\Release\net48\Views" -Filter *.baml | ForEach-Object { Write-Host "$($_.Name) $($_.Length)" }
Write-Host DONE2
