$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$lines = $content -split "`n"
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '_tpSelfDefenseBlocked|_tpSessionPopupShown|_tpEnableSessionPopupShown|_systemPendingStates|_hasSystemPending|_applyMessages') {
        Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
    }
}
