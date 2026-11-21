Write-Host "=== STEP 4: New-code presence proof (UTF-16 string scan of deployed exe) ==="

$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
$bytes = [System.IO.File]::ReadAllBytes($exe)

# Search for UTF-16LE encoded strings (each char = 2 bytes, ASCII chars have 0x00 high byte)
function FindUtf16String($bytes, $search) {
    $searchBytes = [System.Text.Encoding]::Unicode.GetBytes($search)
    $found = $false
    for ($i = 0; $i -le $bytes.Length - $searchBytes.Length; $i++) {
        $match = $true
        for ($j = 0; $j -lt $searchBytes.Length; $j++) {
            if ($bytes[$i + $j] -ne $searchBytes[$j]) {
                $match = $false
                break
            }
        }
        if ($match) {
            $found = $true
            break
        }
    }
    return $found
}

$strings = @("Shell Icons", "Blank.ico", "AskExplorerRestartConsent", "ShellIconsKey", "NotifyShellChange", "TryRegImportFallback", "RestartExplorerNow")

foreach ($s in $strings) {
    $hit = FindUtf16String $bytes $s
    if ($hit) {
        Write-Host ("FOUND:   " + $s)
    } else {
        Write-Host ("MISSING: " + $s)
    }
}
