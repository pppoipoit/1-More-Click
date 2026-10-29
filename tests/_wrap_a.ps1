Write-Host "WRAP_START"
try {
  & 'E:\Project\1 More Click\1 More Click v0.5\tests\_verify_a.ps1'
  Write-Host "WRAP_DONE rc=0"
} catch {
  Write-Host ("WRAP_ERR: " + $_.Exception.Message)
}
Write-Host ("WRAP_EXITCODE=" + $LASTEXITCODE)
