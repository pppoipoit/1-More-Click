# SHA256 parity check: Portable\ vs OUTPUT_READY\Portable\
$ErrorActionPreference = "Continue"
$files = Get-ChildItem 'Portable\api-ms-win-core-*.dll'
$totalSize = 0
$mismatches = @()
foreach ($f in $files) {
    $p1 = Get-FileHash $f.FullName -Algorithm SHA256
    $p2 = Get-FileHash ('OUTPUT_READY\Portable\' + $f.Name) -Algorithm SHA256
    $match = if ($p1.Hash -eq $p2.Hash) { 'MATCH' } else { 'MISMATCH' }
    if ($match -eq 'MISMATCH') { $mismatches += $f.Name }
    Write-Host ("{0} {1} ({2} bytes)" -f $match, $f.Name, $f.Length)
    $totalSize += $f.Length
}
Write-Host ""
Write-Host ("Total files: {0}" -f $files.Count)
Write-Host ("Total size: {0} bytes ({1:F2} KB)" -f $totalSize, ($totalSize / 1KB))
Write-Host ("Mismatches: {0}" -f $mismatches.Count)
if ($mismatches.Count -gt 0) { $mismatches | ForEach-Object { Write-Host "  $_" } } else { Write-Host "All SHA256 hashes match!" }