@echo off
set "SRC=e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
set "DST=e:\temp\BackgroundCfgTab.xaml.cs"

copy "%SRC%" "%DST%"

powershell -version 2 -Command "$c = [IO.File]::ReadAllText('%DST%', [Text.Encoding]::Unicode); $c = $c -replace '\\\\\"CHECKED\\\\\"', '\"CHECKED\"'; $c = $c -replace '\\\\\"UNCHECKED\\\\\"', '\"UNCHECKED\"'; $c = $c -replace '\\\\\"ON\\\\\"', '\"ON\"'; $c = $c -replace '\\\\\"OFF\\\\\"', '\"OFF\"'; $c = $c -replace '\\\\\"\\\\\\\\; \\\\\"', '\"\\; \"'; $c = $c -replace 'var line = \\$"\{DateTime\.Now:yyyy-MM-dd HH:mm:ss\.fff\} \{message\}"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'; $c = $c -replace 'DebugActctrLog\$\"Requested state: \{\(turnOn \? \"ON/enabled\" : \"OFF/disabled\"\)\}\"\);\r\n\s*', ''; $c = $c -replace '\}\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*try', 'try'; [IO.File]::WriteAllText('%DST%', $c, [Text.Encoding]::Unicode); Write-Host 'Fixed temp file'"

copy "%DST%" "%SRC%"
echo Done