$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find ModernPopup.Confirm( call
$idx = $content.IndexOf('ModernPopup.Confirm(')
if ($idx -lt 0) { Write-Host "ERROR: ModernPopup.Confirm not found"; exit 1 }

# Find the matching closing ); 
$startIdx = $idx
$parenCount = 0
$inString = $false
$escaped = $false
$endIdx = -1

for ($i = $startIdx; $i -lt $content.Length; $i++) {
    $c = $content[$i]
    if ($escaped) { $escaped = $false; continue }
    if ($c -eq '`') { $escaped = $true; continue }
    if ($c -eq '"' -and -not $escaped) { $inString = -not $inString; continue }
    if (-not $inString) {
        if ($c -eq '(') { $parenCount++ }
        elseif ($c -eq ')') {
            $parenCount--
            if ($parenCount -eq 0) {
                $endIdx = $i + 1
                break
            }
        }
    }
}

if ($endIdx -lt 0) { Write-Host "ERROR: Could not find end of Confirm call"; exit 1 }

$oldCall = $content.Substring($startIdx, $endIdx - $startIdx)
Write-Host ("Old call: " + $oldCall.Substring(0, [Math]::Min(200, $oldCall.Length)))

$newCall = 'ModernPopup.Confirm(' + [char]10 +
           '                Window.GetWindow(this),' + [char]10 +
           '                "Restart Explorer now?",' + [char]10 +
           '                "ลูกศร Shortcut เปลี่ยนแล้ว แต่ต้อง Restart Explorer ถึงจะเห็นผลทันที\\n" +' + [char]10 +
           '                "หน้าต่างโฟลเดอร์ที่เปิดอยู่จะปิดหมด\\n\\n" +' + [char]10 +
           '                "Restart เดี๋ยวนี้ไหม? (ถ้าไม่ ก็ Restart คราวหน้าก็ได้)",' + [char]10 +
           '                "Restart เดี๋ยวนี้", "เอาไว้คราวหน้า"' + [char]10 +
           '            )'

$content = $content.Substring(0, $startIdx) + $newCall + $content.Substring($endIdx)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing Confirm call (v2)"
