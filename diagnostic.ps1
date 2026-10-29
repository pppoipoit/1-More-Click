$basePath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks'

$keys = @(
    @{ Id='actctr_off';        Key='{E8433B72-5842-4d43-8645-BC2C35960837}.check.101' },
    @{ Id='sec_internet';      Key='{E8433B72-5842-4d43-8645-BC2C35960837}.check.104' },
    @{ Id='sec_firewall';      Key='{E8433B72-5842-4d43-8645-BC2C35960837}.check.101' },
    @{ Id='sec_uac';           Key='{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0' },
    @{ Id='sec_virus';         Key='{E8433B72-5842-4d43-8645-BC2C35960837}.check.100' },
    @{ Id='maint_backup';      Key='{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100' },
    @{ Id='maint_auto';        Key='{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800' },
    @{ Id='maint_drive';       Key='{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100' },
    @{ Id='maint_trouble';     Key='{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100' },
    @{ Id='maint_filehistory'; Key='{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100' },
    @{ Id='maint_storage';     Key='{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100' },
    @{ Id='maint_workfolders'; Key='{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001' },
    @{ Id='maint_windowsupdate';Key='{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0' }
)

Write-Host '============================================================'
Write-Host '  PHASE 1: Current state of all keys (READ-ONLY)'
Write-Host '============================================================'

foreach ($item in $keys) {
    $path = Join-Path $basePath $item.Key
    $prop = Get-ItemProperty -Path $path -Name 'CheckSetting' -ErrorAction SilentlyContinue
    if ($prop) {
        $bytes = $prop.CheckSetting
        $len = $bytes.Length
        $last8 = ($bytes[($len-8)..($len-1)] | ForEach-Object { '{0:x2}' -f $_ }) -join ','
        Write-Host ('  [{0}] {1}' -f $item.Id, $item.Key)
        Write-Host ('      Size: {0} bytes | Last 8: {1}' -f $len, $last8)
    } else {
        Write-Host ('  [{0}] {1}' -f $item.Id, $item.Key)
        Write-Host '      (ABSENT - no CheckSetting value)'
    }
}

Write-Host ''
Write-Host '============================================================'
Write-Host '  PHASE 2: Duplicate key detection'
Write-Host '============================================================'

$dupes = $keys | Group-Object { $_.Key } | Where-Object { $_.Count -gt 1 }
if ($dupes) {
    Write-Host '  [!] DUPLICATE KEYS FOUND:'
    foreach ($d in $dupes) {
        $ids = ($d.Group | ForEach-Object { $_.Id }) -join ', '
        Write-Host ('      {0} -> used by: {1}' -f $d.Name, $ids)
    }
} else {
    Write-Host '  [OK] No duplicate keys'
}

Write-Host ''
Write-Host '============================================================'
Write-Host '  PHASE 3: Scan for keys NOT in our list'
Write-Host '============================================================'

$allKeys = Get-ChildItem -Path $basePath
$knownGuids = @()
foreach ($item in $keys) {
    $guid = ($item.Key -split '\.')[0]
    $knownGuids += $guid
}
foreach ($k in $allKeys) {
    $name = $k.PSChildName
    $isKnown = $false
    foreach ($item in $keys) {
        if ($name -eq $item.Key) { $isKnown = $true; break }
    }
    if (-not $isKnown) {
        $prop = Get-ItemProperty -Path $k.PSPath -Name 'CheckSetting' -ErrorAction SilentlyContinue
        if ($prop) {
            Write-Host ('  [UNKNOWN] {0} = {1} bytes' -f $name, $prop.CheckSetting.Length)
        } else {
            Write-Host ('  [UNKNOWN] {0} = (no value)' -f $name)
        }
    }
}

Write-Host ''
Write-Host '============================================================'
Write-Host '  DIAGNOSTIC COMPLETE (READ-ONLY, nothing was modified)'
Write-Host '============================================================'