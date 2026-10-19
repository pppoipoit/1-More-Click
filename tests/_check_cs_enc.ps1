Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
$bytes = [System.IO.File]::ReadAllBytes('backups\ForegroundTab.xaml.cs_20260927_1430.bak')
$take = [Math]::Min(4, $bytes.Length)
Write-Host ("old .cs first bytes: " + (($bytes[0..($take-1)] | ForEach-Object { $_.ToString('X2') }) -join ' '))
Write-Host ("old .cs size: " + $bytes.Length)
Write-Host "ENC_CHECK_DONE"
