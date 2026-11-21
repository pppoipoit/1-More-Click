$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
$bytes = [System.IO.File]::ReadAllBytes($exe)

# Search for English strings that should be in the exe
$searchStrings = @("shortcut", "Restart Explorer", "lnk_arrow_off", "Shell Icons", "Blank.ico", "WM_SETTINGCHANGE")

foreach ($s in $searchStrings) {
    $searchBytes = [System.Text.Encoding]::Unicode.GetBytes($s)
    $found = $false
    for ($i = 0; $i -le $bytes.Length - $searchBytes.Length; $i++) {
        $match = $true
        for ($j = 0; $j -lt $searchBytes.Length; $j++) {
            if ($bytes[$i + $j] -ne $searchBytes[$j]) {
                $match = $false
                break
            }
        }
        if ($match) { $found = $true; break }
    }
    if ($found) {
        Write-Host ("FOUND: " + $s)
    } else {
        Write-Host ("MISSING: " + $s)
    }
}
