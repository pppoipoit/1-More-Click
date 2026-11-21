Write-Host "=== STEP 3: Redeploy + parity proof ==="

$srcExe = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/bin/Release/net48/net48/1MoreClick.exe'
$portableExe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
$outputReadyExe = 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/1MoreClick.exe'
$srcVer = 'e:/Project/1 More Click/1 More Click v0.5/version.json'
$portableVer = 'e:/Project/1 More Click/1 More Click v0.5/Portable/version.json'
$outputReadyVer = 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/version.json'

# Copy exe + version.json to both destinations
Copy-Item $srcExe $portableExe -Force
Copy-Item $srcExe $outputReadyExe -Force
Copy-Item $srcVer $portableVer -Force
Copy-Item $srcVer $outputReadyVer -Force

Write-Host "Copied exe + version.json to Portable/ and OUTPUT_READY/Portable/"

# Compute SHA256 for all three
function GetHash($path) {
    if (-not (Test-Path $path)) { return "NOT FOUND" }
    return (Get-FileHash $path -Algorithm SHA256).Hash
}

$h1 = GetHash $srcExe
$h2 = GetHash $portableExe
$h3 = GetHash $outputReadyExe

Write-Host ""
Write-Host "=== SHA256 parity ==="
Write-Host ("bin exe : " + $h1)
Write-Host ("Portable: " + $h2)
Write-Host ("OUTPUT  : " + $h3)

if ($h1 -eq $h2 -and $h2 -eq $h3) {
    Write-Host "RESULT: ALL THREE MATCH - parity PROVEN"
} else {
    Write-Host "RESULT: MISMATCH - parity FAILED"
}

# LastWriteTime
Write-Host ""
Write-Host "=== LastWriteTime ==="
Write-Host ("bin exe : " + (Get-Item $srcExe).LastWriteTime)
Write-Host ("Portable: " + (Get-Item $portableExe).LastWriteTime)
Write-Host ("OUTPUT  : " + (Get-Item $outputReadyExe).LastWriteTime)
