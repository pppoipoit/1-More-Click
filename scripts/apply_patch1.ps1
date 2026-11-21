$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Replace LoadShortcutArrowState - read HKLM Shell Icons "29"
$oldLoad = @'
        private void LoadShortcutArrowState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var current = RegistryHelper.ReadValue("HKCU", ShortcutArrowKey, "IsShortcut");
            item.IsOn = current != null;
            Log($"[LOAD] explorer {item.Id}: IsShortcut={(current != null ? "\"\"" : "ABSENT")} → IsOn={item.IsOn}");
            snapshotSeed[item.Id] = current; // null ⇒ snapshot records ABSENT (SysDef deletes)
        }
'@

$newLoad = @'
        private void LoadShortcutArrowState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var current = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
            item.IsOn = current != null;
            Log("[LOAD] explorer " + item.Id + ": Shell Icons 29=" + (current != null ? "\"" + current + "\"" : "ABSENT") + " -> IsOn=" + item.IsOn);
            snapshotSeed[item.Id] = current; // null => snapshot records ABSENT (SysDef deletes)
        }
'@

if ($content.Contains($oldLoad)) {
    $content = $content.Replace($oldLoad, $newLoad)
    Write-Host "Replaced LoadShortcutArrowState"
} else {
    Write-Host "WARNING: LoadShortcutArrowState block not found"
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done part 1"
