cd 'e:\Project\1 More Click\1 More Click v0.5'
"===SHADOW_SEARCH===" | Out-File -FilePath diag_shadow_out.txt -Encoding utf8
Get-ChildItem -Recurse -Path 'src\1MoreClick.App' -Filter *.xaml | Sort-Object FullName | ForEach-Object {
    $lines = Get-Content $_.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'DropShadowEffect|ShadowEffect') {
            ($_.FullName + ' L' + ($i+1) + ': ' + $lines[$i]) | Out-File -FilePath diag_shadow_out.txt -Encoding utf8 -Append
        }
    }
}
Get-ChildItem -Recurse -Path 'src\1MoreClick.App' -Filter *.cs | Sort-Object FullName | ForEach-Object {
    $lines = Get-Content $_.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'DropShadowEffect|ShadowEffect') {
            ($_.FullName + ' L' + ($i+1) + ': ' + $lines[$i]) | Out-File -FilePath diag_shadow_out.txt -Encoding utf8 -Append
        }
    }
}
"DONE" | Out-File -FilePath diag_shadow_out.txt -Encoding utf8 -Append