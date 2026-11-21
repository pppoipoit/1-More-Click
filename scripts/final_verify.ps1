Write-Host "=== Modified source files ==="
$files = @(
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Models/RegistryCatalog.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Core/RegistryHelper.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/1MoreClick.App.csproj'
)
foreach ($f in $files) {
    if (Test-Path $f) {
        $item = Get-Item $f
        Write-Host ($item.Name + " (" + $item.Length + " bytes, " + $item.LastWriteTime + ")")
    } else {
        Write-Host ("NOT FOUND: " + $f)
    }
}

Write-Host ""
Write-Host "=== Deployed files ==="
$deployed = @(
    'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe',
    'e:/Project/1 More Click/1 More Click v0.5/Portable/version.json',
    'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/1MoreClick.exe',
    'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/version.json'
)
foreach ($f in $deployed) {
    if (Test-Path $f) {
        $item = Get-Item $f
        Write-Host ($item.Name + " (" + $item.Length + " bytes, " + $item.LastWriteTime + ")")
    } else {
        Write-Host ("NOT FOUND: " + $f)
    }
}

Write-Host ""
Write-Host "=== Version ==="
Get-Content 'e:/Project/1 More Click/1 More Click v0.5/version.json'

Write-Host ""
Write-Host "=== Reg files deployed ==="
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/Portable/assets/reg/RemoveArrow.reg'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/Portable/assets/reg/RestoreArrow.reg'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/assets/reg/RemoveArrow.reg'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/OUTPUT_READY/Portable/assets/reg/RestoreArrow.reg'
