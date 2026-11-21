$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# 2. Replace NotifyShellChange - add ie4uinit + SHChangeNotify again after cache refresh
$startIdx = $content.IndexOf('// ── Shortcut arrow: SHChangeNotify icon-cache refresh')
if ($startIdx -lt 0) { Write-Host "ERROR: NotifyShellChange marker not found"; exit 1 }

# Find end of NotifyShellChange method
$afterStart = $content.Substring($startIdx)
$braceCount = 0
$inString = $false
$escaped = $false
$methodEnd = -1
for ($i = 0; $i -lt $afterStart.Length; $i++) {
    $c = $afterStart[$i]
    if ($escaped) { $escaped = $false; continue }
    if ($c -eq '`') { $escaped = $true; continue }
    if ($c -eq '"' -and -not $escaped) { $inString = -not $inString; continue }
    if (-not $inString) {
        if ($c -eq '{') { $braceCount++ }
        elseif ($c -eq '}') {
            $braceCount--
            if ($braceCount -eq 0) {
                $methodEnd = $startIdx + $i + 1
                break
            }
        }
    }
}
if ($methodEnd -lt 0) { Write-Host "ERROR: Could not find end of NotifyShellChange"; exit 1 }

$newNotify = @'
// ── Shortcut arrow: SHChangeNotify icon-cache refresh ─────────────────────
        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private const uint SHCNE_ASSOCCHANGED = 0x8000000;
        private const uint SHCNF_IDLIST = 0x1000;

        private void NotifyShellChange()
        {
            try
            {
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
                Log("[EXPLORER] SHChangeNotify(SHCNE_ASSOCCHANGED) sent.");
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] SHChangeNotify failed: " + ex.Message);
            }

            // Icon-cache refresh layer, OS-routed (P3): Win10/11 → ie4uinit -show; Win7 → ie4uinit -ClearIconCache
            try
            {
                string ie4uinitArg = OSCapabilityService.Current.IsWin7 ? "-ClearIconCache" : "-show";
                Process.Start(new ProcessStartInfo("ie4uinit.exe", ie4uinitArg)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                Log("[EXPLORER] ie4uinit " + ie4uinitArg + " sent.");
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] ie4uinit failed: " + ex.Message);
            }

            // SHChangeNotify again after cache refresh
            try
            {
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
                Log("[EXPLORER] SHChangeNotify(SHCNE_ASSOCCHANGED) sent after cache refresh.");
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] SHChangeNotify (after cache) failed: " + ex.Message);
            }
        }

        // Safe icon-cache clear (P3): only delete unlocked iconcache*/thumbcache* files;
        // skip locked; NEVER kill Explorer to unlock.
        private void TryClearIconCache()
        {
            try
            {
                string explorerDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Microsoft\Windows\Explorer");
                if (!Directory.Exists(explorerDir)) return;

                string[] patterns = { "iconcache*.db", "thumbcache*.db" };
                foreach (var pattern in patterns)
                {
                    foreach (var f in Directory.GetFiles(explorerDir, pattern))
                    {
                        try
                        {
                            File.Delete(f);
                            Log("[EXPLORER] Deleted stale cache: " + f);
                        }
                        catch
                        {
                            // Skip locked files — never kill Explorer to unlock
                            Log("[EXPLORER] Skipped locked cache: " + f);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] Icon cache clear failed: " + ex.Message);
            }
        }

'@

$content = $content.Substring(0, $startIdx) + $newNotify + $content.Substring($methodEnd)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done replacing NotifyShellChange + adding TryClearIconCache"
