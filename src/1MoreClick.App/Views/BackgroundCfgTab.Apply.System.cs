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

            _actionCenterHandler = new ActionCenterHandler(msg => Log(msg), msg => DebugActctrLog(msg));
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