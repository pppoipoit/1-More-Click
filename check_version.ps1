$v = (Get-Item 'Portable\1MoreClick.exe').VersionInfo
Write-Host "FileVersion: $($v.FileVersion)"
Write-Host "ProductVersion: $($v.ProductVersion)"