$cv = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
Write-Host ('ProductName=' + $cv.ProductName)
Write-Host ('EditionID=' + $cv.EditionID)
Write-Host ('DisplayVersion=' + $cv.DisplayVersion)
Write-Host ('CurrentBuild=' + $cv.CurrentBuild)
Write-Host ('gpedit_exists=' + (Test-Path "$env:SystemRoot\System32\gpedit.msc"))
