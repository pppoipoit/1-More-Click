$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find the pattern: Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \\\"null\\\"} -> IsOn={isOn}\");
# The bytes for \\\"null\\\" are: 5C 22 6E 75 6C 6C 5C 22
# We want to replace with \"\"null\"\" which is: 22 22 6E 75 6C 6C 22 22

$pattern = @(0x5C, 0x22, 0x6E, 0x75, 0x6C, 0x6C, 0x5C, 0x22)  # \\"null\\"
$replacement = @(0x22, 0x22, 0x6E, 0x75, 0x6C, 0x6C, 0x22, 0x22)  # ""null""

for ($i = 0; $i -lt $bytes.Length - $pattern.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found pattern at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $replacement
        $newBytes += $bytes[($i + $pattern.Length)..($bytes.Length - 1)]
        [IO.File]::WriteAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newBytes)
        Write-Host "Fixed line 2190"
        break
    }
}
if (-not $match) {
    Write-Host "Pattern not found"
}