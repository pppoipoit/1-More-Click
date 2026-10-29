$bytes = [IO.File]::ReadAllBytes('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find the method start
$pattern = [System.Text.Encoding]::UTF8.GetBytes('private bool ComputeActctrIsOn()')
for ($i = 0; $i -lt $bytes.Length - $pattern.Length; $i++) {
    $match = $true
    for ($j = 0; $j -lt $pattern.Length; $j++) {
        if ($bytes[$i + $j] -ne $pattern[$j]) { $match = $false; break }
    }
    if ($match) {
        Write-Host "Found at offset $i"
        # Show surrounding bytes
        $ctx = [System.Text.Encoding]::UTF8.GetString($bytes[($i-20)..($i+50)])
        Write-Host "Context: $ctx"
        break
    }
}