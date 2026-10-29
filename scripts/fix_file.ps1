$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::Unicode)
$c = $c -replace '\\\\"CHECKED\\\\"', '"CHECKED"'
$c = $c -replace '\\\\"UNCHECKED\\\\"', '"UNCHECKED"'
$c = $c -replace '\\\\"ON\\\\"', '"ON"'
$c = $c -replace '\\\\"OFF\\\\"', '"OFF"'
$c = $c -replace '\\\\"\\\\\\\\; \\\\"', '"\\; "'
$c = $c -replace 'var line = \\$"\{DateTime\.Now:yyyy-MM-dd HH:mm:ss\.fff\} \{message\}"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'
# Remove leftover DebugActctrLog Requested state line
$c = $c -replace 'DebugActctrLog\$\"Requested state: \{\(turnOn \? \"ON/enabled\" : \"OFF/disabled\"\)\}\"\);\r\n\s*', ''
# Remove garbage lines (empty braces)
$c = $c -replace '\}\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*try', 'try'
[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $c, [Text.Encoding]::Unicode)
Write-Host 'Done'