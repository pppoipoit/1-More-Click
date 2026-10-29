$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$oldPattern = @(0x22, 0x29, 0x7D, 0x29, 0x22, 0x29, 0x3B)
$newPattern = @(0x22, 0x29, 0x7D, 0x29, 0x3B)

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
        Write-Host "Fixed line 2773"
        break
    }
}
if (-not $match) { Write-Host "Pattern not found" }