# B33 verify: Thai strings intact after UTF-16 round-trip
$path = 'e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
$c = [System.IO.File]::ReadAllText($path)
Write-Output ('Has ตกลง: ' + $c.Contains([char]0x0E15 + [string][char]0x0E01 + [char]0x0E25 + [char]0x0E07))
Write-Output ('Has ยกเลิก: ' + $c.Contains([char]0x0E22 + [string][char]0x0E01 + [char]0x0E40 + [char]0x0E25 + [char]0x0E34 + [char]0x0E01))
$bytes = [System.IO.File]::ReadAllBytes($path)
Write-Output ('BOM: ' + $bytes[0].ToString('X2') + ' ' + $bytes[1].ToString('X2'))
