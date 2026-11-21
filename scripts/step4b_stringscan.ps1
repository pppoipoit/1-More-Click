Write-Host "=== STEP 4b: String constant scan of deployed exe ==="

$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
$bytes = [System.IO.File]::ReadAllBytes($exe)

function FindUtf16String($bytes, $search) {
    $searchBytes = [System.Text.Encoding]::Unicode.GetBytes($search)
    for ($i = 0; $i -le $bytes.Length - $searchBytes.Length; $i++) {
        $match = $true
        for ($j = 0; $j -lt $searchBytes.Length; $j++) {
            if ($bytes[$i + $j] -ne $searchBytes[$j]) {
                $match = $false
                break
            }
        }
        if ($match) { return $true }
    }
    return $false
}

$strings = @(
    "Shell Icons",           # registry key path
    "Blank.ico",             # blank icon filename
    "%ProgramData%",         # environment variable path
    "29",                    # value name
    "ExpandString",          # value type
    "Restart Explorer now?", # dialog title
    "WOW6432Node",           # should NOT be present (bitness-safe)
    "IsShortcut",            # old HKCU value - should NOT be present
    "lnk_arrow_off"          # catalog id
)

foreach ($s in $strings) {
    $hit = FindUtf16String $bytes $s
    $status = if ($hit) { "FOUND" } else { "MISSING" }
    Write-Host ($status + ": " + $s)
}

# Verify WOW6432Node and IsShortcut are NOT present (bitness-safe, no old path)
$hasWow64 = FindUtf16String $bytes "WOW6432Node"
$hasIsShortcut = FindUtf16String $bytes "IsShortcut"
Write-Host ""
Write-Host "=== Negative checks (should be ABSENT) ==="
Write-Host ("WOW6432Node present: " + $hasWow64 + " (should be False)")
Write-Host ("IsShortcut present: " + $hasIsShortcut + " (should be False)")
