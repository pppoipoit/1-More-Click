$base = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/'
$files = @(
    'BackgroundCfgTab.xaml.cs',
    'BackgroundCfgTab.Apply.Security.cs',
    'BackgroundCfgTab.Apply.System.cs',
    'BackgroundCfgTab.Apply.Wu.cs',
    'BackgroundCfgTab.Handlers.cs',
    'BackgroundCfgTab.Lazarus.cs',
    'BackgroundCfgTab.Render.cs'
)

$patterns = 'NotifyExplorerRestartIfNeeded|MarkExplorerShellChanged|_explorerShellChanged'

foreach ($file in $files) {
    $path = Join-Path $base $file
    $enc = [System.Text.Encoding]::UTF8
    if ($file -eq 'BackgroundCfgTab.xaml.cs') { $enc = [System.Text.Encoding]::Unicode }
    
    try {
        $content = [System.IO.File]::ReadAllText($path, $enc)
        $lines = $content -split "`n"
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match $patterns) {
                Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
            }
        }
    } catch {
        $errMsg = $_.Exception.Message
        Write-Host ("ERROR reading " + $file + ": " + $errMsg)
    }
}
