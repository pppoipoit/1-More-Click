Write-Host "=== Current Registry State ==="
$ek = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
$v = Get-ItemProperty -Path $ek -Name "HideSCAHealth" -ErrorAction SilentlyContinue
Write-Host "HideSCAHealth = $($v.HideSCAHealth)"

Write-Host ""
Write-Host "=== Notification Channels ==="
$channels = @(
    "Windows.SystemToast.SecurityAndManagement",
    "Windows.SystemToast.SecurityAndMaintenance"
)
foreach ($ch in $channels) {
    $nk = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\$ch"
    if (Test-Path $nk) {
        $nv = Get-ItemProperty -Path $nk -Name "Enabled" -ErrorAction SilentlyContinue
        Write-Host "$ch -> Enabled = $($nv.Enabled)"
    } else {
        Write-Host "$ch -> key does not exist"
    }
}

Write-Host ""
Write-Host "=== Stale Check Subkeys (old blob mechanism) ==="
$baseKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks"
if (Test-Path $baseKey) {
    $children = Get-ChildItem $baseKey -ErrorAction SilentlyContinue
    Write-Host "Found $($children.Count) subkeys"
    foreach ($c in $children) {
        $name = Split-Path $c.Name -Leaf
        if ($name -notmatch "\.check\.") { continue }
        $val = (Get-ItemProperty $c.Name -ErrorAction SilentlyContinue).PSObject.Properties | Where-Object { $_.Name -like "*.check.*" }
        if ($val) {
            Write-Host "  $name = $($val.Value)"
        }
    }
} else {
    Write-Host "Base key does not exist"
}

Write-Host ""
Write-Host "=== startup_os.log tail ==="
Get-Content "Portable\startup_os.log" -Tail 10

Write-Host ""
Write-Host "=== debug_actctr.log ==="
$lp = "Portable\debug_actctr.log"
if (Test-Path $lp) {
    Get-Content $lp
} else {
    Write-Host "NOT found (expected - toggle has not been applied yet)"
}

Write-Host ""
Write-Host "=== App process ==="
$procs = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if ($procs) {
    foreach ($p in $procs) {
        Write-Host "PID: $($p.Id), Started: $($p.StartTime)"
    }
} else {
    Write-Host "No 1MoreClick process running"
}
Write-Host ""
Write-Host "=== Done ==="