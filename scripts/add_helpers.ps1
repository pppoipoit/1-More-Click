$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find the end of ApplyShortcutArrow method (line with just "        }" followed by blank lines then ApplyClassicContextMenu)
$marker = '        // EXECUTE (APPLY ALL only): ON = force classic menu'
$markerIdx = $content.IndexOf($marker)
if ($markerIdx -lt 0) { Write-Host "ERROR: marker not found"; exit 1 }

# Insert helper methods before the marker
$helpers = @'

        // ── Shortcut arrow: reg-import fallback (owner-proven .reg files) ─────────
        // On 64-bit OS from a 32-bit process, use %windir%\Sysnative\reg.exe to avoid
        // WOW6432 redirection. On 64-bit process, reg.exe works natively.
        private bool TryRegImportFallback(bool turnOn)
        {
            string regFileName = turnOn ? "RemoveArrow.reg" : "RestoreArrow.reg";
            string regFileSrc = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "assets", "reg", regFileName);
            if (!File.Exists(regFileSrc))
            {
                regFileSrc = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "reg", regFileName);
            }
            if (!File.Exists(regFileSrc))
            {
                Log("[EXPLORER] reg fallback: " + regFileName + " not found at " + regFileSrc);
                return false;
            }

            string regFileTmp = Path.Combine(Path.GetTempPath(), "1MoreClick_" + regFileName);
            try { File.Copy(regFileSrc, regFileTmp, overwrite: true); }
            catch (Exception ex) { Log("[EXPLORER] reg fallback: copy failed: " + ex.Message); return false; }

            string windir = Environment.GetEnvironmentVariable("windir") ?? @"C:\Windows";
            string regExe = (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
                ? Path.Combine(windir, "Sysnative", "reg.exe")
                : "reg.exe";

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = regExe,
                    Arguments = "import " + "\"" + regFileTmp + "\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var proc = Process.Start(psi))
                {
                    proc.WaitForExit(10000);
                    string stdout = proc.StandardOutput.ReadToEnd();
                    string stderr = proc.StandardError.ReadToEnd();
                    Log("[EXPLORER] reg fallback: import " + regFileName + " exit=" + proc.ExitCode + " out=" + stdout.Trim() + " err=" + stderr.Trim());
                    return proc.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] reg fallback: import " + regFileName + " exception: " + ex.Message);
                return false;
            }
            finally
            {
                try { File.Delete(regFileTmp); } catch { }
            }
        }

        // ── Shortcut arrow: consent-gated Explorer restart ────────────────────────
        private bool _arrowRestartPrompted = false;

        private void AskExplorerRestartConsent()
        {
            if (_arrowRestartPrompted) return;
            _arrowRestartPrompted = true;

            var confirmed = ModernPopup.Confirm(
                Window.GetWindow(this),
                "Restart Explorer now?",
                "ลูกศร Shortcut เปลี่ยนแล้ว แต่ต้อง Restart Explorer ถึงจะเห็นผลทันที\n" +
                "หน้าต่างโฟลเดอร์ที่เปิดอยู่จะปิดหมด\n\n" +
                "Restart เดี๋ยวนี้ไหม? (ถ้าไม่ ก็ Restart คราวหน้าก็ได้)"
            );

            if (confirmed)
            {
                RestartExplorerNow();
            }
            else
            {
                Log("[EXPLORER] restart required for full effect (user chose Later)");
            }
        }

        private void RestartExplorerNow()
        {
            Log("[EXPLORER] Killing explorer.exe for restart...");
            try
            {
                foreach (var p in Process.GetProcessesByName("explorer"))
                {
                    try { p.Kill(); } catch { }
                }
            }
            catch (Exception ex) { Log("[EXPLORER] kill explorer failed: " + ex.Message); }

            System.Threading.Thread.Sleep(800);

            // ALWAYS safeguard: relaunch explorer.exe
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
                Log("[EXPLORER] explorer.exe relaunched.");
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] explorer.exe relaunch FAILED: " + ex.Message);
            }
        }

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
        }

'@

$content = $content.Substring(0, $markerIdx) + $helpers + $content.Substring($markerIdx)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done adding helper methods"
