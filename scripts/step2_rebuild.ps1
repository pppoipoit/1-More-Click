Write-Host "=== STEP 2: Force-clean rebuild ==="

# Remove obj and bin for both projects
$appObj = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/obj'
$appBin = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/bin'
$coreObj = 'e:/Project/1 More Click/1 More Click v0.5/src/OneMoreClick.Core/obj'
$coreBin = 'e:/Project/1 More Click/1 More Click v0.5/src/OneMoreClick.Core/bin'

foreach ($d in @($appObj, $appBin, $coreObj, $coreBin)) {
    if (Test-Path $d) {
        Remove-Item -Recurse -Force $d -ErrorAction Stop
        Write-Host ("Removed: " + $d)
    } else {
        Write-Host ("Not present (skipped): " + $d)
    }
}

Write-Host ""
Write-Host "=== dotnet build -c Release ==="
& dotnet build 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/1MoreClick.App.csproj' -c Release 2>&1

Write-Host ""
Write-Host "=== Build result artifacts ==="
$exe = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/bin/Release/net48/net48/1MoreClick.exe'
if (Test-Path $exe) {
    $item = Get-Item $exe
    $sha = (Get-FileHash $exe -Algorithm SHA256).Hash
    Write-Host ("EXE: " + $exe)
    Write-Host ("Size: " + $item.Length + " bytes")
    Write-Host ("SHA256: " + $sha)
    Write-Host ("LastWriteTime: " + $item.LastWriteTime)
} else {
    Write-Host "ERROR: Built exe not found at " + $exe
}
