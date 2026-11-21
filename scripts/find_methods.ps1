$path1 = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$path2 = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$path3 = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Render.cs'

foreach ($path in @($path1, $path2, $path3)) {
    Write-Host "=== $path ==="
    $content = Get-Content -Encoding UTF8 $path
    $lines = $content -split "`n"
    $patterns = 'ApplySystemAction|LoadRegistryStates|ComputeLiveIsOnForExport|ApplyToggle|ItemToggle_Click|GetValueToApply|shortcut_arrow|lnk_arrow_off|NormalizeWuSnapshotKeys|IsShortcutArrowItem'
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match $patterns) {
            Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
        }
    }
    Write-Host ""
}
