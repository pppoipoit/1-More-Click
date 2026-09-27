try {
  $null = [scriptblock]::Create((Get-Content -Raw 'E:\Project\1 More Click\1 More Click v0.5\tests\_verify_a.ps1'))
  Write-Host "PARSE_A_OK"
} catch { Write-Host ("PARSE_A_FAIL: " + $_.Exception.Message) }
try {
  $null = [scriptblock]::Create((Get-Content -Raw 'E:\Project\1 More Click\1 More Click v0.5\tests\_verify_b.ps1'))
  Write-Host "PARSE_B_OK"
} catch { Write-Host ("PARSE_B_FAIL: " + $_.Exception.Message) }
