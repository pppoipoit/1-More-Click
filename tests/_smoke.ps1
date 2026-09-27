Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
$p = Start-Process -FilePath 'Portable\1MoreClick.exe' -PassThru
Start-Sleep -Seconds 4
$proc = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
$alive = ($proc -ne $null)
$ti = ''
if($alive){ $ti = $proc.MainWindowTitle; Stop-Process -Id $p.Id -Force }
Write-Host ("alive=" + $alive + " title=[" + $ti + "]")
Write-Host ("SMOKE_OK=" + ($alive -and $ti -like '*1.6.11*91*'))
