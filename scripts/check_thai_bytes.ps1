$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
$bytes = [System.IO.File]::ReadAllBytes($exe)

# Search for any UTF-16 LE Thai characters (0x0E00-0x0E7F)
$thaiFound = $false
for ($i = 0; $i -lt $bytes.Length - 1; $i += 2) {
    $low = $bytes[$i]
    $high = $bytes[$i + 1]
    $val = ($high -shl 8) -bor $low
    if ($val -ge 0x0E00 -and $val -le 0x0E7F) {
        if (-not $thaiFound) {
            Write-Host "Thai characters found in exe!"
            $thaiFound = $true
        }
        Write-Host ("  U+" + $val.ToString("X4") + " at offset " + $i)
        if ($i -gt 100) { break } # Just show first few
    }
}

if (-not $thaiFound) {
    Write-Host "No Thai characters found in exe"
}

# Also check for the specific Thai string "ลูกศร" (luk sar)
$lukSar = [System.Text.Encoding]::Unicode.GetBytes("ลูกศร")
$found = $false
for ($i = 0; $i -le $bytes.Length - $lukSar.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $lukSar.Length; $j++) {
        if ($bytes[$i + $j] -ne $lukSar[$j]) {
            $match = $false
            break
        }
    }
    if ($match) {
        Write-Host "Found 'ลูกศร' at offset " + $i
        $found = $true
        break
    }
}
if (-not $found) {
    Write-Host "'ลูกศร' not found as UTF-16 bytes"
}

# Check for U+FFFD
$ufffd = [System.Text.Encoding]::Unicode.GetBytes([char]0xFFFD)
$ufffdFound = $false
for ($i = 0; $i -le $bytes.Length - $ufffd.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $ufffd.Length; $j++) {
        if ($bytes[$i + $j] -ne $ufffd[$j]) {
            $match = $false
            break
        }
    }
    if ($match) {
        $ufffdFound = $true
        break
    }
}
Write-Host ("U+FFFD in exe: " + $ufffdFound)
