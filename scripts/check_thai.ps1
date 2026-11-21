$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find lines with Thai characters (Unicode range 0x0E00-0x0E7F)
$lines = $content -split "`n"
for ($i = 0; $i -lt $lines.Count; $i++) {
    $hasThai = $false
    foreach ($c in $lines[$i].ToCharArray()) {
        $val = [int][char]$c
        if ($val -ge 0x0E00 -and $val -le 0x0E7F) {
            $hasThai = $true
            break
        }
    }
    if ($hasThai) {
        Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i])
    }
}
