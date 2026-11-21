$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

$old = 'var confirmed = ModernPopup.Confirm(' + [char]10 +
       '                Window.GetWindow(this),' + [char]10 +
       '                "Restart Explorer now?",' + [char]10 +
       '                "ลูกศร Shortcut เปลี่ยนแล้ว แต่ต้อง Restart Explorer ถึงจะเห็นผลทันที\\n" +' + [char]10 +
       '                "หน้าต่างโฟลเดอร์ที่เปิดอยู่จะปิดหมด\\n\\n" +' + [char]10 +
       '                "Restart เดี๋ยวนี้ไหม? (ถ้าไม่ ก็ Restart คราวหน้าก็ได้)"' + [char]10 +
       '            );'

$new = 'var confirmed = ModernPopup.Confirm(' + [char]10 +
       '                Window.GetWindow(this),' + [char]10 +
       '                "Restart Explorer now?",' + [char]10 +
       '                "ลูกศร Shortcut เปลี่ยนแล้ว แต่ต้อง Restart Explorer ถึงจะเห็นผลทันที\\n" +' + [char]10 +
       '                "หน้าต่างโฟลเดอร์ที่เปิดอยู่จะปิดหมด\\n\\n" +' + [char]10 +
       '                "Restart เดี๋ยวนี้ไหม? (ถ้าไม่ ก็ Restart คราวหน้าก็ได้)",' + [char]10 +
       '                "Restart เดี๋ยวนี้", "เอาไว้คราวหน้า"' + [char]10 +
       '            );'

if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    Write-Host "Replaced ModernPopup.Confirm call"
} else {
    Write-Host "WARNING: ModernPopup.Confirm call not found exactly"
    # Find the pattern
    $idx = $content.IndexOf('ModernPopup.Confirm(')
    if ($idx -ge 0) {
        Write-Host ("Found at index " + $idx)
        Write-Host ($content.Substring($idx, 500))
    }
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done fixing Confirm call"
