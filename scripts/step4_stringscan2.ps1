Write-Host "=== Step 4: New-code presence proof (UTF-16 string scan of deployed exe) ==="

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

# Canonical Thai strings from P1 (using Unicode escapes to avoid encoding issues)
$title = "\u0E1B\u0E31\u0E07\u0E17\u0E35\u0E48\u0E04\u0E32\u0E14\u0E42\u0E17\u0E23\u0E41\u0E25\u0E30\u0E1E\u0E34\u0E21\u0E1E\u0E4C\u0E01\u0E32\u0E23\u0E17\u0E35\u0E48\u0E01\u0E25\u0E31\u0E19\u0E17\u0E35\u0E48\u0E44\u0E14\u0E49"
$lnkArrowMsg = "\u0E25\u0E39\u0E01\u0E23\u0E31\u0E1A shortcut \u0E17\u0E35\u0E48\u0E1E\u0E32\u0E2B\u0E19\u0E31\u0E07\u0E17\u0E35\u0E48\u0E42\u0E25\u0E22\u0E32\u0E23\u0E22\u0E4C\u0E23\u0E31\u0E1A\u0E17\u0E32\u0E07 logoff \u0E41\u0E25\u0E30 restart \u0E02\u0E32\u0E22\u0E07\u0E32\u0E19 (\u0E17\u0E35\u0E48\u0E01\u0E31\u0E19 Restart Explorer \u0E2A\u0E32\u0E02\u0E32\u0E27\u0E01\u0E35\u0E22)"
$ctxMsg = "\u0E21\u0E2B\u0E19\u0E31\u0E07\u0E17\u0E35\u0E48\u0E40\u0E15\u0E23\u0E32\u0E22\u0E23\u0E32\u0E22\u0E43\u0E2B\u0E25\u0E17\u0E35\u0E48\u0E41\u0E2A\u0E07\u0E27\u0E31\u0E12\u0E19\u0E49\u0E32\u0E19\u0E17\u0E35\u0E48 restart Explorer"
$uacMsg = "\u0E01\u0E23\u0E21\u0E17\u0E32\u0E07 UAC \u0E41\u0E25\u0E30 restart \uE02\u0E32\u0E22\u0E07\u0E32\u0E19\u0E17\u0E35\u0E48\u0E40\u0E02\u0E49\u0E32\u0E21\u0E23\u0E39\u0E49\u0E17\u0E32\u0E07"
$btnRestart = "Restart Explorer \u0E2A\u0E32\u0E02\u0E32\u0E27\u0E01\u0E35\u0E22"
$btnLater = "\u0E44\u0E21\u0E48\u0E44\u0E14\u0E49 (\u0E40\u0E25\u0E48\u0E19\u0E48\u0E32\u0E22/restart \u0E2A\u0E32\u0E27\u0E01\u0E35\u0E22)"
$hint = "\u0E23\u0E32\u0E22\u0E17\u0E35\u0E48 soft refresh \u0E41\u0E25\u0E30\u0E17\u0E35\u0E48\u0E17\u0E32\u0E07 \u0E44\u0E14\uE49\u0E40\uE02\uE49\uE32\uE21\u0E23\u0E39\uE49\uE17\u0E32\u0E07 \u0E48\u0E21\u0E01\u0E31\u0E1A\u0E17\u0E35\u0E48\u0E02\uE32\uE22\u0E07\uE32\uE19 \u0E2A\u0E48\u0E27\u0E19\u0E40\uE25\uE48\u0E19\u0E17\u0E35\u0E48\u0E01\uE25\uE38\uE21\u0E19\u0E39\u0E49\u0E01\uE35\u0E22\u0E19\u0E49\u0E33\u0E14\u0E49\u0E19\u0E49\u0E2D\u0E22\u0E01\uE35\u0E22\u0E40\uE25\uE48\u0E19 restart"

$strings = @(
    ("Shell Icons", "Shell Icons"),
    ("Blank.ico", "Blank.ico"),
    ("%ProgramData%", "%ProgramData%"),
    ("29", "29"),
    ("ExpandString", "ExpandString"),
    ("Dialog title (Thai)", $title),
    ("lnk_arrow msg (Thai)", $lnkArrowMsg),
    ("ctx_classic msg (Thai)", $ctxMsg),
    ("Button 'Restart Explorer...' (Thai)", $btnRestart),
    ("Button 'Later' (Thai)", $btnLater),
    ("RestartExplorerNow method", "RestartExplorerNow"),
    ("TryClearIconCache method", "TryClearIconCache"),
    ("ShowAggregatedApplyNotice method", "ShowAggregatedApplyNotice"),
    ("ApplySystemAction return", "ApplySystemAction(string action, bool isOn)"),
    ("WOW6432Node (should be ABSENT)", "WOW6432Node"),
    ("IsShortcut (should be ABSENT)", "IsShortcut"),
    ("lnk_arrow_off catalog id", "lnk_arrow_off")
)

$allFound = $true
foreach ($entry in $strings) {
    $name = $entry[0]
    $search = $entry[1]
    $hit = FindUtf16String $bytes $search
    if ($hit) {
        Write-Host ("FOUND:   " + $name)
    } else {
        Write-Host ("MISSING: " + $name)
        $allFound = $false
    }
}

# Check for U+FFFD (replacement character / mojibake marker)
$ufffdBytes = [System.Text.Encoding]::Unicode.GetBytes([char]0xFFFD)
$hasUfffd = $false
for ($i = 0; $i -le $bytes.Length - $ufffdBytes.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $ufffdBytes.Length; $j++) {
        if ($bytes[$i + $j] -ne $ufffdBytes[$j]) {
            $match = $false
            break
        }
    }
    if ($match) { $hasUfffd = $true; break }
}

Write-Host ""
if ($hasUfffd) {
    Write-Host "MOJIBAKE DETECTED: U+FFFD found in exe!"
    $allFound = $false
} else {
    Write-Host "No U+FFFD (mojibake) markers found - GOOD"
}

Write-Host ""
if ($allFound) {
    Write-Host "ALL STRING CHECKS PASSED"
} else {
    Write-Host "SOME STRING CHECKS FAILED"
}
