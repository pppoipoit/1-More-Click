$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
# Fix the escaped quotes issue at line 100
$content = $content -replace 'Log\(\$\"\[LOAD\] actctr_off: fallback HideSCAHealth=\{hideRaw \?\? \\\\\\\"null\\\\\\\"\} -> IsOn=\{isOn\}\"\)\;', 'Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");'
[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
Write-Host "Fixed line 100"