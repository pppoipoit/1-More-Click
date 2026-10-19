Write-Host "VS versions:"
Get-ChildItem "C:\Program Files (x86)\Microsoft Visual Studio" -Directory -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "  $($_.Name)"
    Get-ChildItem "$($_.FullName)\*\MSBuild\Current\Bin\MSBuild.exe" -ErrorAction SilentlyContinue | ForEach-Object {
        Write-Host "  MSBuild: $($_.FullName)"
    }
}
Write-Host "Done"