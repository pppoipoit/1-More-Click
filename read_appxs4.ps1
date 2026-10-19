Write-Host "Reading App.xaml.cs lines 35-60..."
$content = Get-Content 'E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\App.xaml.cs' -Encoding Unicode
for ($i = 34; $i -lt 55; $i++) {
    $line = $content[$i]
    Write-Host ($i + 1) ": $line"
}
Write-Host "Done"