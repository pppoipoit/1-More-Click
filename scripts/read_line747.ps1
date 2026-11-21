$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"
for ($i = 745; $i -le 749; $i++) {
    if ($i -lt $lines.Count) {
        $line = $lines[$i]
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($line)
        Write-Host ("LINE " + ($i+1) + " (" + $bytes.Length + " bytes): " + $line)
        Write-Host ("  HEX: " + ($bytes | ForEach-Object { $_.ToString("X2") }) -join " ")
    }
}
