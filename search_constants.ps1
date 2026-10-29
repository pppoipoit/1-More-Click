$c = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for ($i = 0; $i -lt $c.Count; $i++) {
    if ($c[$i] -match 'ActctrNotifBaseKey|ActctrNotifValueName|ActctrPolicyKey|ActctrValueName|ActctrSubChannelKeys|SecurityMaintenanceChecksBase') {
        Write-Host ("{0}: {1}" -f ($i+1), $c[$i].Trim())
    }
}