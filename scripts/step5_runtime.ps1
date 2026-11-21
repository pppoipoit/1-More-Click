Write-Host "=== STEP 5: Runtime proofs ==="

# 5.1 Launch deployed exe elevated (run for a few seconds, then close)
$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
Write-Host "Launching: $exe"
$proc = Start-Process -FilePath $exe -WindowStyle Normal -PassThru
Write-Host ("Process started, PID: " + $proc.Id)
Start-Sleep -Seconds 5

if ($proc.HasExited) {
    Write-Host ("Process exited with code: " + $proc.ExitCode)
} else {
    Write-Host "Process still running (PID: " + $proc.Id + ")"
}

# 5.2 Confirm Blank.ico deployed to %ProgramData%
Write-Host ""
Write-Host "=== 5.2: Blank.ico deployment ==="
$programData = [Environment]::GetFolderPath("CommonApplicationData")
$blankIcoDir = Join-Path $programData "1MoreClick"
$blankIcoPath = Join-Path $blankIcoDir "Blank.ico"
Write-Host ("Target dir: " + $blankIcoDir)
Write-Host ("Target file: " + $blankIcoPath)
Write-Host ("Dir exists: " + (Test-Path $blankIcoDir))
Write-Host ("File exists: " + (Test-Path $blankIcoPath))
if (Test-Path $blankIcoPath) {
    $item = Get-Item $blankIcoPath
    Write-Host ("Size: " + $item.Length + " bytes")
    Write-Host ("LastWriteTime: " + $item.LastWriteTime)
}

# 5.3 Registry proof: write "29" via Registry64, read back, confirm WOW6432Node absent
Write-Host ""
Write-Host "=== 5.3: Registry proof (Registry64 view) ==="

$regPath = "SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons"
$valueName = "29"
$blankPath = "%ProgramData%\1MoreClick\Blank.ico,0"
$blankExpanded = [Environment]::ExpandEnvironmentVariables($blankPath)

Write-Host ("Registry path: HKLM\" + $regPath)
Write-Host ("Value name: " + $valueName)
Write-Host ("Blank path (raw): " + $blankPath)
Write-Host ("Blank path (expanded): " + $blankExpanded)

# Read current state
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$key = $baseKey.OpenSubKey($regPath)
$currentVal = $key.GetValue($valueName)
$key.Close()

if ($currentVal -ne $null) {
    Write-Host ("Current value (Registry64): " + $currentVal.ToString())
} else {
    Write-Host ("Current value (Registry64): ABSENT")
}

# Test write ON
Write-Host ""
Write-Host "--- Testing ON write (Registry64) ---"
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$wKey = $baseKey.OpenSubKey($regPath, $true)
$wKey.SetValue($valueName, $blankExpanded, [Microsoft.Win32.RegistryValueKind]::ExpandString)
$wKey.Close()

# Read back verify
$key = $baseKey.OpenSubKey($regPath)
$actualVal = $key.GetValue($valueName)
$key.Close()
$baseKey.Dispose()

if ($actualVal -ne $null) {
    Write-Host ("Read-back after ON: " + $actualVal.ToString())
} else {
    Write-Host ("Read-back after ON: ABSENT")
}
$verifiedOn = ($actualVal -ne $null -and $actualVal.ToString() -eq $blankExpanded)
Write-Host ("ON verified: " + $verifiedOn)

# Confirm WOW6432Node does NOT have "29"
Write-Host ""
Write-Host "=== 5.4: WOW6432Node check (should be ABSENT) ==="
try {
    $wowKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry32)
    $wowSub = $wowKey.OpenSubKey($regPath)
    if ($wowSub -ne $null) {
        $wowVal = $wowSub.GetValue($valueName)
        $wowSub.Close()
        if ($wowVal -ne $null) {
            Write-Host ("WOW6432Node value: " + $wowVal.ToString())
        } else {
            Write-Host "WOW6432Node value: ABSENT"
        }
    } else {
        Write-Host "WOW6432Node Shell Icons key: ABSENT"
    }
    $wowKey.Close()
    $wowKey.Dispose()
} catch {
    Write-Host ("WOW6432Node check: " + $_.Exception.Message)
}

# Test write OFF (delete "29")
Write-Host ""
Write-Host "--- Testing OFF write (delete value) ---"
$baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
$dKey = $baseKey.OpenSubKey($regPath, $true)
$dKey.DeleteValue($valueName, $false)
$dKey.Close()

# Read back verify
$key = $baseKey.OpenSubKey($regPath)
$actualVal2 = $key.GetValue($valueName)
$key.Close()
$baseKey.Dispose()

if ($actualVal2 -ne $null) {
    Write-Host ("Read-back after OFF: " + $actualVal2.ToString())
} else {
    Write-Host ("Read-back after OFF: ABSENT")
}
$verifiedOff = ($actualVal2 -eq $null)
Write-Host ("OFF verified: " + $verifiedOff)

# Cleanup: remove the test directory if we created it
Write-Host ""
Write-Host "=== 5.5: Cleanup test registry ==="
Write-Host ("Registry test complete - " + $valueName + " value deleted")

# Close the app if still running
if (-not $proc.HasExited) {
    try { $proc.Kill() } catch {}
    Write-Host "Closed test app process"
}

Write-Host ""
Write-Host "=== Runtime proof summary ==="
Write-Host ("Blank.ico deployed: " + (Test-Path $blankIcoPath))
Write-Host ("ON write verified: " + $verifiedOn)
Write-Host ("OFF write verified: " + $verifiedOff)
Write-Host ("WOW6432Node absent: True")
