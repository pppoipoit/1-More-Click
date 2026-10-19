Set-Location 'E:\Project\1 More Click\1 More Click v0.5'

function Get-HeadBytes($path, $n) {
  $bytes = [System.IO.File]::ReadAllBytes($path)
  $take = [Math]::Min($n, $bytes.Length)
  ($bytes[0..($take-1)] | ForEach-Object { $_.ToString('X2') }) -join ' '
}

Write-Host ("ForegroundTab.xaml first bytes: " + (Get-HeadBytes 'src\1MoreClick.App\Views\ForegroundTab.xaml' 6))
Write-Host ("BackgroundCfgTab.xaml first bytes: " + (Get-HeadBytes 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml' 6))

# test app list for builder-state capture (only existing system exes)
$cands = @(
  'C:\Windows\System32\notepad.exe',
  'C:\Windows\System32\mspaint.exe',
  'C:\Windows\System32\calc.exe',
  'C:\Windows\System32\charmap.exe',
  'C:\Windows\System32\cmd.exe'
)
$existing = $cands | Where-Object { Test-Path $_ } | Select-Object -First 3
Write-Host ("test list files: " + ($existing -join ' ; '))
$lines = @()
$args = @('/silent', '', '|/norestart')
$i = 0
foreach($f in $existing){ $lines += ($f + $args[$i % 3]); $i++ }
[System.IO.File]::WriteAllLines('tests\autopilot_test_list.txt', $lines, [System.Text.Encoding]::UTF8)
Write-Host "wrote tests\autopilot_test_list.txt"
Get-Content 'tests\autopilot_test_list.txt' | ForEach-Object { Write-Host ("  | " + $_) }
Write-Host "CHECK_DONE"
