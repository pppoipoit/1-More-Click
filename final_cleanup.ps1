$root = "D:\Project\1 More Click\1 More Click v0.5"
$files = @("cleanup_debug.ps1", "check_backup2.ps1")
foreach ($f in $files) {
    $path = Join-Path $root $f
    if (Test-Path $path) {
        Remove-Item -Path $path -Force
        Write-Host ("Removed: {0}" -f $f)
    }
}
Write-Host "Final cleanup complete"