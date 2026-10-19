Write-Host "Reading App.xaml.cs..."
$content = Get-Content 'E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\App.xaml.cs' -Encoding Unicode
Write-Host "Total lines: $($content.Count)"
for ($i = 0; $i -lt $content.Count; $i++) {
    $lineNum = $i + 1
    if ($content[$i] -match "ElevationHelper|IsAdmin|admin|Admin|StartupUri|MainWindow|Dispatcher|UnhandledException|requireAdmin|asInvoker|ModernPopup|Error") {
        Write-Host "$lineNum: $($content[$i])"
    }
}
Write-Host "Done"