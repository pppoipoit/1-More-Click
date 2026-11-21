$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"
foreach ($lineNum in @(378, 753, 969)) {
    if ($lineNum -le $lines.Count) {
        $line = $lines[$lineNum - 1]
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($line)
        Write-Host ("LINE " + $lineNum + " (" + $bytes.Length + " bytes):")
        Write-Host ("  Content: [" + $line + "]")
        Write-Host ("  Ends with CR: " + ($line.EndsWith("`r")))
        Write-Host ("  Ends with LF: " + ($line.EndsWith("`n")))
    }
}
