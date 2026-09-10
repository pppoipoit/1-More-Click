cd 'e:\Project\1 More Click\1 More Click v0.5'
"===SHADOW_SEARCH===" | Out-File -FilePath diag_shadow2.txt -Encoding utf8
Get-ChildItem -Recurse -Path 'src\1MoreClick.App' -Filter *.xaml | Sort-Object FullName | ForEach-Object {
    $lines = Get-Content $_.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'DropShadowEffect|ShadowEffect') {
            for ($j = [Math]::Max(0,$i-2); $j -lt [Math]::Min($lines.Count, $i+5); $j++) {
                ($_.FullName + ' L' + ($j+1) + ': ' + $lines[$j]) | Out-File -FilePath diag_shadow2.txt -Encoding utf8 -Append
            }
            "---" | Out-File -FilePath diag_shadow2.txt -Encoding utf8 -Append
        }
    }
}
Get-ChildItem -Recurse -Path 'src\1MoreClick.App' -Filter *.cs | Sort-Object FullName | ForEach-Object {
    $lines = Get-Content $_.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'DropShadowEffect|ShadowEffect') {
            for ($j = [Math]::Max(0,$i-2); $j -lt [Math]::Min($lines.Count, $i+10); $j++) {
                ($_.FullName + ' L' + ($j+1) + ': ' + $lines[$j]) | Out-File -FilePath diag_shadow2.txt -Encoding utf8 -Append
            }
            "---" | Out-File -FilePath diag_shadow2.txt -Encoding utf8 -Append
        }
    }
}
"DONE" | Out-File -FilePath diag_shadow2.txt -Encoding utf8 -Append