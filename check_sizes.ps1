$f1 = Get-Item 'Portable\1MoreClick.exe'
$f2 = Get-Item 'OUTPUT_READY\Portable\1MoreClick.exe'
$f3 = Get-Item 'src\1MoreClick.App\bin\Release\net48\net48\1MoreClick.exe'
Write-Host "Portable: $($f1.Length)"
Write-Host "OUTPUT_READY: $($f2.Length)"
Write-Host "Build output: $($f3.Length)"