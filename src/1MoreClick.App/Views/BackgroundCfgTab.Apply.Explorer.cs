using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Views
{
    public partial class BackgroundCfgTab : UserControl
    {
        // ── File Explorer category (dedicated READ + EXECUTE) ─────────────────────
        // Explorer items (show_hidden / show_ext / show_sysfiles) write to
        // HKCU\...\Explorer\Advanced with simple DWORD semantics. The toggle's
        // CfgValue is the "ON" value and DefaultValue is the "OFF" (Windows default)
        // value. This dedicated path fixes the READ (generic ComputeIsOn was inverted
        // for these rows) and adds the required WM_SETTINGCHANGE explorer refresh
        // after APPLY. Deferred queue is untouched: no registry write on toggle click.

        private static bool IsExplorerItem(CfgItemVm item)
            => item?.Category == "explorer";

        // READ: IsOn matches the applied (CfgValue) DWORD. Missing value = Windows
        // default (Hidden=2, HideFileExt=1, ShowSuperHidden=0) => treated as OFF.
        private static bool ComputeExplorerIsOn(CfgItemVm item, object currentValue)
        {
            if (currentValue == null) return false;
            return Convert.ToInt32(currentValue) == Convert.ToInt32(item.CfgValue);
        }

        private void LoadExplorerState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var current = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
            if (current == null)
            {
                item.IsOn = false; // missing → Windows default → OFF
                Log($"[LOAD] explorer {item.Id}: {item.ValueName} missing → default OFF");
            }
            else
            {
                item.IsOn = ComputeExplorerIsOn(item, current);
                Log($"[LOAD] explorer {item.Id}: {item.ValueName}={current} → IsOn={item.IsOn}");
            }
            snapshotSeed[item.Id] = current ?? Convert.ToInt32(item.DefaultValue);
        }

        // EXECUTE: ON → CfgValue, OFF → DefaultValue (deferred, runs only on APPLY).
        private void ApplyExplorerToggle(CfgItemVm item, bool turnOn)
        {
            var valueToWrite = GetValueToApply(item, turnOn);
            var (ok, msg) = RegistryHelper.WriteValue(
                item.Hive, item.Key, item.ValueName, valueToWrite, item.ValueType, broadcast: false);

            if (ok)
            {
                var verify = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                if (verify?.ToString() != valueToWrite?.ToString())
                {
                    ok = false;
                    msg = $"registry still shows '{verify ?? "null"}' instead of '{valueToWrite}'";
                }
            }

            if (!ok)
            {
                Log($"FAILED: explorer {item.Id}: {msg}");
                item.IsOn = !turnOn;
                return;
            }

            item.IsOn = turnOn;
            Log($"[APPLY] explorer {item.Id}: {item.ValueName}={valueToWrite}");
            RefreshExplorer();
        }

        // EXPLORER REFRESH: broadcast WM_SETTINGCHANGE first; if that fails or times
        // out, fall back to restarting explorer.exe. Log which path was used.
        private void RefreshExplorer()
        {
            if (BroadcastSettingChange())
            {
                Log(">> Explorer refresh: WM_SETTINGCHANGE broadcast sent.");
                return;
            }

            Log(">> Explorer refresh: WM_SETTINGCHANGE failed → restarting explorer.exe...");
            try
            {
                Process.Start(new ProcessStartInfo("taskkill", "/f /im explorer.exe")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                System.Threading.Thread.Sleep(1200);
                Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
                Log(">> Explorer refresh: explorer.exe restarted.");
            }
            catch (Exception ex)
            {
                Log($">> Explorer refresh: restart failed: {ex.Message}");
            }
        }

        private static bool BroadcastSettingChange()
        {
            try
            {
                var result = UIntPtr.Zero;
                var ret = SendMessageTimeout(
                    new IntPtr(0xFFFF), // HWND_BROADCAST
                    0x001A,             // WM_SETTINGCHANGE
                    UIntPtr.Zero,
                    IntPtr.Zero,
                    0x0002,             // SMTO_ABORTIFHUNG
                    5000,
                    out result);
                return ret != IntPtr.Zero;
            }
            catch
            {
                return false;
            }
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, UIntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        // ── B-5: Explorer additions — shortcut arrow + classic context menu ────────
        // Both need DELETE semantics on OFF (delete value / delete whole key), so they
        // are routed as dedicated actions through the SAME deferred queue
        // (SystemSpecialAction): toggle click still only queues; APPLY ALL commits.
        // lnk_arrow_off writes to HKLM Shell Icons "29" (ExpandString) to avoid WOW6432
        // redirection when running as 32-bit on 64-bit OS — RegistryHelper uses Registry64 view.
        private const string ShellIconsKey      = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons";
        private const string ShellIconsValueName = "29";
        private const string BlankIcoRelative  = @"%ProgramData%\1MoreClick\Blank.ico,0";
        private const string ClassicCtxClsidParent = @"Software\Classes\CLSID";
        private const string ClassicCtxClsidName   = "{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        private const string ClassicCtxKey         = ClassicCtxClsidParent + "\\" + ClassicCtxClsidName + @"\InprocServer32";

        private static bool IsShortcutArrowItem(CfgItemVm item)  => item?.Id == "lnk_arrow_off";
        private static bool IsClassicContextItem(CfgItemVm item) => item?.Id == "ctx_classic";

        // Set when an APPLY batch changed either item — drives the one-shot info
        // message at the end of APPLY ALL. We NEVER restart Explorer automatically
        // (user may have unsaved work).
        private bool _explorerShellChanged = false;
        // P4: aggregated post-apply messages from changed toggles (menu label + message)
        private readonly List<(string Menu, string Msg)> _applyMessages = new();

        private void MarkExplorerShellChanged()
        {
            _explorerShellChanged = true;
            Log("[EXPLORER] Restart required for changes to take effect");
        }

        /// <summary>Shows (once per APPLY ALL) the info message when Explorer-shell
        /// settings changed during this apply.</summary>
        private void NotifyExplorerRestartIfNeeded()
        {
            if (!_explorerShellChanged) return;
            _explorerShellChanged = false;
            ModernPopup.Info(Window.GetWindow(this),
                "Explorer ถูกแตะแล้วนะ",
                "การตั้งค่า File Explorer ที่แกเพิ่ง apply ต้อง Restart Explorer หรือ log off ก่อนถึงจะมีผลนะ!\n\n" +
                "...ไม่ใช่ฉันอยากบังคับหรอกนะ แต่มันเป็นกฎของ Windows ต่างหาก!");
        }

        // READ: arrow overlay removed ⇔ Shell Icons "29" value EXISTS.
        private void LoadShortcutArrowState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var current = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
            item.IsOn = current != null;
            Log("[LOAD] explorer " + item.Id + ": Shell Icons 29=" + (current != null ? "\"" + current + "\"" : "ABSENT") + " -> IsOn=" + item.IsOn);
            snapshotSeed[item.Id] = current; // null => snapshot records ABSENT (SysDef deletes)
        }

        // READ: classic context menu ON ⇔ InprocServer32 key exists.
        private void LoadClassicContextMenuState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            bool keyExists = RegistryHelper.KeyExists("HKCU", ClassicCtxKey);
            item.IsOn = keyExists;
            Log($"[LOAD] explorer {item.Id}: InprocServer32 key {(keyExists ? "EXISTS" : "missing")} → IsOn={item.IsOn}");
            snapshotSeed[item.Id] = keyExists ? "" : null;
        }

        // EXECUTE (APPLY ALL only): ON = write Shell Icons "29" = blank icon path (hide arrow);
// OFF = delete "29" value (restore arrow). HKLM hive, Registry64 view.
// Returns post-apply message for aggregated notice, or null if no message needed.
        private string ApplyShortcutArrow(bool turnOn)
        {
            var item = _allItems.FirstOrDefault(i => IsShortcutArrowItem(i));
            try
            {
                Log("[EXPLORER] Shortcut arrow: " + (turnOn ? "ON" : "OFF"));

                // Primary write: HKLM Shell Icons "29" = blank path (ExpandString)
                var (ok, msg) = turnOn
                    ? RegistryHelper.WriteValue("HKLM", ShellIconsKey, ShellIconsValueName, BlankIcoRelative, "ExpandString", broadcast: false)
                    : RegistryHelper.DeleteValue("HKLM", ShellIconsKey, ShellIconsValueName);

                // Read-back verify (ExpandString env vars are expanded on read)
                var blankExpanded = Environment.ExpandEnvironmentVariables(BlankIcoRelative);
                var actual = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                bool verified = turnOn
                    ? actual != null && actual.ToString() == blankExpanded
                    : actual == null;
                Log("[VERIFY] lnk_arrow_off: desired=" + (turnOn ? "\"" + BlankIcoRelative + "\"" : "ABSENT") + ", actual=" + (actual != null ? "\"" + actual + "\"" : "ABSENT"));

                // Fallback: reg import if primary write/verify failed
                if (!ok || !verified)
                {
                    Log("[EXPLORER] Primary write failed (ok=" + ok + ", verified=" + verified + "); trying reg import fallback...");
                    var regFallbackOk = TryRegImportFallback(turnOn);
                    if (regFallbackOk)
                    {
                        actual = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                        verified = turnOn
                            ? actual != null && actual.ToString() == blankExpanded
                            : actual == null;
                        Log("[VERIFY] lnk_arrow_off (after reg import): desired=" + (turnOn ? "\"" + BlankIcoRelative + "\"" : "ABSENT") + ", actual=" + (actual != null ? "\"" + actual + "\"" : "ABSENT"));
                        ok = verified;
                        msg = verified ? "OK (reg import fallback)" : "verify failed after reg import";
                    }
                }

                if (ok && verified)
                {
                    if (item != null) { item.IsOn = turnOn; item.IsBlocked = false; }
                    MarkExplorerShellChanged();

                    // Refresh: SHChangeNotify + WM_SETTINGCHANGE broadcast + ie4uinit icon-cache layer
                    NotifyShellChange();
                    if (BroadcastSettingChange())
                    {
                        Log(">> Explorer refresh: WM_SETTINGCHANGE broadcast sent.");
                    }

                    // Return post-apply message for aggregated notice (P4)
                    return turnOn
                        ? "ซ่อนลูกศรตัวเลือกเรียบร้อยแล้วจ้า — มันจะหายไปเองหลัง logoff หรือ restart (หรือจะกด Restart Explorer เดี๋ยวนี้ก็ได้นะ)"
                        : "คืนลูกศรตัวเลือกเรียบร้อยแล้วจ้า — มันจะกลับมาเองหลัง logoff หรือ restart (หรือจะกด Restart Explorer เดี๋ยวนี้ก็ได้นะ)";
                }

                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log("BLOCKED: Shortcut Arrow Removal: " + msg);
                return null;
            }
            catch (Exception ex)
            {
                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log("BLOCKED: Shortcut Arrow Removal: " + ex.Message);
                return null;
            }
        }




        // โ”€โ”€ Shortcut arrow: reg-import fallback (owner-proven .reg files) โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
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

        // โ”€โ”€ Shortcut arrow: SHChangeNotify icon-cache refresh โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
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

            // Icon-cache refresh layer, OS-routed (P3): Win10/11 โ’ ie4uinit -show; Win7 โ’ ie4uinit -ClearIconCache
            try
            {
                string ie4uinitArg = OSCapabilityService.Current.IsWin7 ? "-ClearIconCache" : "-show";
                using (var proc = Process.Start(new ProcessStartInfo("ie4uinit.exe", ie4uinitArg)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }))
                {
                    if (proc != null)
                    {
                        proc.WaitForExit(15000);
                        Log("[EXPLORER] ie4uinit " + ie4uinitArg + " exit=" + proc.ExitCode);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[EXPLORER] ie4uinit failed: " + ex.Message);
            }

            // Safe icon-cache clear (P3): delete only unlocked files; skip locked; never kill Explorer.
            try { TryClearIconCache(); }
            catch (Exception ex) { Log("[EXPLORER] TryClearIconCache failed: " + ex.Message); }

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
                            // Skip locked files โ€” never kill Explorer to unlock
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

        // EXECUTE (APPLY ALL only): ON = force classic menu (create InprocServer32 with
        // default "") ; OFF = DELETE the whole {86ca1aa0-...} CLSID key (modern Win11).
        private string ApplyClassicContextMenu(bool turnOn)
        {
            var item = _allItems.FirstOrDefault(i => IsClassicContextItem(i));
            try
            {
                Log($"[EXPLORER] Context menu: {(turnOn ? "classic" : "modern")}");

                var (ok, msg) = turnOn
                    ? RegistryHelper.WriteValue("HKCU", ClassicCtxKey, "", "", "STRING", broadcast: false)
                    : RegistryHelper.DeleteKeyTree("HKCU", ClassicCtxClsidParent, ClassicCtxClsidName);

                bool verified;
                if (turnOn)
                {
                    var actual = RegistryHelper.ReadValue("HKCU", ClassicCtxKey, "");
                    verified = actual != null && actual.ToString() == "";
                    Log($"[VERIFY] ctx_classic: desired=\"\" (default), actual={(actual != null ? "\"" + actual + "\"" : "ABSENT")}");
                }
                else
                {
                    verified = !RegistryHelper.KeyExists("HKCU", ClassicCtxKey);
                    Log($"[VERIFY] ctx_classic: desired=KEY ABSENT, actual={(verified ? "ABSENT" : "STILL PRESENT")}");
                }

                if (ok && verified)
                {
                    if (item != null) { item.IsOn = turnOn; item.IsBlocked = false; }
                    MarkExplorerShellChanged();
                    return turnOn
                        ? "เปิดเมนูคลิกขวาแบบเก่าเรียบร้อยแล้วจ้า — มันจะเห็นผลหลัง logoff หรือ restart (หรือจะกด Restart Explorer เดี๋ยวนี้ก็ได้นะ)"
                        : "คืนเมนูคลิกขวาแบบใหม่เรียบร้อยแล้วจ้า — มันจะเห็นผลหลัง logoff หรือ restart (หรือจะกด Restart Explorer เดี๋ยวนี้ก็ได้นะ)";
                }

                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log($"BLOCKED: Classic Context Menu: {msg}");
                return null;
            }
            catch (Exception ex)
            {
                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log($"BLOCKED: Classic Context Menu: {ex.Message}");
                return null;
            }
        }


    }
}
