$content = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::Unicode)

# Remove the leftover DebugActctrLog Requested state line and garbage
$content = $content -replace "DebugActctrLog\(\$\\\"Requested state: \{\(turnOn \? \\\"ON/enabled\\\" : \\\"OFF/disabled\\\"\)\}\\\"\\);\r\n\s*", ""

# Remove the garbage lines (empty braces, etc.)
$content = $content -replace "\}\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*\{\r\n\s*try", "try"

# Fix the DebugActctrLog method string interpolation
$content = $content -replace 'var line = \\$\\\"\\{DateTime\\.Now:yyyy-MM-dd HH:mm:ss\\.fff\\} \\{message\\}\\\"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'

[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [Text.Encoding]::Unicode)
Write-Host 'Done'