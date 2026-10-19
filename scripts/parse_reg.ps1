$content = [IO.File]::ReadAllText('E:\Project\1 More Click\Knowledge_Base\checks_OFF.reg', [Text.Encoding]::Unicode)
Write-Host "Length: $($content.Length)"

# The 11 target subkeys
$targetKeys = @(
    "{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.101",
    "{E8433B72-5842-4d43-8645-BC2C35960837}.check.101",
    "{E8433B72-5842-4d43-8645-BC2C35960837}.check.100",
    "{E8433B72-5842-4d43-8645-BC2C35960837}.check.104",
    "{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100",
    "{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0",
    "{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100",
    "{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100",
    "{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800",
    "{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100",
    "{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001"
)

# Find each key section and extract CheckSetting
$found = @{}
$lines = $content -split "`r?`n"
$currentKey = $null
$inCheckSetting = $false
$checkSettingBytes = @()

foreach ($line in $lines) {
    $line = $line.Trim()
    
    # Check for key header
    if ($line -match '^\[HKEY_CURRENT_USER.*Checks\\(.+?)\]$') {
        $keyName = $matches[1]
        $currentKey = $keyName
        $inCheckSetting = $false
        $checkSettingBytes = @()
        continue
    }
    
    # Check for CheckSetting value
    if ($line -match '^"CheckSetting"=hex:(.+)$') {
        $inCheckSetting = $true
        $hexPart = $matches[1].Trim()
        if ($hexPart -ne "") {
            $bytes = $hexPart -split ',' | ForEach-Object { [byte]("0x" + $_) }
            $checkSettingBytes += $bytes
        }
        continue
    }
    
    # Continuation lines (start with space/tab and hex bytes)
    if ($inCheckSetting -and $line -match '^\s+(.+)$') {
        $hexPart = $matches[1].Trim().TrimEnd('\\')
        if ($hexPart -ne "") {
            $bytes = $hexPart -split ',' | ForEach-Object { [byte]("0x" + $_) }
            $checkSettingBytes += $bytes
        }
        # Check if line ends with backslash (continuation)
        if ($line.TrimEnd() -notmatch '\\$') {
            # End of CheckSetting value
            $inCheckSetting = $false
            if ($targetKeys -contains $currentKey) {
                $found[$currentKey] = $checkSettingBytes
                Write-Host "Found: $currentKey - $($checkSettingBytes.Length) bytes"
                Write-Host "  Bytes: $([BitConverter]::ToString($checkSettingBytes))"
            }
            $checkSettingBytes = @()
        }
        continue
    }
    
    # Empty line or new section - end of CheckSetting if we were in one
    if ($inCheckSetting -and ($line -eq "" -or $line -match '^\[')) {
        $inCheckSetting = $false
        if ($targetKeys -contains $currentKey) {
            $found[$currentKey] = $checkSettingBytes
            Write-Host "Found: $currentKey - $($checkSettingBytes.Length) bytes"
            Write-Host "  Bytes: $([BitConverter]::ToString($checkSettingBytes))"
        }
        $checkSettingBytes = @()
    }
}

Write-Host ""
Write-Host "=== SUMMARY ==="
Write-Host "Found $($found.Count) out of 11 target keys"
foreach ($key in $targetKeys) {
    if ($found.ContainsKey($key)) {
        Write-Host "OK: $key - $($found[$key].Length) bytes"
    } else {
        Write-Host "MISSING: $key"
    }
}

if ($found.Count -ne 11) {
    Write-Host "ERROR: Expected 11 blobs, found $($found.Count)"
    exit 1
}

# Output C# byte array initializers
Write-Host ""
Write-Host "=== C# BYTE ARRAYS ==="
foreach ($key in $targetKeys) {
    $bytes = $found[$key]
    $varName = $key.Replace("{", "").Replace("}", "").Replace("-", "").Replace(".", "_")
    $hexString = ($bytes | ForEach-Object { "0x$("{0:X2}" -f $_)" }) -join ", "
    Write-Host "public static readonly byte[] $varName = new byte[] { $hexString }; // $($bytes.Length) bytes"
}