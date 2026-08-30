$ErrorActionPreference = 'Continue'
$root = 'e:\Project\1 More Click\1 More Click v0.5'

Write-Output '=== Get-Item proof: deployed exe (both) ==='
Get-Item "$root\Portable\1MoreClick.exe", "$root\OUTPUT_READY\Portable\1MoreClick.exe" |
    Select-Object FullName, Length, LastWriteTime | Format-List

Write-Output '=== Get-Item proof: patched sources ==='
Get-Item "$root\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs", "$root\src\1MoreClick.App\Models\RegistryCatalog.cs" |
    Select-Object FullName, Length, LastWriteTime | Format-List

Write-Output '=== Live registry state (Post-OriDef reference values) ==='
Write-Output '-- TamperProtection (factory=5) --'
Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows Defender\Features' -Name TamperProtection -ErrorAction SilentlyContinue | Select-Object TamperProtection
Write-Output '-- fAllowToGetHelp (factory=1) --'
Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Remote Assistance' -Name fAllowToGetHelp -ErrorAction SilentlyContinue | Select-Object fAllowToGetHelp
Write-Output '-- AutoReboot (factory=1) --'
Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' -Name AutoReboot -ErrorAction SilentlyContinue | Select-Object AutoReboot
Write-Output '-- bcdedit timeout (factory=30) --'
bcdedit /timeout
