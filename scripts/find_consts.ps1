$path = 'e:/Project/1 More Click/1 More Click v0.5/scripts/_tmp/bct_utf8.txt'
$content = Get-Content -Encoding UTF8 $path
$lines = $content -split "`n"
$patterns = 'MarkExplorerShellChanged|ShortcutArrowKey|BroadcastSettingChange|RefreshExplorer|ClassicCtxKey|ClassicCtxClsidParent|ClassicCtxClsidName'
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match $patterns) {
        Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
    }
}
