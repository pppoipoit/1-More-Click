Write-Host "extract styles section"
$s = [IO.File]::ReadAllText("src\1MoreClick.App\Resources\Styles.xaml")
$lines = $s -split "`r`n"
Write-Host "total lines = $($lines.Count)"
$lines[160..260] | Out-File styles_part1.txt -Encoding utf8
$lines[260..360] | Out-File styles_part2.txt -Encoding utf8
Write-Host "written"
