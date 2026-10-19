Write-Host "Reading App.xaml.cs..."
$content = Get-Content 'E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\App.xaml.cs' -Encoding Unicode
Write-Host "Total lines: $($content.Count)"
for ($i = 0; $i -lt $content.Count; $i++) {
    $line = $content[$i]
    if ($line -match "ElevationHelper|IsAdmin|admin|Admin|StartupUri|MainWindow|Dispatcher|UnhandledException|asInvoker|ModernPopup|Error") {
        Write-Host ($lineNum = $i + 1) ": $line"
    }
}
Write-Host "Done"