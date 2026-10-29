$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Remove the duplicate section: from second LoadActctrState (115982) to second CaptureReviveSpecs (222550)
$newContent = $content.Substring(0, 115982) + $content.Substring(222550)
[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
Write-Host "Removed duplicate section (107KB)"
Write-Host "New file length: $($newContent.Length)"