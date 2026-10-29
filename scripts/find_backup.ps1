$c = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\backups\BackgroundCfgTab.xaml.cs_20261027_1730.bak')
$i = $c.IndexOf('private void ApplySecurityMaintenanceToggle')
Write-Host 'Index: ' + $i
if($i -ge 0) {
    # Find the end of the method
    $next = $c.IndexOf('private void ', $i + 1)
    if($next -lt 0) { $next = $c.Length }
    $method = $c.Substring($i, $next - $i)
    Write-Host $method
}