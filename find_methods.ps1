$lines = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
for($i=0;$i -lt $lines.Count;$i++) {
    if($lines[$i] -match 'private bool ComputeActctrIsOn|private void ApplyActctrToggle') {
        Write-Host ("{0}: {1}" -f ($i+1), $lines[$i].Trim())
    }
}