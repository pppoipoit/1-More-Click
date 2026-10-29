$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Fix line 2834: \\"; \\" -> "; "
$pattern1 = @(0x5C, 0x22, 0x3B, 0x20, 0x5C, 0x22)  # \"; \"
$replacement1 = @(0x3B, 0x20)  # ; 

for ($i = 0; $i -lt $bytes.Length - $pattern1.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern1.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern1[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found pattern1 at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $replacement1
        $newBytes += $bytes[($i + $pattern1.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed line 2834"
        break
    }
}

# Fix line 2835: same pattern
for ($i = 0; $i -lt $bytes.Length - $pattern1.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern1.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern1[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found pattern1 at offset $i (second)"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $replacement1
        $newBytes += $bytes[($i + $pattern1.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed line 2835"
        break
    }
}

# Fix line 2847: $\"{...}\" -> ${...}
$pattern2 = @(0x5C, 0x22, 0x3B)  # \";
$replacement2 = @(0x3B)  # ;

for ($i = 0; $i -lt $bytes.Length - $pattern2.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern2.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern2[$j]) { $match = $false; break }
    }
    if ($match) {
        # Check if this is the specific pattern in DebugActctrLog
        $ctx = [System.Text.Encoding]::UTF8.GetString($bytes[($i-20)..($i+5)])
        if ($ctx -match 'DateTime\.Now') {
            Write-Host "Found pattern2 at offset $i"
            $newBytes = @()
            $newBytes += $bytes[0..($i-1)]
            $newBytes += $replacement2
            $newBytes += $bytes[($i + $pattern2.Length)..($bytes.Length - 1)]
            $bytes = $newBytes
            Write-Host "Fixed line 2847"
            break
        }
    }
}

# Fix line 4: DebugActctrLog($"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}");
# The pattern is: \"ON/enabled\" -> should be ""ON/enabled""
$pattern3 = @(0x5C, 0x22, 0x4F, 0x4E, 0x2F, 0x65, 0x6E, 0x61, 0x62, 0x6C, 0x65, 0x64, 0x5C, 0x22)  # \"ON/enabled\"
$replacement3 = @(0x22, 0x22, 0x4F, 0x4E, 0x2F, 0x65, 0x6E, 0x61, 0x62, 0x6C, 0x65, 0x64, 0x22, 0x22)  # ""ON/enabled""

for ($i = 0; $i -lt $bytes.Length - $pattern3.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern3.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern3[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found pattern3 at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $replacement3
        $newBytes += $bytes[($i + $pattern3.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed \"ON/enabled\""
        break
    }
}

# Fix \"OFF/disabled\"
$pattern4 = @(0x5C, 0x22, 0x4F, 0x46, 0x46, 0x2F, 0x64, 0x69, 0x73, 0x61, 0x62, 0x6C, 0x65, 0x64, 0x5C, 0x22)  # \"OFF/disabled\"
$replacement4 = @(0x22, 0x22, 0x4F, 0x46, 0x46, 0x2F, 0x64, 0x69, 0x73, 0x61, 0x62, 0x6C, 0x65, 0x64, 0x22, 0x22)  # ""OFF/disabled""

for ($i = 0; $i -lt $bytes.Length - $pattern4.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern4.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern4[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found pattern4 at offset $i"
        $newBytes = @()
        $newBytes += $bytes[0..($i-1)]
        $newBytes += $replacement4
        $newBytes += $bytes[($i + $pattern4.Length)..($bytes.Length - 1)]
        $bytes = $newBytes
        Write-Host "Fixed \"OFF/disabled\""
        break
    }
}

[IO.File]::WriteAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $bytes)
Write-Host "All fixes applied"