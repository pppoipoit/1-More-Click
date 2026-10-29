@echo off
set "SRC=e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
powershell -version 2 -Command "$c=[IO.File]::ReadAllText('%SRC%'); $lines=$c.Split(\"`r`n\"); for($i=2890;$i -lt 2980 -and $i -lt $lines.Count;$i++){ ('{0}: {1}' -f ($i+1), $lines[$i]) }"