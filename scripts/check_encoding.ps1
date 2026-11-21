$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs'
$bytes = [System.IO.File]::ReadAllBytes($path)
Write-Host ("First 4 bytes: " + ($bytes[0..3] -join ','))
Write-Host ("Length: " + $bytes.Length)

# Try reading as UTF-16 (Unicode)
try {
    $content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::Unicode)
    Write-Host ("Read as UTF-16 OK, length: " + $content.Length)
    $content | Out-File -FilePath 'e:/Project/1 More Click/1 More Click v0.5/scripts/_tmp/bct_utf8.txt' -Encoding utf8
    Write-Host "Written to bct_utf8.txt"
} catch {
    Write-Host ("UTF-16 read failed: " + $_.Exception.Message)
}

# Check other files exist
Write-Host "--- File existence checks ---"
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/assets/icon/Blank.ico'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/assets/reg/RemoveArrow.reg'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/assets/reg/RestoreArrow.reg'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/version.json'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/snapshot.json'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/CHANGELOG.md'
Test-Path 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/TODO.md'
