Set-Location 'e:\Project\1 More Click\1 More Click v0.5'

# --- Styles.xaml (UTF-16 LE) ---
$path1 = 'src\1MoreClick.App\Resources\Styles.xaml'
$content1 = Get-Content $path1 -Raw -Encoding Unicode

# 5 replacements — each unique by ShadowDepth/BlurRadius/Color combo
$content1 = $content1 -replace 'ShadowDepth="4" BlurRadius="10" Color="#20000000" Opacity="0\.5"', 'ShadowDepth="4" BlurRadius="10" Color="#20000000" Opacity="0.25"'
$content1 = $content1 -replace 'ShadowDepth="3" BlurRadius="6" Color="#20000000" Opacity="0\.5"', 'ShadowDepth="3" BlurRadius="6" Color="#20000000" Opacity="0.25"'
$content1 = $content1 -replace 'ShadowDepth="1" BlurRadius="2" Color="#20000000" Opacity="0\.5"', 'ShadowDepth="1" BlurRadius="2" Color="#20000000" Opacity="0.25"'
$content1 = $content1 -replace 'ShadowDepth="1" BlurRadius="2" Color="#30000000" Opacity="1"', 'ShadowDepth="1" BlurRadius="2" Color="#30000000" Opacity="0.5"'
$content1 = $content1 -replace 'ShadowDepth="2" BlurRadius="6" Color="#18000000" Opacity="1"', 'ShadowDepth="2" BlurRadius="6" Color="#18000000" Opacity="0.5"'

Set-Content -Path $path1 -Value $content1 -Encoding Unicode

# --- BackgroundCfgTab.xaml.cs (UTF-16 LE) ---
$path2 = 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
$content2 = Get-Content $path2 -Raw -Encoding Unicode

# Replace DropShadowEffect Opacity inside code-behind
$content2 = $content2 -replace 'Opacity = 0\.3,\s*Direction = 315', 'Opacity = 0.15,' + "`r`n                    Direction = 315"

Set-Content -Path $path2 -Value $content2 -Encoding Unicode

# --- Verify ---
"===VERIFY Styles.xaml===" | Out-File -FilePath verify_shadow.txt -Encoding utf8
$verify1 = Get-Content $path1
for ($i = 0; $i -lt $verify1.Count; $i++) {
    if ($verify1[$i] -match 'DropShadowEffect.*Opacity') {
        ($path1 + ' L' + ($i+1) + ': ' + $verify1[$i]) | Out-File -FilePath verify_shadow.txt -Encoding utf8 -Append
    }
}
"===VERIFY BackgroundCfgTab.xaml.cs===" | Out-File -FilePath verify_shadow.txt -Encoding utf8 -Append
$verify2 = Get-Content $path2
for ($i = 0; $i -lt $verify2.Count; $i++) {
    if ($verify2[$i] -match 'Opacity = 0\.15,') {
        ($path2 + ' L' + ($i+1) + ': ' + $verify2[$i]) | Out-File -FilePath verify_shadow.txt -Encoding utf8 -Append
    }
}
"===VERIFY DONE===" | Out-File -FilePath verify_shadow.txt -Encoding utf8 -Append