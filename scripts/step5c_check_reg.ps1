$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$key = $baseKey.OpenSubKey('SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons')
$val = $key.GetValue('29')
$key.Close()
$baseKey.Dispose()
if ($val -ne $null) {
    Write-Host ('HKLM Shell Icons 29: ' + $val.ToString())
} else {
    Write-Host 'HKLM Shell Icons 29: ABSENT'
}
Write-Host ('Blank.ico exists: ' + (Test-Path 'C:\ProgramData\1MoreClick\Blank.ico'))
