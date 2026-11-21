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

$patterns = 'BroadcastSettingChange|MarkExplorerShellChanged|ShortcutArrowKey|RefreshExplorer|ClassicCtxKey|ClassicCtxClsidParent|ClassicCtxClsidName'

foreach ($file in $files) {
    $path = Join-Path $base $file
    $enc = [System.Text.Encoding]::Unicode
    if ($file -eq 'BackgroundCfgTab.xaml.cs') { $enc = [System.Text.Encoding]::Unicode }
    else { $enc = [System.Text.Encoding]::UTF8 }
    
    try {
        $content = [System.IO.File]::ReadAllText($path, $enc)
        $lines = $content -split "`n"
        $found = $false
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match $patterns) {
                if (-not $found) { Write-Host "=== $file ==="; $found = $true }
                Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
            }
        }
    } catch {
        $errMsg = $_.Exception.Message
        Write-Host ("ERROR reading " + $file + ": " + $errMsg)
    }
}
