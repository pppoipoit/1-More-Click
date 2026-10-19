# Registry diagnosis script for actctr_off
Write-Host "=========================================="
Write-Host "actctr_off Registry Diagnosis"
Write-Host "=========================================="
Write-Host ""

# 1. Check HideSCAHealth
Write-Host "--- HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer ---"
$explorerKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
if (Test-Path $explorerKey) {
    $val = Get-ItemProperty -Path $explorerKey -Name "HideSCAHealth" -ErrorAction SilentlyContinue
    if ($null -ne $val) {
        Write-Host "HideSCAHealth = $($val.HideSCAHealth)"
    } else {
        Write-Host "HideSCAHealth = ABSENT (factory default = ON)"
    }
} else {
    Write-Host "Explorer Policies key does NOT exist"
}
Write-Host ""

# 2. Check Windows.SystemToast.SecurityAndMaintenance notification channel
Write-Host "--- Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance ---"
$samKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance"
if (Test-Path $samKey) {
    $props = Get-ItemProperty -Path $samKey -ErrorAction SilentlyContinue
    Write-Host "Key EXISTS. Properties:"
    foreach ($p in $props.PSObject.Properties) {
        if ($p.Name -notmatch "^PS") {
            Write-Host "  $($p.Name) = $($p.Value)"
        }
    }
} else {
    Write-Host "Key does NOT exist"
}
Write-Host ""

# 3. Check all sub-channels recursively
Write-Host "--- Recursive dump of SecurityAndMaintenance sub-channels ---"
if (Test-Path $samKey) {
    $children = Get-ChildItem -Path $samKey -Recurse -ErrorAction SilentlyContinue
    foreach ($child in $children) {
        $childProps = Get-ItemProperty -Path $child.PSPath -ErrorAction SilentlyContinue
        $enabled = "NOT SET"
        if ($childProps -and $childProps.PSObject.Properties.Name -contains "Enabled") {
            $enabled = $childProps.Enabled
        }
        Write-Host "  $($child.PSChildName) -> Enabled=$enabled"
    }
}
Write-Host ""

# 4. Check Defender.SecurityCenter
Write-Host "--- Windows.Defender.SecurityCenter ---"
$defKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.Defender.SecurityCenter"
if (Test-Path $defKey) {
    $props = Get-ItemProperty -Path $defKey -ErrorAction SilentlyContinue
    foreach ($p in $props.PSObject.Properties) {
        if ($p.Name -notmatch "^PS") {
            Write-Host "  $($p.Name) = $($p.Value)"
        }
    }
} else {
    Write-Host "Key does NOT exist"
}
Write-Host ""

# 5. Check Windows.ActionCenter.SmartOptOut
Write-Host "--- Windows.ActionCenter.SmartOptOut ---"
$optKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.ActionCenter.SmartOptOut"
if (Test-Path $optKey) {
    $props = Get-ItemProperty -Path $optKey -ErrorAction SilentlyContinue
    foreach ($p in $props.PSObject.Properties) {
        if ($p.Name -notmatch "^PS") {
            Write-Host "  $($p.Name) = $($p.Value)"
        }
    }
} else {
    Write-Host "Key does NOT exist"
}
Write-Host ""

# 6. Check if app process is running
Write-Host "--- Process check ---"
$proc = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if ($proc) {
    Write-Host "1MoreClick.exe is running (PID: $($proc.Id))"
} else {
    Write-Host "1MoreClick.exe is NOT running"
}
Write-Host ""

# 7. Search for IsActctrItem in source
Write-Host "--- Source code search ---"
$srcFile = "src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
if (Test-Path $srcFile) {
    $content = Get-Content -Path $srcFile -Encoding Unicode -ErrorAction SilentlyContinue
    if ($content) {
        for ($i = 0; $i -lt $content.Count; $i++) {
            if ($content[$i] -match "IsActctrItem|ComputeActctrIsOn") {
                Write-Host "L$($i+1): $($content[$i].Trim())"
            }
        }
    }
} else {
    Write-Host "Source file not found"
}
