$exe = 'e:/Project/1 More Click/1 More Click v0.5/Portable/1MoreClick.exe'
$bytes = [System.IO.File]::ReadAllBytes($exe)

# Search for literal "\u0E25" text in the exe
$search = "\u0E25"
$searchBytes = [System.Text.Encoding]::ASCII.GetBytes($search)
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
Write-Host ("Literal '\\u0E25' in exe: " + $found)

# Search for "shortcut" ASCII
$search2 = "shortcut"
$searchBytes2 = [System.Text.Encoding]::ASCII.GetBytes($search2)
$found2 = $false
for ($i = 0; $i -le $bytes.Length - $searchBytes2.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $searchBytes2.Length; $j++) {
        if ($bytes[$i + $j] -ne $searchBytes2[$j]) {
            $match = $false
            break
        }
    }
    if ($match) { $found2 = $true; break }
}
Write-Host ("'shortcut' ASCII in exe: " + $found2)
