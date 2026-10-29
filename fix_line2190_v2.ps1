$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Fix line 2190: Replace the problematic log line with a version using a variable
# Original: Log($"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"\"null\"\"} -> IsOn={isOn}");
# New: var nullStr = "null"; Log($"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? nullStr} -> IsOn={isOn}");

$oldPattern = [System.Text.Encoding]::UTF8.GetBytes('Log($"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? ""null""} -> IsOn={isOn}");')
$newPattern = [System.Text.Encoding]::UTF8.GetBytes('var nullStr = "null"; Log($"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? nullStr} -> IsOn={isOn}");')

for ($i = 0; $i -lt $bytes.Length - $oldPattern.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $oldPattern.Length; $j++) {
        if ($bytes[$i + $j] -ne $oldPattern[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $newPattern
        $newBytes += $bytes[($i + $oldPattern.Length)..($bytes.Length - 1)]
        [IO.File]::WriteAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newBytes)
        Write-Host "Fixed line 2190"
        break
    }
}
if (-not $match) {
    Write-Host "Pattern not found"
}