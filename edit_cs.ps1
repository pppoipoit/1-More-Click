Set-Location 'e:\Project\1 More Click\1 More Click v0.5'

$path2 = 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
$content2 = Get-Content $path2 -Raw -Encoding Unicode

# Replace DropShadowEffect Opacity = 0.3, -> 0.15, (comma = unique to DropShadowEffect context)
$content2 = $content2 -replace 'Opacity = 0\.3,', 'Opacity = 0.15,'
Set-Content -Path $path2 -Value $content2 -Encoding Unicode

# Verify
"===VERIFY BackgroundCfgTab.xaml.cs===" | Out-File -FilePath verify_cs.txt -Encoding utf8
$verify2 = Get-Content $path2
for ($i = 0; $i -lt $verify2.Count; $i++) {
    if ($verify2[$i] -match 'Opacity = 0\.15,|DropShadowEffect') {
        ($path2 + ' L' + ($i+1) + ': ' + $verify2[$i]) | Out-File -FilePath verify_cs.txt -Encoding utf8 -Append
    }
}
"===VERIFY DONE===" | Out-File -FilePath verify_cs.txt -Encoding utf8 -Append