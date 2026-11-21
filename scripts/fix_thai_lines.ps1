$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"

# Replace lines 847-849 (indices 846-848)
# Line 847: return turnOn
# Line 848: ? "\u0E25..." (Thai escape sequences)
# Line 849: : "\u0E25..." (Thai escape sequences)

$lines[846] = '                    return turnOn'
$lines[847] = '                        ? "Shortcut arrow will disappear/return after logoff or restart (or click Restart Explorer now)"'
$lines[848] = '                        : "Shortcut arrow will return after logoff or restart (or click Restart Explorer now)"'

$content = $lines -join "`n"
[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Replaced lines 847-849 with English text"
