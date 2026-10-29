$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# The exact pattern: "security" + CRLF + 5 spaces + CRLF + 8 spaces + "private void LoadActctrState"
$old = "security\"\r\n     \r\n        private void LoadActctrState"
$new = "security\"\r\n                });\r\n            }\r\n            return specs;\r\n        }\r\n\r\n        private void LoadActctrState"
if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host "Fixed missing braces in CaptureReviveSpecs"
} else {
    Write-Host "Pattern not found"
}