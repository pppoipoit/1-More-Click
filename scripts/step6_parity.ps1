$h1 = (Get-FileHash 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/bin/Release/net48/net48/1MoreClick.exe' -Algorithm SHA256).Hash
$h2 = (Get-FileHash 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe' -Algorithm SHA256).Hash
$h3 = (Get-FileHash 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/1MoreClick.exe' -Algorithm SHA256).Hash
Write-Host ('bin : ' + $h1)
Write-Host ('Por : ' + $h2)
Write-Host ('OUT : ' + $h3)
if ($h1 -eq $h2 -and $h2 -eq $h3) {
    Write-Host 'PARITY: ALL THREE MATCH'
} else {
    Write-Host 'PARITY: MISMATCH'
}
Write-Host 'Version: 1.6.15 / build 102'
Write-Host 'Git commits:'
git -C 'e:/Project/1 More Click/1 More Click v0.5' log --oneline -3

