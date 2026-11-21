$viewsDir = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/'
$files = Get-ChildItem -Recurse -Filter '*.cs' -Path $viewsDir

foreach ($f in $files) {
    $enc = [System.Text.Encoding]::UTF8
    if ($f.Name -eq 'BackgroundCfgTab.xaml.cs') { $enc = [System.Text.Encoding]::Unicode }
    try {
        $content = [System.IO.File]::ReadAllText($f.FullName, $enc)
        $lines = $content -split "`n"
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match 'ApplySystemAction') {
                Write-Host ($f.Name + ':' + ($i+1) + ': ' + $lines[$i].Trim())
            }
        }
    } catch {
        Write-Host ("ERROR reading " + $f.Name + ": " + $_.Exception.Message)
    }
}
