$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw
$parts = $content -split 'private void ApplyActctrToggle\(CfgItemVm item, bool turnOn\)'
Write-Host "Parts count: $($parts.Count)"
if ($parts.Count -ge 3) {
    $newContent = $parts[0] + 'private void ApplyActctrToggle(CfgItemVm item, bool turnOn)' + $parts[2]
    Set-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Value $newContent -Encoding UTF8
    Write-Host 'Fixed!'
} else {
    Write-Host 'Could not split correctly'
}