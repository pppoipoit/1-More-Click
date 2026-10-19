Write-Host "=== EXE byte-pattern scan (UTF16LE aware) ==="
function Has-Pattern($file, $s){
  $b = [IO.File]::ReadAllBytes($file)
  $pat = New-Object byte[] ($s.Length*2)
  for($i=0;$i -lt $s.Length;$i++){ $pat[$i*2]=[byte][char]$s[$i]; $pat[$i*2+1]=0 }
  for($o=0;$o -le ($b.Length-$pat.Length);$o++){
    $ok=$true
    for($j=0;$j -lt $pat.Length;$j++){ if($b[$o+$j]-ne$pat[$j]){ $ok=$false; break } }
    if($ok){ return $true }
  }
  return $false
}
foreach($e in @("Portable\1MoreClick.exe","src\1MoreClick.App\obj\Release\net48\1MoreClick.exe")){
  Write-Host "$e"
  Write-Host "  msinfo32 = $((Has-Pattern $e 'msinfo32'))"
  Write-Host "  System Info = $((Has-Pattern $e 'System Info'))"
  Write-Host "  Advanced Firewall = $((Has-Pattern $e 'Advanced Firewall'))"
  Write-Host "  Task Manager = $((Has-Pattern $e 'Task Manager'))"
}
Write-Host "=== OUTPUT_READY timestamp ==="
Get-ChildItem "OUTPUT_READY\Portable\1MoreClick.exe" | ForEach-Object { Write-Host "$($_.Length) $($_.LastWriteTime)" }
Write-Host DONE3
