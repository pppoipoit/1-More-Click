$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$i = $c.IndexOf('private void ApplySecurityMaintenanceToggle')
Write-Host 'Index: ' + $i
if($i -ge 0) {
    Write-Host $c.Substring($i, [Math]::Min(200, $c.Length - $i))
}