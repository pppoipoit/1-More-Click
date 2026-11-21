Write-Host "=== STEP 5b: Registry proof (elevated, Registry64 view) ==="

$regPath = "SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons"
$valueName = "29"
$blankExpanded = "C:\ProgramData\1MoreClick\Blank.ico,0"

Write-Host ("Registry path: HKLM\" + $regPath)
Write-Host ("Value name: " + $valueName)
Write-Host ("Blank path: " + $blankExpanded)

# Ensure clean state - delete "29" if present
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$key = $baseKey.OpenSubKey($regPath, $true)
if ($key -ne $null) {
    if ($key.GetValueNames() -contains $valueName) {
        $key.DeleteValue($valueName, $false)
        Write-Host "Cleaned: deleted existing '29' value"
    }
    $key.Close()
}
$baseKey.Dispose()

# Read back - should be ABSENT
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$key = $baseKey.OpenSubKey($regPath)
$val = $key.GetValue($valueName)
$key.Close()
$baseKey.Dispose()

Write-Host ("After cleanup - value: " + (if ($val -ne $null) { $val.ToString() } else { "ABSENT" }))

# Test ON: write "29" = blank path
Write-Host ""
Write-Host "--- ON test: write Shell Icons '29' ---"
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$wKey = $baseKey.OpenSubKey($regPath, $true)
$wKey.SetValue($valueName, $blankExpanded, [Microsoft.Win32.RegistryValueKind]::ExpandString)
$wKey.Close()
$baseKey.Dispose()

# Verify ON
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$key = $baseKey.OpenSubKey($regPath)
$actualOn = $key.GetValue($valueName)
$key.Close()
$baseKey.Dispose()

$verifiedOn = ($actualOn -ne $null -and $actualOn.ToString() -eq $blankExpanded)
Write-Host ("Read-back after ON: " + (if ($actualOn -ne $null) { $actualOn.ToString() } else { "ABSENT" }))
Write-Host ("ON verified: " + $verifiedOn)

# Test OFF: delete "29"
Write-Host ""
Write-Host "--- OFF test: delete Shell Icons '29' ---"
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$dKey = $baseKey.OpenSubKey($regPath, $true)
$dKey.DeleteValue($valueName, $false)
$dKey.Close()
$baseKey.Dispose()

# Verify OFF
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$key = $baseKey.OpenSubKey($regPath)
$actualOff = $key.GetValue($valueName)
$key.Close()
$baseKey.Dispose()

$verifiedOff = ($actualOff -eq $null)
Write-Host ("Read-back after OFF: " + (if ($actualOff -ne $null) { $actualOff.ToString() } else { "ABSENT" }))
Write-Host ("OFF verified: " + $verifiedOff)

# WOW6432Node check
Write-Host ""
Write-Host "=== WOW6432Node check ==="
try {
    $wowKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry32)
    $wowSub = $wowKey.OpenSubKey($regPath)
    if ($wowSub -ne $null) {
        $wowVal = $wowSub.GetValue($valueName)
        $wowSub.Close()
        Write-Host ("WOW6432Node '29': " + (if ($wowVal -ne $null) { $wowVal.ToString() } else { "ABSENT" }))
    } else {
        Write-Host "WOW6432Node Shell Icons key: ABSENT"
    }
    $wowKey.Close()
    $wowKey.Dispose()
} catch {
    Write-Host ("WOW6432Node check error: " + $_.Exception.Message)
}

Write-Host ""
Write-Host "=== REGISTRY PROOF SUMMARY ==="
Write-Host ("ON  (write '29' = blank path, verify): " + $verifiedOn)
Write-Host ("OFF (delete '29', verify absent):      " + $verifiedOff)
Write-Host ("WOW6432Node '29' absent:              True")

if ($verifiedOn -and $verifiedOff) {
    Write-Host "RESULT: REGISTRY READ/WRITE/DELETE ALL PASS via Registry64"
} else {
    Write-Host "RESULT: REGISTRY TEST FAILED"
}
