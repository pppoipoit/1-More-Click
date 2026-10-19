Write-Host "Modifying App.xaml.cs to bypass admin check (TEMPORARY for testing)..."
$path = 'E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\App.xaml.cs'
$content = Get-Content $path -Encoding Unicode
$newContent = $content -replace 'if \(!ElevationHelper\.IsAdmin\(\)\)', 'if (false) // TEMP: bypass admin check for testing'
Set-Content $path -Value $newContent -Encoding Unicode
Write-Host "Done. Verifying..."
$verify = Get-Content $path -Encoding Unicode | Where-Object { $_ -match "ElevationHelper|if \(false\)|TEMP" }
Write-Host $verify
Write-Host "Modification complete."