$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$idx = $content.IndexOf("LoadShortcutArrowState")
if ($idx -ge 0) {
    Write-Host ("Found LoadShortcutArrowState at index " + $idx)
    $snippet = $content.Substring($idx, 600)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($snippet)
    for ($i = 0; $i -lt $snippet.Length; $i++) {
        $c = $snippet[$i]
        $b = [System.Text.Encoding]::UTF8.GetBytes($c.ToString())
        if ($b.Length -gt 1) {
            Write-Host ("  CHAR[" + $i + "] U+" + ([int][char]$c).ToString("X4") + " = '" + $c + "' (multi-byte UTF-8: " + ($b -join ",") + ")")
        }
    }
    Write-Host "---SNIPPET---"
    Write-Host $snippet
    Write-Host "---END---"
} else {
    Write-Host "LoadShortcutArrowState not found at all"
}
