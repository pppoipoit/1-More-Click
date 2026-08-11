# Verification Script for Security & Maintenance Registry Keys
# This script performs round-trip verification of candidate registry keys
# for the Security & Maintenance Control Panel settings.

param(
    [switch]$Interactive = $false
)

$ErrorActionPreference = "Stop"

Write-Host "`n=== Security & Maintenance Registry Key Verification ===" -ForegroundColor Cyan
Write-Host "This script tests candidate registry keys by performing write/read round-trips.`n" -ForegroundColor Yellow

# Define all candidate keys based on current implementation
$candidateKeys = @{
    "Internet Security" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Internet Security"
        ValueName = "Enabled"
    }
    "Network Firewall" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Network Firewall"
        ValueName = "Enabled"
    }
    "User Account Control" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\User Account Control"
        ValueName = "Enabled"
    }
    "Virus Protection" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Virus Protection"
        ValueName = "Enabled"
    }
    "Windows Backup" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Windows Backup"
        ValueName = "Enabled"
    }
    "Automatic Maintenance" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Automatic Maintenance"
        ValueName = "Enabled"
    }
    "Drive Status" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Drive Status"
        ValueName = "Enabled"
    }
    "Windows Troubleshooting" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Windows Troubleshooting"
        ValueName = "Enabled"
    }
    "File History" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\File History"
        ValueName = "Enabled"
    }
    "Storage Spaces" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Storage Spaces"
        ValueName = "Enabled"
    }
    "Work Folders" = @{
        Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Work Folders"
        ValueName = "Enabled"
    }
}

# Also test the main key
$mainKey = @{
    Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance"
    ValueName = "Enabled"
}

Write-Host "Testing MAIN key first:" -ForegroundColor Green
Write-Host "  Path: $($mainKey.Path)" -ForegroundColor Gray
Write-Host "  Value: $($mainKey.ValueName)`n" -ForegroundColor Gray

# Test main key
try {
    $originalValue = Get-ItemProperty -Path $mainKey.Path -Name $mainKey.ValueName -ErrorAction SilentlyContinue
    if ($originalValue) {
        $originalValue = $originalValue.($mainKey.ValueName)
        Write-Host "  Original value: $originalValue" -ForegroundColor Cyan
    } else {
        $originalValue = 1  # Default assumption
        Write-Host "  Key not found, assuming default: $originalValue" -ForegroundColor Yellow
    }
    
    # Test write 0
    Set-ItemProperty -Path $mainKey.Path -Name $mainKey.ValueName -Value 0 -Type DWord -ErrorAction Stop
    Start-Sleep -Milliseconds 500
    
    # Read back
    $verify = (Get-ItemProperty -Path $mainKey.Path -Name $mainKey.ValueName).($mainKey.ValueName)
    Write-Host "  After writing 0, read back: $verify" -ForegroundColor Cyan
    
    if ($verify -eq 0) {
        Write-Host "  ✅ Main key round-trip: PASS" -ForegroundColor Green
        $mainKeyVerified = $true
    } else {
        Write-Host "  ❌ Main key round-trip: FAIL (expected 0, got $verify)" -ForegroundColor Red
        $mainKeyVerified = $false
    }
    
    # Restore original
    Set-ItemProperty -Path $mainKey.Path -Name $mainKey.ValueName -Value $originalValue -Type DWord
    Write-Host "  Restored original value: $originalValue`n" -ForegroundColor Gray
    
} catch {
    Write-Host "  ❌ Main key test FAILED: $($_.Exception.Message)`n" -ForegroundColor Red
    $mainKeyVerified = $false
}

# Test each candidate sub-key
$results = @{}
$passCount = 0
$failCount = 0

foreach ($item in $candidateKeys.GetEnumerator()) {
    $name = $item.Key
    $config = $item.Value
    
    Write-Host "Testing: $name" -ForegroundColor Green
    Write-Host "  Path: $($config.Path)" -ForegroundColor Gray
    
    try {
        # Read original value
        $originalValue = Get-ItemProperty -Path $config.Path -Name $config.ValueName -ErrorAction SilentlyContinue
        if ($originalValue) {
            $originalValue = $originalValue.($config.ValueName)
        } else {
            $originalValue = 1  # Default assumption
            Write-Host "  Key not found, assuming default: $originalValue" -ForegroundColor Yellow
        }
        Write-Host "  Original value: $originalValue" -ForegroundColor Cyan
        
        # Write 0 (disabled)
        Set-ItemProperty -Path $config.Path -Name $config.ValueName -Value 0 -Type DWord -ErrorAction Stop
        Start-Sleep -Milliseconds 500
        
        # Read back
        $verify = (Get-ItemProperty -Path $config.Path -Name $config.ValueName).($config.ValueName)
        Write-Host "  After writing 0, read back: $verify" -ForegroundColor Cyan
        
        if ($verify -eq 0) {
            Write-Host "  ✅ Round-trip: PASS" -ForegroundColor Green
            $results[$name] = $true
            $passCount++
        } else {
            Write-Host "  ❌ Round-trip: FAIL (expected 0, got $verify)" -ForegroundColor Red
            $results[$name] = $false
            $failCount++
        }
        
        # Restore original
        Set-ItemProperty -Path $config.Path -Name $config.ValueName -Value $originalValue -Type DWord
        Write-Host "  Restored: $originalValue`n" -ForegroundColor Gray
        
    } catch {
        Write-Host "  ❌ Test FAILED: $($_.Exception.Message)`n" -ForegroundColor Red
        $results[$name] = $false
        $failCount++
    }
}

# Summary
Write-Host "`n=== VERIFICATION SUMMARY ===" -ForegroundColor Cyan
Write-Host "Main key (Enabled): $(if($mainKeyVerified){'✅ VERIFIED'}else{'❌ FAILED'})" -ForegroundColor $(if($mainKeyVerified){'Green'}else{'Red'})
Write-Host "`nSub-keys tested: $($passCount + $failCount)" -ForegroundColor Yellow
Write-Host "  Passed: $passCount" -ForegroundColor Green
Write-Host "  Failed: $failCount`n" -ForegroundColor Red

if ($failCount -gt 0) {
    Write-Host "Failed keys:" -ForegroundColor Red
    foreach ($item in $results.GetEnumerator() | Where-Object { $_.Value -eq $false }) {
        Write-Host "  - $($item.Key)" -ForegroundColor Red
    }
}

# Generate report table
Write-Host "`n=== VERIFICATION TABLE ===" -ForegroundColor Cyan
Write-Host "| Checkbox Item | Registry Path | Value Name | Verified Round-trip |" -ForegroundColor White
Write-Host "|---|---|---|---|" -ForegroundColor White

$mainKeyPath = $mainKey.Path -replace "HKCU:\\", "HKCU\"
Write-Host "| Security & Maintenance (main) | $mainKeyPath | $($mainKey.ValueName) | $(if($mainKeyVerified){'YES ✅'}else{'NO ❌'}) |" -ForegroundColor $(if($mainKeyVerified){'Green'}else{'Red'})

foreach ($item in $candidateKeys.GetEnumerator()) {
    $name = $item.Key
    $config = $item.Value
    $path = $config.Path -replace "HKCU:\\", "HKCU\"
    $verified = if ($results[$name]) { "YES ✅" } else { "NO ❌" }
    $color = if ($results[$name]) { "Green" } else { "Red" }
    Write-Host "| $name | $path | $($config.ValueName) | $verified |" -ForegroundColor $color
}

Write-Host "`n=== NEXT STEPS ===" -ForegroundColor Yellow
Write-Host "1. For keys marked FAILED above:" -ForegroundColor White
Write-Host "   - They may be decoy/side-effect writes" -ForegroundColor Gray
Write-Host "   - They may require different value types or paths" -ForegroundColor Gray
Write-Host "   - They may not actually control the checkbox state" -ForegroundColor Gray
Write-Host "`n2. IMPORTANT: This script only tests write/read round-trips." -ForegroundColor White
Write-Host "   It does NOT verify that Control Panel reflects the change." -ForegroundColor Gray
Write-Host "   Manual UI verification is still required for each key!" -ForegroundColor Gray
Write-Host "`n3. To perform full verification:" -ForegroundColor White
Write-Host "   a) Open Control Panel → Security and Maintenance" -ForegroundColor Gray
Write-Host "   b) Note current checkbox states" -ForegroundColor Gray
Write-Host "   c) For EACH item, uncheck it and observe which registry keys change in Process Monitor" -ForegroundColor Gray
Write-Host "   d) Re-check the item (restore original)" -ForegroundColor Gray
Write-Host "   e) Close the dialog completely" -ForegroundColor Gray
Write-Host "   f) Use regedit to manually write the 'unchecked' value to candidate key" -ForegroundColor Gray
Write-Host "   g) Reopen dialog and verify checkbox shows UNCHECKED" -ForegroundColor Gray
Write-Host "   h) If YES → this is the REAL controlling key" -ForegroundColor Gray
Write-Host "   i) If NO → discard as decoy, try next candidate`n" -ForegroundColor Gray

if ($Interactive) {
    Write-Host "Press any key to exit..." -ForegroundColor Yellow
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
}