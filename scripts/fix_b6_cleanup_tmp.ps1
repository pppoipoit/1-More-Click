# Remove ONLY the throwaway scratch files created during this task.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$removed = 0

$rootTmp = Join-Path $root 'tmp_*.txt'
Get-ChildItem -Path $rootTmp -File -ErrorAction SilentlyContinue | ForEach-Object {
    Remove-Item -LiteralPath $_.FullName -Force; $removed++; Write-Output ("rm " + $_.Name)
}
$log = Join-Path $root 'fix_build.log'
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force; $removed++; Write-Output "rm fix_build.log" }

Get-ChildItem -Path (Join-Path $PSScriptRoot 'tmp_*.ps1') -File -ErrorAction SilentlyContinue | ForEach-Object {
    Remove-Item -LiteralPath $_.FullName -Force; $removed++; Write-Output ("rm scripts/" + $_.Name)
}
# the verification exe is a build artifact of the harness, not source
$vx = Join-Path $root 'src\1MoreClick.App\bin\Release\net48\net48\B1C_B2_verify.exe'
if (Test-Path -LiteralPath $vx) { Remove-Item -LiteralPath $vx -Force; $removed++; Write-Output "rm B1C_B2_verify.exe" }

Write-Output ("removed = " + $removed)