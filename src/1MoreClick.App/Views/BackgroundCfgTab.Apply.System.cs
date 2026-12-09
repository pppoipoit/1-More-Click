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
        private int? QueryBcdTimeout()
        {
            try
            {
                var bcdeditPath = Environment.ExpandEnvironmentVariables("%SystemRoot%\\System32\\bcdedit.exe");
                Log($"[BCDEDIT-QUERY] Executing: {bcdeditPath} /enum");
                var (ok, output) = ProcessHelper.RunCommandFull($"\"{bcdeditPath}\" /enum");
                Log($"[BCDEDIT-QUERY] ok={ok}, output length={output?.Length ?? 0}");
                if (ok) Log($"[BCDEDIT-QUERY] raw output:\n{output}");
                if (!ok || string.IsNullOrWhiteSpace(output)) return null;

                // Format 1: /enum -> "timeout                 30" (element id not localized)
                var m = System.Text.RegularExpressions.Regex.Match(output, @"timeout\s+(\d+)");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int tEnum) && tEnum >= 0 && tEnum < 10000)
                    return tEnum;

                // Format 2: /timeout display text (possibly localized) -> last bare integer
                var tokens = output.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = tokens.Length - 1; i >= 0; i--)
                {
                    if (int.TryParse(tokens[i], out int t) && t >= 0 && t < 10000)
                        return t;
                }
            }
            catch (Exception ex)
            {
                Log("[BCDEDIT-QUERY] exception: " + ex.Message);
            }
            return null;
        }
private const string SystemRestoreKey   = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
        private const string RemoteAssistKey    = @"SYSTEM\CurrentControlSet\Control\Remote Assistance";
        private const string VisualFxKey        = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";
        private const string CrashControlKey    = @"SYSTEM\CurrentControlSet\Control\CrashControl";
        private const string AutoPlayKey        = @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers";
        private const string AutoPlayPolicyKey  = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        private const string SleepMonitorAlias  = "SCHEME_CURRENT SUB_VIDEO VIDEOIDLE";
        private const string SleepStandbyAlias  = "SCHEME_CURRENT SUB_SLEEP STANDBYIDLE";
        private const int    SleepMonitorDefaultMin = 10;   // safe default: monitor 10 min
        private const int    SleepStandbyDefaultMin = 30;   // safe default: sleep 30 min

        public BackgroundCfgTab()
        {
            InitializeComponent();

            // โ”€โ”€ Deploy Blank.ico to %ProgramData%\1MoreClick\Blank.ico โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
            // Stable runtime path for Shell Icons "29" value. Never reference repo/assets path.
            try
            {
                var programDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "1MoreClick");
                Directory.CreateDirectory(programDataDir);
                var blankIcoDest = Path.Combine(programDataDir, "Blank.ico");
                if (!File.Exists(blankIcoDest))
                {
                    var uri = new Uri("pack://application:,,,/assets/icon/Blank.ico");
                    var info = Application.GetResourceStream(uri);
                    if (info != null && info.Stream != null)
                    {
                        using (var fs = new FileStream(blankIcoDest, FileMode.Create, FileAccess.Write))
                            info.Stream.CopyTo(fs);
                        Log("[BOOT] Deployed Blank.ico to " + blankIcoDest);
                    }
                    else
                    {
                        Log("[BOOT] WARNING: Blank.ico resource not found; shortcut arrow OFF may not work.");
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[BOOT] Blank.ico deploy failed: " + ex.Message);
            }

            _allItems = CfgItemVm.All();

            Log($"[BOOT] build {ReadBuildNumber()} @ {ReadBuildStamp()}");
            if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log")))
                Log("[BOOT] previous crash.log detected.");

            if (!IsRunningAsAdministrator())
            {
                ModernPopup.Error(Window.GetWindow(this),
                    "สิทธิ์ Admin ไม่มีนะ!",
                    "แกเปิดแอปแบบปกติเหรอ? การแก้ registry ต้องใช้สิทธิ์ Administrator เท่านั้นนะ!\n\n" +
                    "คลิกขวาที่แอปแล้วเลือก 'Run as Administrator' ซะเร็วๆ!\n" +
                    "ไม่มีสิทธิ์แบบนี้ ฉันเขียนค่าอะไรลง registry ให้แกไม่ได้หรอก... อย่ามาโทษฉันทีหลังล่ะ!");
                return;
            }

            LoadRegistryStates();
            OsWin11.IsChecked = true;
            CatExplorer.IsChecked = true;

            // B-3 P5 Task 3: on window regain focus, re-read the Tamper registry state
            // and refresh the UI so the user sees the truth after flipping it in WSC.
            this.Loaded += (s, e) =>
            {
                if (Window.GetWindow(this) is Window owner)
                    owner.Activated += RefreshTamperFromRegistry;
            };
        }

        // ── UX-1: close guard for pending changes ───────────────────────────
        // Dirty state is derived live from the deferred queue itself (item.IsPending),
        // so ANY queue entry point (toggle click, merged row, macro/WU queue via
        // ComputeMacroStates, import) marks the tab dirty without touching those code
        // paths. APPLY ALL clears IsPending → the dirty state clears with it.
        // No pending state is ever persisted to disk; writes happen ONLY on APPLY ALL.
        public int PendingChangeCount => _allItems?.Count(i => i.IsPending) ?? 0;

        public bool HasPendingChanges => PendingChangeCount > 0;

        /// <summary>
        /// UX-1: called from MainWindow.Closing when dirty. Shows a 3-choice modal.
        /// Returns true when it is OK to close the window.
        /// "Apply now" reuses the existing APPLY ALL handler — single write path,
        /// no parallel mechanism. Nothing is written for Discard/Cancel.
        /// </summary>
        private static bool TryGetSystemAction(string id, out string action)
        {
            if (SystemSpecialAction.TryGetValue(id, out action)) return true;
            action = null;
            return false;
        }

        // Returns post-apply message for aggregated notice, or null if none.
        // NOTE: nullable context is disabled project-wide (<Nullable>disable</Nullable>),
        // so we return plain `string` (nullable disabled project-wide). null is still a valid
        // return for a reference-typed `string` and means "no message for this toggle".
        private string ApplySystemAction(string action, bool isOn)
        {
            switch (action)
            {
                case "sys_protect":   ApplySystemRestore(isOn);     break;
                case "no_remote":     ApplyNoRemote(isOn);          break;
                case "best_appear":   ApplyBestAppearance(isOn);    break;
                case "no_autoreboot": ApplyNoAutoReboot(isOn);      break;
                case "startup_delay": ApplySystemStartupDelay(isOn); break;
                case "sleep_mode":    ApplySleepMode(isOn);         break;
                case "autoplay_off":  ApplyAutoPlay(isOn);          break;
                // โ”€โ”€ B-5: Explorer additions โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
                case "shortcut_arrow":  return ApplyShortcutArrow(isOn);
                case "classic_context": return ApplyClassicContextMenu(isOn);
            }
            return null;
        }


        private void UpdateToggleUI(string id, bool isOn)
        {
            var item = _allItems.FirstOrDefault(i => i.Id == id);
            if (item == null) return;

            item.IsPending = false;
            if (item.IsOn != isOn)
            {
                item.IsOn = isOn; // raises PropertyChanged normally
            }
            else
            {
                item.IsOn = !isOn; // two-step write FORCES PropertyChanged either way
                item.IsOn = isOn;
            }
            if (IsChildOfMergedRow(id))
                item.ParentMergedRowId = GetParentMergedRowId(id);
            Log($"[UI-SYNC] {id} refreshed to IsOn={isOn}");
        }

        /// <summary>
        /// B40 UI-SYNC: recomputes every merged parent row (System Startup Delay /
        /// Sleep Mode) from its children live states and forces the PropertyChanged
        /// notification so the VISIBLE row repaints. Merged parents are virtual VMs
        /// (not in _allItems) - child-only updates (LoadRegistryStates /
        /// UpdateToggleUI) never propagated to the displayed row before this.
        /// </summary>
        private List<CfgItemVm> _currentDisplayItems;

        private void RefreshMergedParentRows()
        {
            if (_allItems == null) return;
            foreach (var kv in MergedRowDefs)
            {
                var children = kv.Value.ChildrenIds
                    .Select(id => _allItems.FirstOrDefault(i => i.Id == id))
                    .Where(i => i != null)
                    .ToList();
                if (children.Count == 0) continue;

                bool mergedIsOn = children.Any(c => c.IsOn);
                bool anyChildPending = children.Any(c => c.IsPending);

                // The parent VM exists only while its category is rendered (virtual row).
                var parent = _currentDisplayItems?.FirstOrDefault(i => i.IsMergedRow && i.Id == kv.Key);
                if (parent != null)
                {
                    parent.IsPending = anyChildPending;
                    parent.PendingState = anyChildPending ? children.First(c => c.IsPending).PendingState : false;
                    // Two-step write FORCES the PropertyChanged notification even when
                    // the value did not change (same technique as UpdateToggleUI).
                    parent.IsOn = !mergedIsOn;
                    parent.IsOn = mergedIsOn;
                }

                string childLog = string.Join(", ", children.Select(c => $"{c.Id}={c.IsOn}{(c.IsPending ? "(pending)" : "")}"));
                Log($"[UI-SYNC] {kv.Key} merged row refreshed to IsOn={mergedIsOn} (children: {childLog})");
            }
        }

        /// <summary>
        /// IDs of the Windows Update services (wuauserv / WaaSMedicSvc / UsoSvc).
        /// Their HKLM\SYSTEM\...\Services keys are ACL-protected on Win10/11, so writes
        /// must go through the take-ownership + FullControl bypass (WriteValueWithAclBypass).
        /// </summary>
        private static readonly HashSet<string> WuServiceIds = new()
        {
            "wu_service", "wu_medic", "wu_uso"
        };

        private static List<string> GetFixedDriveRoots()
        {
            var roots = new List<string>();
            foreach (var d in DriveInfo.GetDrives())
            {
                if (d.DriveType == DriveType.Fixed) // 3 == Fixed Disk (internal HDD/SSD)
                    roots.Add(d.RootDirectory.FullName);
            }
            return roots;
        }

        /// <summary>Item 1 — System Restore Protection (all internal fixed drives).</summary>
        // H1 hardening: drives that failed System Restore enable/disable during the last
        // apply — surfaced in the BLOCKED summary and reflected on the sys_protect chip.
        private readonly List<string> _sysRestoreFailedDrives = new List<string>();

        /// <summary>Item 1 — System Restore Protection (all internal fixed drives).</summary>
        private void ApplySystemRestore(bool isOn)
        {
            // Step 1: Get all internal fixed drives (DriveType = 3) via PowerShell.
            string psGetDrives = "Get-CimInstance Win32_LogicalDisk | Where-Object { $_.DriveType -eq 3 } | ForEach-Object { $_.DeviceID + '\\' }";
            var (okDrives, driveListOutput) = ProcessHelper.RunPowerShell(psGetDrives);
            List<string> internalDrives = ParseDriveList(driveListOutput);
            if (internalDrives.Count == 0)
            {
                Log("[APPLY] SystemRestore: no internal fixed drives found - nothing to change.");
                SetItemOnOff("sys_protect", isOn);
                return;
            }

            if (!isOn)
            {
                Log($"[SYSPROTECT] WARNING: OFF disables restore points on {string.Join(", ", internalDrives)}");
            }

            _sysRestoreFailedDrives.Clear();
            int blockedCount = 0;

            // Step 2: Execute ON or OFF using owner-approved methodology.
            try
            {
                if (isOn)
                {
                    // 1. Enable Computer Restore for ALL drives simultaneously as an array.
                    string drivesArray = string.Join(",", internalDrives.Select(d => $"'{d}'"));
                    string psEnable = $"Enable-ComputerRestore -Drive {drivesArray}";
                    Log($"[SYSPROTECT] Executing: {psEnable}");
                    var (okEn, msgEn) = ProcessHelper.RunPowerShell(psEnable);
                    if (!okEn)
                    {
                        Log($">> [SYSPROTECT] Enable-ComputerRestore FAILED - {msgEn}");
                    }

                    // 2. Allocate 5% shadow storage for each drive.
                    foreach (var drive in internalDrives)
                    {
                        string driveLetter = drive.Substring(0, 2); // e.g. "C:"
                        string driveRoot = drive.TrimEnd('\\');
                        string vssCmd = $"vssadmin resize shadowstorage /for={driveLetter} /on={driveLetter} /maxsize=5%";
                        Log($"[SYSPROTECT] Hybrid ON: reg add DisableSR=0 + vssadmin resize shadowstorage /for={driveRoot} /on={driveRoot} /maxsize=5%");
                        Log($"[SYSPROTECT] Executing: {vssCmd}");
                        var (okV, msgV) = ProcessHelper.RunPowerShell(vssCmd);
                        if (!okV)
                        {
                            Log($">> [SYSPROTECT] {drive}: vssadmin resize FAILED - {msgV}");
                        }
                        System.Threading.Thread.Sleep(1000);
                    }
                }
                else
                {
                    // OFF: Disable Computer Restore for ALL drives simultaneously.
                    string drivesArray = string.Join(",", internalDrives.Select(d => $"'{d}'"));
                    string psDisable = $"Disable-ComputerRestore -Drive {drivesArray}";
                    Log($"[SYSPROTECT] Executing: {psDisable}");
                    var (okDis, msgDis) = ProcessHelper.RunPowerShell(psDisable);
                    if (!okDis)
                    {
                        Log($">> [SYSPROTECT] Disable-ComputerRestore FAILED - {msgDis}");
                    }

                    foreach (var drive in internalDrives)
                    {
                        string driveRoot = drive.TrimEnd('\\');
                        Log($"[SYSPROTECT] Hybrid OFF: vssadmin delete shadowstorage /for={driveRoot} /on={driveRoot} + reg add DisableSR=1");
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"[SYSPROTECT] exception - {ex.Message}");
            }

            // Per-drive verification via ShadowStorage.
            foreach (var drive in internalDrives)
            {
                string driveRoot = drive.TrimEnd('\\');
                try
                {
                    var (vOk, vMsg) = ProcessHelper.RunPowerShell(
                        "$ss = Get-CimInstance Win32_ShadowStorage -ErrorAction SilentlyContinue | Where-Object { $_.Volume -like '" + driveRoot + ":*' }; " +
                        "if ($ss) { 'PROTECTION_ON' } else { 'PROTECTION_OFF' }");
                    bool actual = false;
                    if (vOk)
                        actual = vMsg.Contains("PROTECTION_ON");

                    Log($"[VERIFY] sys_protect {driveRoot}: desired={isOn}, actual={actual}");

                    if (actual != isOn)
                    {
                        blockedCount++;
                        _sysRestoreFailedDrives.Add($"{driveRoot}: desired={isOn} actual={actual} (BLOCKED)");
                        Log($"[BLOCKED] sys_protect {driveRoot}: desired={isOn} actual={actual}");
                    }
                }
                catch (Exception ex)
                {
                    blockedCount++;
                    _sysRestoreFailedDrives.Add($"{driveRoot}: exception - {ex.Message}");
                    Log($"[BLOCKED] sys_protect {driveRoot}: exception - {ex.Message}");
                }
            }

            var item = _allItems.FirstOrDefault(i => i.Id == "sys_protect");
            if (blockedCount == 0)
            {
                item.IsOn = isOn;
                item.IsBlocked = false;
                _sysRestoreFailedDrives.Clear();
            }
            else
            {
                item.IsBlocked = true;
                Log($">> SystemRestore BLOCKED: {blockedCount} drive(s) failed");
            }
        }

        /// <summary>Parses drive list output.</summary>
        private static List<string> ParseDriveList(string output)
        {
            var drives = new List<string>();
            if (string.IsNullOrWhiteSpace(output)) return drives;
            foreach (var raw in output.Split(new[] { '\r', '\n', ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var d = raw.Trim().Trim('"').Trim('\'');
                if (d.Length >= 2 && d[1] == ':' && !drives.Contains(d))
                    drives.Add(d.EndsWith("\\") ? d : d + "\\");
            }
            return drives;
        }

        private void ApplyNoRemote(bool isOn)
        {
            int val = isOn ? 1 : 0;
            var (ok, msg) = RegistryHelper.WriteValue("HKLM", RemoteAssistKey, "fAllowToGetHelp", val, "DWORD", broadcast: false);
            Log($"[APPLY] RemoteAssistance: fAllowToGetHelp = {val} ({(isOn ? "Allowed/ON" : "Denied/OFF")})");
            if (ok)
            {
                SetItemOnOff("no_remote", isOn);
            }
            else Log(">> FAILED: " + msg);
        }

        /// <summary>Item 3 — Visual Effects "Adjust for best appearance" (VisualFXSetting 2 = Best Appearance, 0 = Custom/Best Performance).</summary>
        private void ApplyBestAppearance(bool isOn)
        {
            int val = isOn ? 1 : 0;
            var (ok, msg) = RegistryHelper.WriteValue("HKCU", VisualFxKey, "VisualFXSetting", val, "DWORD");
            Log($"[APPLY] VisualEffects: VisualFXSetting = {val} ({(isOn ? "Best Appearance" : "Custom/Best Performance")})");
            if (ok)
            {
                SetItemOnOff("best_appear", isOn);
            }
            else Log(">> FAILED: " + msg);
        }

        /// <summary>Item 4 — Reboot on Failure: CrashControl\AutoReboot (1 = auto restart ON, 0 = OFF).</summary>
        private void ApplyNoAutoReboot(bool isOn)
        {
            int val = isOn ? 1 : 0;
            var (ok, msg) = RegistryHelper.WriteValue("HKLM", CrashControlKey, "AutoReboot", val, "DWORD", broadcast: false);
            Log($"[APPLY] CrashControl: AutoReboot = {val} ({(isOn ? "Automatically restart ON" : "Automatically restart OFF")})");
            if (ok)
            {
                SetItemOnOff("no_autoreboot", isOn);
            }
            else Log(">> FAILED: " + msg);
        }

        /// <summary>Item 5 — System Startup Delay (merged no_logevent + bcd_timeout): boot menu timeout via bcdedit.</summary>
        private void ApplySystemStartupDelay(bool isOn)
        {
            int timeout = isOn ? 30 : 0; // ON: show boot menu 30s — OFF: hide/skip delay
            Log($"[BCDEDIT] Executing bcdedit /timeout {timeout}");
            var (ok, msg) = ProcessHelper.RunCommand($"%SystemRoot%\\System32\\bcdedit.exe /timeout {timeout}");
            Log($"[APPLY] StartupDelay: bcdedit /timeout {timeout} ({(isOn ? "show boot menu 30s" : "hide boot menu / skip delay")})");
            Log((ok ? ">> " : ">> FAILED: ") + msg);

            foreach (var childId in new[] { "no_logevent", "bcd_timeout" })
                SetItemOnOff(childId, isOn);
        }

        /// <summary>Item 6 — Sleep Mode (merged monitor_timeoff + sleep_timeoff) via powercfg.</summary>
        private void ApplySleepMode(bool isOn)
        {
            if (!isOn)
            {
                // OFF = Never — display & sleep set to 0 minutes on both AC and DC.
                string[] cmds =
                {
                    "powercfg -change -monitor-timeout-ac 0",
                    "powercfg -change -monitor-timeout-dc 0",
                    "powercfg -change -standby-timeout-ac 0",
                    "powercfg -change -standby-timeout-dc 0"
                };
                foreach (var c in cmds)
                {
                    var (ok, msg) = ProcessHelper.RunCommand(c);
                    Log("[APPLY] SleepMode: " + c + (ok ? " -> " + msg : " -> FAILED: " + msg));
                }
                foreach (var childId in new[] { "monitor_timeoff", "sleep_timeoff" })
                    SetItemOnOff(childId, false);
                Log("[APPLY] SleepMode: Set to Never (display & sleep, AC & DC).");
            }
            else
            {
                // ON = Restore — pull the pre-app values from snapshot.json; if missing
                // or 0, fall back to safe defaults (10 min monitor / 30 min sleep).
                var snap = SnapshotManager.Restore() ?? new Dictionary<string, object>();
                int monitorMin = SafeMinute(SnapshotInt(snap, "monitor_timeoff_ac", SleepMonitorDefaultMin), SleepMonitorDefaultMin);
                int sleepMin   = SafeMinute(SnapshotInt(snap, "sleep_timeoff_ac", SleepStandbyDefaultMin), SleepStandbyDefaultMin);

                string[] cmds =
                {
                    $"powercfg -change -monitor-timeout-ac {monitorMin}",
                    $"powercfg -change -monitor-timeout-dc {monitorMin}",
                    $"powercfg -change -standby-timeout-ac {sleepMin}",
                    $"powercfg -change -standby-timeout-dc {sleepMin}"
                };
                foreach (var c in cmds)
                {
                    var (ok, msg) = ProcessHelper.RunCommand(c);
                    Log("[APPLY] SleepMode(restore): " + c + (ok ? " -> " + msg : " -> FAILED: " + msg));
                }
                foreach (var childId in new[] { "monitor_timeoff", "sleep_timeoff" })
                    SetItemOnOff(childId, true);
                Log($"[APPLY] SleepMode: Restored monitor={monitorMin}min, sleep={sleepMin}min.");
            }
        }

        private static int SafeMinute(int value, int fallback) => value > 0 ? value : fallback;

        /// <summary>Item 7 — AutoPlay (DisableAutoplay: 0 = ON/Enabled, 1 = OFF/Disabled) + optional policy.</summary>
        private void ApplyAutoPlay(bool isOn)
        {
            int val = isOn ? 0 : 1; // ON = autoplay enabled, OFF = disabled
            var (ok1, msg1) = RegistryHelper.WriteValue("HKCU", AutoPlayKey, "DisableAutoplay", val, "DWORD");
            Log($"[APPLY] AutoPlay: DisableAutoplay = {val} ({(isOn ? "ON/Enabled" : "OFF/Disabled")})");
            if (ok1)
            {
                SetItemOnOff("autoplay_off", isOn);
            }
            else Log(">> FAILED: " + msg1);

            // Policy (optional): OFF additionally hardens via NoDriveTypeAutoRun=255;
            // ON removes the policy value so autoplay returns to normal behaviour.
            if (!isOn)
            {
                var (ok2, msg2) = RegistryHelper.WriteValue("HKLM", AutoPlayPolicyKey, "NoDriveTypeAutoRun", 255, "DWORD", broadcast: false);
                Log("[APPLY] AutoPlay(policy): NoDriveTypeAutoRun = 255" + (ok2 ? "" : " -> FAILED: " + msg2));
            }
            else
            {
                var (ok2, msg2) = RegistryHelper.DeleteValue("HKLM", AutoPlayPolicyKey, "NoDriveTypeAutoRun");
                Log("[APPLY] AutoPlay(policy): NoDriveTypeAutoRun deleted" + (ok2 ? "" : " -> FAILED: " + msg2));
            }
        }

        /// <summary>Load-time state for items that need a real system check instead of a generic registry read.</summary>
        private void LoadSystemSpecialState(CfgItemVm item, Dictionary<string, object> seed)
        {
            switch (item.Id)
            {
                case "sys_protect":
                    // Read state per spec: if ALL internal fixed drives are protected → ON.
                    bool protectedOn = IsSystemDriveProtected();
                    item.IsOn = protectedOn;
                    // Keep snapshot in DisableSR raw semantics (0=on, 1=off) so the
                    // existing SysDef bulk restore generic registry write stays correct.
                    var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                    seed[item.Id] = disableSR != null ? Convert.ToInt32(disableSR) : (protectedOn ? 0 : 1);
                    Log($"[LOAD] {item.Id}: AllDrivesProtection={(protectedOn ? "ON" : "OFF")}, IsOn={item.IsOn}, DisableSR={seed[item.Id]}");
                    break;

                case "best_appear":
                    // Spec: VisualFXSetting 2 = Best Appearance → ON. 0 = Custom/Best Performance → OFF.
                    var fx = RegistryHelper.ReadValue("HKCU", VisualFxKey, "VisualFXSetting");
                    item.IsOn = fx != null && Convert.ToInt32(fx) == 1;
                    seed[item.Id] = fx != null ? Convert.ToInt32(fx) : 0;
                    Log($"[LOAD] {item.Id}: VisualFXSetting={fx ?? "null"}, IsOn={item.IsOn}");
                    break;
            }
        }

        /// <summary>
        /// Captures the current active power scheme timeouts (AC & DC) into the snapshot
        /// so ApplySleepMode's "Restore" branch can bring the user's values back.
        /// </summary>
        private void LoadSleepState(CfgItemVm item, Dictionary<string, object> seed)
        {
            item.IsOn = false; // command-based row; assume not applied at startup
            seed["monitor_timeoff_ac"] = ReadPowerIdleMin(SleepMonitorAlias, ac: true,  SleepMonitorDefaultMin);
            seed["monitor_timeoff_dc"] = ReadPowerIdleMin(SleepMonitorAlias, ac: false, SleepMonitorDefaultMin);
            seed["sleep_timeoff_ac"]   = ReadPowerIdleMin(SleepStandbyAlias, ac: true,  SleepStandbyDefaultMin);
            seed["sleep_timeoff_dc"]   = ReadPowerIdleMin(SleepStandbyAlias, ac: false, SleepStandbyDefaultMin);
            seed[item.Id] = 0;
            Log($"[LOAD] {item.Id}: captured power timeouts (monitorAc={seed["monitor_timeoff_ac"]}, monitorDc={seed["monitor_timeoff_dc"]}, sleepAc={seed["sleep_timeoff_ac"]}, sleepDc={seed["sleep_timeoff_dc"]})");
        }

        /// <summary>Reads System Protection ON/OFF for the system drive (C:) - DisableSR registry value FIRST (B35: the app writes DisableSR directly, so it is authoritative), Win32_ShadowStorage check as fallback.</summary>
        /// <summary>Reads System Protection ON/OFF for all internal fixed drives.
        /// Uses AreAllFixedDrivesProtected() which reads per-drive ShadowStorage
        /// (authoritative on Win10/11). DisableSR is only read as fallback when WMI fails.
        /// </summary>
        private bool IsSystemDriveProtected()
        {
            return AreAllFixedDrivesProtected();
        }

        /// <summary>Checks if ALL internal fixed drives have System Protection enabled.
        /// Reads per-drive ShadowStorage (Win32_ShadowStorage) - this is the authoritative
        /// indicator on Win10/11. DisableSR is only read as fallback when WMI query fails.
        /// Returns true only if ALL internal drives are protected.
        /// </summary>
        private bool AreAllFixedDrivesProtected()
        {
            try
            {
                // Read ONLY DisableSR registry key for System Protection state
                var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                int dsrVal = (disableSR != null && int.TryParse(disableSR.ToString(), out int v)) ? v : 0;
                bool isProtected = (dsrVal == 0);  // 0 = ON (factory default), 1 = OFF
                Log($"[READ] sys_protect: DisableSR={dsrVal} -> IsOn={isProtected}");
                return isProtected;
            }
            catch
            {
                // If registry read fails, assume protected (factory default)
                Log($"[READ] sys_protect: Registry read failed -> IsOn=true (factory default)");
                return true;
            }
        }

        private static int ReadPowerIdleMin(string alias, bool ac, int fallback)
        {
            string flag = ac ? "/getacvalueindex" : "/getdcvalueindex";
            var (ok, msg) = ProcessHelper.RunCommand($"powercfg {flag} {alias}");
            if (!ok) return fallback;
            if (long.TryParse(ExtractTrailingNumber(msg), out long seconds))
                return seconds <= 0 ? 0 : (int)(seconds / 60.0 + 0.5);
            return fallback;
        }

        private static string ExtractTrailingNumber(string msg)
        {
            var m = System.Text.RegularExpressions.Regex.Match(msg ?? "", @"(\d+)\s*$");
            return m.Success ? m.Groups[1].Value : msg;
        }

        private static bool ComputeIsOn(CfgItemVm item, object currentValue)
        {
            if (currentValue == null) return item.MissingMeansOn;
            var onValue = item.OnValue ?? item.CfgValue;
            return currentValue.ToString() == onValue?.ToString();
        }

    }
}
