$out = "check_out.txt"
"" | Out-File $out
function W($s){ $s | Out-File $out -Append; Write-Host $s }
W("=== A: UtilityItem count ===")
$t = [IO.File]::ReadAllText("src\1MoreClick.App\Models\UtilityItem.cs")
$c = ([regex]::Matches($t, "new UtilityItem")).Count
W("new UtilityItem count = $c")
W("has msinfo32 = $($t.Contains('msinfo32'))")
W("")
W("=== B: UtilitiesTab ScrollViewer lines ===")
$u = [IO.File]::ReadAllText("src\1MoreClick.App\Views\UtilitiesTab.xaml")
foreach($l in ($u -split "`r`n")){
  if($l -match "ScrollViewer|ScrollBar|ItemsControl|UniformGrid"){ W($l.Trim()) }
}
W("")
W("=== C: BackgroundCfgTab ScrollViewer lines ===")
$b = [IO.File]::ReadAllText("src\1MoreClick.App\Views\BackgroundCfgTab.xaml")
foreach($l in ($b -split "`r`n")){
  if($l -match "ScrollViewer|ScrollBar"){ W($l.Trim()) }
}
W("")
W("=== D: Styles.xaml scrollbar spec ===")
$s = [IO.File]::ReadAllText("src\1MoreClick.App\Resources\Styles.xaml")
foreach($kw in @("CustomScrollBar","CustomScrollViewer","TerminalBox","ComputedVerticalScrollBarVisibility","IsMouseOver")){
  $n=0
  foreach($l in ($s -split "`r`n")){
    if($l.Contains($kw)){ if($n -lt 14){ W("[$kw] "+$l.Trim()) }; $n++ }
  }
  W("--- $kw total lines: $n")
}
W("Opacity lines:")
foreach($l in ($s -split "`r`n")){ if($l.Contains("Opacity")){ W($l.Trim()) } }
W("")
W("=== E: exe checks ===")
foreach($e in @("Portable\1MoreClick.exe","src\1MoreClick.App\obj\Release\net48\1MoreClick.exe")){
  if(Test-Path $e){
    $f = Get-Item $e
    W("$e size=$($f.Length) mtime=$($f.LastWriteTime)")
    $bytes = [IO.File]::ReadAllBytes($e)
    $uni = [Text.Encoding]::Unicode.GetString($bytes)
    $lat = [Text.Encoding]::GetEncoding(1252).GetString($bytes)
    W("  unicode msinfo32 = $($uni.Contains('msinfo32')) ; sysinfo = $($uni.Contains('Microsoft System Info'))")
    W("  latin1 msinfo32 = $($lat.Contains('msinfo32')) ; sysinfo = $($lat.Contains('Microsoft System Info'))")
  } else { W("$e MISSING") }
}
W("")
W("=== F: elevation ===")
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
W("IsAdministrator = $admin")
W("DONE")
