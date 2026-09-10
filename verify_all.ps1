Set-Location 'e:\Project\1 More Click\1 More Click v0.5'
"===POST-EDIT VERIFY ALL DropShadowEffect===" | Out-File -FilePath verify_all.txt -Encoding utf8
Get-ChildItem -Recurse -Path src\1MoreClick.App -Filter *.xaml | Sort-Object FullName | ForEach-Object {
    $lines = Get-Content $_.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'DropShadowEffect') {
            ($_.FullName + ' L' + ($i+1) + ': [' + $lines[$i].Trim() + ']') | Out-File -FilePath verify_all.txt -Encoding utf8 -Append
        }
    }
}
Get-ChildItem -Recurse -Path src\1MoreClick.App -Filter *.cs | Sort-Object FullName | ForEach-Object {
    $lines = Get-Content $_.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'DropShadowEffect') {
            ($_.FullName + ' L' + ($i+1) + ': [' + $lines[$i].Trim() + ']') | Out-File -FilePath verify_all.txt -Encoding utf8 -Append
        }
    }
}
"===DONE===" | Out-File -FilePath verify_all.txt -Encoding utf8 -Append