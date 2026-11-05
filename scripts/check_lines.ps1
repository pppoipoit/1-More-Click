$content = Get-Content "e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs" -Encoding Unicode -Raw
$lines = $content.Split([char]0x0A)
$total = $lines.Count
Write-Host ("Total lines: " + $total)
for ($i = 2810; $i -le 2820; $i++) {
    if ($i -lt $total) {
        Write-Host ("Line " + $i + ": " + $lines[$i])
    }
}