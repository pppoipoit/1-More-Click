$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Fix line 2834: string.Join(; , failures) -> string.Join("; ", failures)
$old1 = [System.Text.Encoding]::UTF8.GetBytes('string.Join(; , failures)')
$new1 = [System.Text.Encoding]::UTF8.GetBytes('string.Join("; ", failures)')

for ($i = 0; $i -lt $bytes.Length - $old1.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $old1.Length; $j++) {
        if ($bytes[$i + $j] -ne $old1[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $new1
        $newBytes += $bytes[($i + $old1.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed first string.Join"
        break
    }
}

# Fix line 2835: same pattern
for ($i = 0; $i -lt $bytes.Length - $old1.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $old1.Length; $j++) {
        if ($bytes[$i + $j] -ne $old1[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found second at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $new1
        $newBytes += $bytes[($i + $old1.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed second string.Join"
        break
    }
}

# Fix line 4: DebugActctrLog($"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}");
# The pattern is: \"ON/enabled\" -> should be ""ON/enabled""
$old2 = [System.Text.Encoding]::UTF8.GetBytes('(turnOn ? "ON/enabled" : "OFF/disabled")')
$new2 = [System.Text.Encoding]::UTF8.GetBytes('(turnOn ? ""ON/enabled"" : ""OFF/disabled"")')

for ($i = 0; $i -lt $bytes.Length - $old2.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $old2.Length; $j++) {
        if ($bytes[$i + $j] -ne $old2[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found turnOn pattern at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $new2
        $newBytes += $bytes[($i + $old2.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed turnOn pattern"
        break
    }
}

[IO.File]::WriteAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $bytes)
Write-Host "All fixes applied"