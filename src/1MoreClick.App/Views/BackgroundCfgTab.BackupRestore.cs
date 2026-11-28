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
        private void SysDef_Click(object sender, RoutedEventArgs e)
        {
            if (!IsRunningAsAdministrator())
            {
                ModernPopup.Error(Window.GetWindow(this),
                    "สิทธิ์ไม่พอนะ SysDef!",
                    "System Default ต้องการสิทธิ์ Administrator ถึงจะย้อนค่า registry กลับ snapshot ได้นะ!\n\n" +
                    "ไปรันใหม่แบบ elevated ก่อน แล้วค่อยกดมาอีกที... เร็วๆ ด้วยล่ะ!");
                return;
            }

            
            // Confirmation before any write.
            if (!ModernPopup.Confirm(Window.GetWindow(this),
                    "จะโหลดค่าเดิมที่บันทึกไว้เหรอ?",
                    "แกจะ restore ค่า snapshot ที่บันทึกไว้นะ? การตั้งค่าปัจจุบันของแกจะถูกแทนที่หมดเลยนะ!\n" +
                    "ถ้ายังไม่พร้อมก็กดยกเลิกไปซะ!",
                    "ตกลง (restore)", "ยกเลิก"))
            {
                return;
            }

            var snap = SnapshotManager.Restore();
            if (snap == null) { Log(">> No snapshot.json found."); return; }

            // Backward-compat: map old WU snapshot keys to new keys
            NormalizeWuSnapshotKeys(snap);

            Log(">> System Default: restoring pre-app snapshot...");

            _systemPendingStates.Clear();
            _hasSystemPending = false;
            foreach (var item in _allItems)
            {
                item.IsPending = false;
                item.PendingState = false;
            }

            var snapshotKeys = new HashSet<string>(snap.Keys);
            bool sleepRestored = false;
            var sysRestoreOk = new List<string>();
            var sysRestoreBlocked = new List<string>();

            foreach (var item in _allItems)
            {
                if (item.IsMergedRow) continue;

                if (IsUacItem(item)) { RestoreUacFromSnapshot(item, snap); continue; }

                if (IsActctrItem(item))
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        // OS Guard: skip if not supported on current OS
                        if (!OSCapabilityService.Current.Supports(item.SupportedOS))
                        {
                            Log($"[SYSDEF] Skip {item.Id}: not supported on current OS (Win7 guard)");
                            continue;
                        }
                        bool off = Convert.ToInt32(snap[item.Id]) == 0;
                        ApplyActctrToggle(item, !off);
                    }
                    else Log($"[SYSDEF] skip {item.Id}: not in snapshot");
                    continue;
                }

if (item.Id == "bcd_timeout")
                {
                    var timeoutVal = QueryBcdTimeout();
                    if (timeoutVal == null)
                        Log("[ERROR] bcd_timeout query failed - using assumed off");
                    item.IsOn = timeoutVal.HasValue && timeoutVal.Value > 0;
                    Log($"[LOAD] bcd_timeout: live={item.IsOn} (timeout={timeoutVal})");
                    continue;
                }
                                if (item.Id == "sys_protect")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        // OS Guard: skip if not supported on current OS
                        if (!OSCapabilityService.Current.Supports(item.SupportedOS))
                        {
                            Log($"[SYSDEF] Skip {item.Id}: not supported on current OS (Win7 guard)");
                            continue;
                        }
                        bool protectionOn = Convert.ToInt32(snap[item.Id]) == 0; // DisableSR raw: 0=on, 1=off
                        Log($"[SYSDEF] sys_protect: {(protectionOn ? "ENABLE" : "DISABLE")} Computer Restore");
                        ApplySystemRestore(protectionOn);
                    }
                    else Log("[SYSDEF] skip sys_protect: not in snapshot");
                    continue;
                }

                if (item.Id == "monitor_timeoff" || item.Id == "sleep_timeoff")
                {
                    if (!sleepRestored && snapshotKeys.Contains("monitor_timeoff_ac") && snapshotKeys.Contains("sleep_timeoff_ac"))
                    {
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
                            Log((ok ? "[SYSDEF] " : "[SYSDEF] FAILED: ") + c + (ok ? "" : " " + msg));
                        }
                        SetItemOnOff("monitor_timeoff", monitorMin > 0);
                        SetItemOnOff("sleep_timeoff", sleepMin > 0);
                    }
                    else if (!snapshotKeys.Contains("monitor_timeoff_ac"))
                        Log("[SYSDEF] skip monitor_timeoff/sleep_timeoff: not in snapshot");
                    sleepRestored = true;
                    continue;
                }

                if (item.Id == "bcd_timeout")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        int timeout = Convert.ToInt32(snap[item.Id]);
                        Log($"[BCDEDIT] Executing bcdedit /timeout {timeout}");
            var (ok, msg) = ProcessHelper.RunCommand($"%SystemRoot%\\System32\\bcdedit.exe /timeout {timeout}");
                        Log((ok ? "[SYSDEF] " : "[SYSDEF] FAILED: ") + $"bcdedit /timeout {timeout}" + (ok ? "" : " " + msg));
                        SetItemOnOff("bcd_timeout", timeout > 0);
                    }
                    else Log("[SYSDEF] skip bcd_timeout: not in snapshot");
                    continue;
                }

                if (item.Id == "autoplay_off")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        bool autoPlayEnabled = Convert.ToInt32(snap[item.Id]) == 0; // DisableAutoplay: 0=ON/enabled
                        ApplyAutoPlay(autoPlayEnabled);
                    }
                    else Log("[SYSDEF] skip autoplay_off: not in snapshot");
                    continue;
                }

                if (item.Id == "no_logevent")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        var raw = snap[item.Id];
                        RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, raw, item.ValueType);
                        item.IsOn = ComputeIsOn(item, raw);
                    }
                    else Log("[SYSDEF] skip no_logevent: not in snapshot");
                    continue;
                }

                // ── B-5: Explorer additions — snapshot semantics: null = ABSENT ─────
                if (item.Id == "lnk_arrow_off")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        bool arrowRemoved = snap[item.Id] != null; // ABSENT in snapshot ⇒ arrow present
                        Log($"[SYSDEF] lnk_arrow_off: snapshot={(snap[item.Id] != null ? "\"\" (present)" : "ABSENT")}");
                        ApplyShortcutArrow(arrowRemoved);
                    }
                    else Log("[SYSDEF] skip lnk_arrow_off: not in snapshot");
                    continue;
                }

                if (item.Id == "ctx_classic")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
                        bool classic = snap[item.Id] != null;
                        Log($"[SYSDEF] ctx_classic: snapshot={(snap[item.Id] != null ? "\"\" (present)" : "ABSENT")}");
                        ApplyClassicContextMenu(classic);
                    }
                    else Log("[SYSDEF] skip ctx_classic: not in snapshot");
                    continue;
                }

                if (!snapshotKeys.Contains(item.Id))
                {
                    Log($"[SYSDEF] skip {item.Id}: not in snapshot");
                    continue;
                }

                var value = snap[item.Id];
                // B-3 Phase 2: value ABSENT at first-run snapshot → restore ABSENT (DELETE);
                // value PRESENT → write it verbatim (ACL-aware). A failure never aborts.
                if (RestoreRegistryValue(item, value, wantDelete: value == null) == "OK")
                    sysRestoreOk.Add(item.Id);
                else
                    sysRestoreBlocked.Add(item.Id);
            }
            _hasUacPending = false;
            RenderList();
            Log($"[SysDef] restore summary — OK ({sysRestoreOk.Count}): {string.Join(", ", sysRestoreOk)}");
            if (sysRestoreBlocked.Count > 0)
                Log($"[SysDef] restore summary — BLOCKED ({sysRestoreBlocked.Count}): {string.Join(" | ", sysRestoreBlocked)}");
            Log(">> System Default applied OK.");
        }
        private void OriDef_Click(object sender, RoutedEventArgs e)
        {
            if (!IsRunningAsAdministrator())
            {
                ModernPopup.Error(Window.GetWindow(this),
                    "หน่วยสิทธิ์ยังไม่ครบนะ!",
                    "Original Default จำเป็นต้องใช้สิทธิ์ Administrator นะ!\n\n" +
                    "แกรู้ใหม่ว่าทำไมโดนบล็อก? ไม่มีสิทธิ์ elevation ก็แก้ registry ไม่ได้ซินะ!\n" +
                    "ไปเพิ่มสิทธิ์ก่อนแล้วค่อยกลับมาหาฉันใหม่!");
                return;
            }

            // Confirmation before any write.
            if (!ModernPopup.Confirm(Window.GetWindow(this),
                    "จะคืนค่าโรงงานจริงๆ เหรอ?",
                    "แกแน่ใจนะว่าจะ reset ทุกอย่างกลับไปเป็นค่าโรงงานของ Microsoft?\n" +
                    "การกระทำนี้ไม่สามารถย้อนกลับได้นะ! ฉันเตือนแล้วนะว่าอย่ามาโทษฉันทีหลัง\n" +
                    "ถ้างานของแกหายหมด! เอาล่ะ... กดตกลงถ้าแกแน่จริง!",
                    "ตกลง (ทำเลย)", "ยกเลิก (คิดก่อน)"))
            {
                return;
            }

            
            Log(">> Original Default: restoring Microsoft defaults...");
            
            // Clear any pending system states since we're applying directly
            _systemPendingStates.Clear();
            _hasSystemPending = false;
            // B36: TP-enable guidance popup shows at most once per OriDef run.
            _tpEnableSessionPopupShown = false;
            foreach (var item in _allItems)
            {
                item.IsPending = false;
                item.PendingState = false;
            }
            
            bool sleepRestored = false;

            // OriDef semantics (v1.6.1): restore MICROSOFT FACTORY defaults, NOT snapshot.
            // Each catalog `MicrosoftDefault` defines the factory value; items without one
            // are DELETED so Windows falls back to its own built-in default.
            var oriRestoreOk = new List<string>();
            var oriRestoreBlocked = new List<string>();

            var uacItem = _allItems.FirstOrDefault(IsUacItem);
            if (uacItem != null) ApplyUacToggle(uacItem, true, showRestartMessage: false);

            var actctrItem = _allItems.FirstOrDefault(IsActctrItem);
            if (actctrItem != null)
            {
                // OS Guard: skip if not supported on current OS
                if (!OSCapabilityService.Current.Supports(actctrItem.SupportedOS))
                {
                    Log($"[ORIDEF] Skip {actctrItem.Id}: not supported on current OS (Win7 guard)");
                }
                else
                {
                    ApplyActctrToggle(actctrItem, true);
                }
            }

            foreach (var item in _allItems.Where(i => !i.IsMergedRow && i.Id != "uac_off" && i.Id != "actctr_off"))
            {

                if (item.Id == "sys_protect")
                {
                    // OS Guard: skip if not supported on current OS
                    if (!OSCapabilityService.Current.Supports(item.SupportedOS))
                    {
                        Log($"[ORIDEF] Skip {item.Id}: not supported on current OS (Win7 guard)");
                        continue;
                    }
                    // B35 OriDef factory correction (PM-verified): C: = ON (factory) via a
                    // DIRECT DisableSR registry write - the Win11 Enable-ComputerRestore
                    // cmdlet runs without error but never changes the registry. Other fixed
                    // drives stay disabled (DisableSR semantics).
                    Log("[ORIDEF] sys_protect: C:=ON (factory), others stay disabled");
                    ApplySystemRestore(true);
                    continue;
                }

                if (item.Id == "monitor_timeoff" || item.Id == "sleep_timeoff")
                {
                    if (!sleepRestored)
                    {
                        // MS defaults: monitor AC=10 DC=5, standby AC=30 DC=15
                        string[] cmds =
                        {
                            "powercfg -change -monitor-timeout-ac 10",
                            "powercfg -change -monitor-timeout-dc 5",
                            "powercfg -change -standby-timeout-ac 30",
                            "powercfg -change -standby-timeout-dc 15"
                        };
                        foreach (var c in cmds)
                        {
                            var (ok, msg) = ProcessHelper.RunCommand(c);
                            Log((ok ? ">> [ORIDEF] " : ">> [ORIDEF] FAILED: ") + c + (ok ? "" : " " + msg));
                        }
                        SetItemOnOff("monitor_timeoff", true);
                        SetItemOnOff("sleep_timeoff", true);
                        sleepRestored = true;
                    }
                    continue;
                }

                if (item.Id == "bcd_timeout")
                {
                    Log("[BCDEDIT] Executing bcdedit /timeout 30");
                    var (ok, msg) = ProcessHelper.RunCommand("%SystemRoot%\\System32\\bcdedit.exe /timeout 30");
                    Log((ok ? ">> [ORIDEF] " : ">> [ORIDEF] FAILED: ") + "bcdedit /timeout 30" + (ok ? "" : " " + msg));
                    SetItemOnOff("bcd_timeout", true);
                    continue;
                }

                if (item.Id == "autoplay_off")
                {
                    Log(">> [ORIDEF] autoplay_off: DisableAutoplay=0 + delete NoDriveTypeAutoRun policy");
                    ApplyAutoPlay(true);
                    continue;
                }

                if (item.Id == "no_logevent")
                {
                    RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, item.DefaultValue, item.ValueType);
                    item.IsOn = false;
                    continue;
                }

                // ── B-5: Explorer additions — factory = arrow shown + modern menu ──
                if (item.Id == "lnk_arrow_off")
                {
                    Log(">> [ORIDEF] lnk_arrow_off: delete IsShortcut (factory = arrow shown)");
                    ApplyShortcutArrow(false);
                    continue;
                }

                if (item.Id == "ctx_classic")
                {
                    Log(">> [ORIDEF] ctx_classic: delete CLSID\\{86ca1aa0-...} (factory = modern Win11 menu)");
                    ApplyClassicContextMenu(false);
                    continue;
                }

                if (IsWuServiceItem(item))
                {
                    Log($">> [ORIDEF] {item.Label}: factory Start = {item.OnValue}");
                    RegistryHelper.WriteValueWithAclBypass(item.Hive, item.Key, item.ValueName, item.OnValue, item.ValueType);
                    item.IsOn = true;
                    oriRestoreOk.Add(item.Id);
                    continue;
                }

                // OriDef semantics: if catalog has MicrosoftDefault -> write it; else
                // DELETE so Windows uses its built-in default. Never reads snapshot.
                if (RestoreOriDefFactoryValue(item) == "OK")
                    oriRestoreOk.Add(item.Id);
                else
                    oriRestoreBlocked.Add(item.Id);
            }

            // B33 POST-ORIDEF LIVE RE-QUERY: command-type items have no single registry
            // value the generic OriDef path can verify. Re-query live state and refresh
            // toggle IsOn truthfully (sec_devdrive / sec_exclusion have no safe query ->
            // last-applied state is reported as-is).
            foreach (var oriCmdId in new[] { "sys_protect", "bcd_timeout", "sec_devdrive", "sec_exclusion" })
            {
                var oriCmdItem = _allItems.FirstOrDefault(i => i.Id == oriCmdId);
                if (oriCmdItem == null) continue;
if (oriCmdId == "bcd_timeout")
                {
                    var timeoutVal = QueryBcdTimeout();
                    bool bcdLive = timeoutVal.HasValue && timeoutVal.Value > 0;
                    UpdateToggleUI(oriCmdId, bcdLive);
                    Log($"[ORIDEF-REFRESH] bcd_timeout: IsOn={bcdLive} (timeout={timeoutVal})");
                    continue;
                }
                                bool oriLiveIsOn = ComputeLiveIsOnForExport(oriCmdItem, out _);
                // B35 UI-SYNC: route through UpdateToggleUI - forces the IsOn PropertyChanged
                // notification (even when unchanged) so the toggle UI really refreshes.
                UpdateToggleUI(oriCmdId, oriLiveIsOn);
                Log($"[ORIDEF-REFRESH] {oriCmdId}: IsOn={oriLiveIsOn}");
            }

            // B40 UI-SYNC: bcd_timeout just went live-true via UpdateToggleUI - recompute
            // the merged parent rows (UpdateToggleUI touches children only) so the
            // visible "System Startup Delay" row flips ON immediately.
            RefreshMergedParentRows();

            // v1.6.2 OriDef/DeadEnd conflict fix: factory restore invalidates any extreme
            // macro state. DeadEnd/Paradise7 -> OFF, HEADSHOT board UNLOCKED, macro heads
            // synced to Microsoft factory (all updates ON, no extreme lock).
            _deadEndExtreme = false;
            _paradise7Extreme = false;
            _macroState = (false, true, true, true, false); // DeadEnd=0, OS=1, Driver=1, Store=1, Paradise7=0
            foreach (var id in WuItemIds)
            {
                var w = _allItems?.FirstOrDefault(i => i.Id == id);
                if (w != null) { w.IsPending = false; w.PendingState = false; }
            }
            UpdateHeadshotButtonStates();
            Log("[ORIDEF] DeadEnd/Paradise7 cleared - HEADSHOT board unlocked (factory state).");

            _hasUacPending = false;
            RenderList();
            Log($"[OriDef] restore summary — OK ({oriRestoreOk.Count}): {string.Join(", ", oriRestoreOk)}");
            if (oriRestoreBlocked.Count > 0)
                Log($"[OriDef] restore summary — BLOCKED ({oriRestoreBlocked.Count}): {string.Join(" | ", oriRestoreBlocked)}");
            Log(">> Original Default done. All settings reset to Microsoft defaults.");
        }

        // ── v1.6.1 OriDef semantics: restore MICROSOFT FACTORY defaults ─────────────
        // If the catalog defines `MicrosoftDefault` for the item, write that factory
        // value (ACL-aware, per-item [VERIFY]). If it has NO MicrosoftDefault, DELETE
        // the registry value so Windows uses its own built-in default. Never consults
        // the snapshot. Single failure never aborts the batch. Returns "OK"/"BLOCKED".
        private string RestoreOriDefFactoryValue(CfgItemVm item)
        {
            if (item.MicrosoftDefault != null)
            {
                Log($"[ORIDEF] {item.Id}: Microsoft factory = {item.MicrosoftDefault}");
                try
                {
                    var (ok, msg) = (IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security")
                        ? RegistryHelper.WriteValueWithAclBypass(item.Hive, item.Key, item.ValueName, item.MicrosoftDefault, item.ValueType)
                        : RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, item.MicrosoftDefault, item.ValueType);
                    var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                    Log($"[VERIFY] {item.Id}: desired={item.MicrosoftDefault ?? "null"}, actual={actual ?? "null"}");
                    item.IsOn = IsExplorerItem(item) ? ComputeExplorerIsOn(item, item.MicrosoftDefault) : ComputeIsOn(item, item.MicrosoftDefault);
                    if (ok && actual?.ToString() == item.MicrosoftDefault?.ToString())
                    {
                        item.IsBlocked = false; item.IsPending = false;
                        return "OK";
                    }
                    var reason = ok ? "verify mismatch" : msg;
                    var classified = ClassifyWriteFailure(item, reason);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
                    if (item.Id == "sec_tamper") FlagTamperEnableBlocked(item); // B36 CASE B
                    return "BLOCKED";
                }
                catch (Exception ex)
                {
                    var classified = ClassifyWriteFailure(item, ex.Message);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
                    if (item.Id == "sec_tamper") FlagTamperEnableBlocked(item); // B36 CASE B
                    return "BLOCKED";
                }
            }

            // No factory value defined → DELETE so Windows uses its built-in default.
            Log($"[ORIDEF] {item.Id}: no factory value defined -> DELETE");
            try
            {
                var (dOk, dMsg) = RegistryHelper.DeleteValue(item.Hive, item.Key, item.ValueName);
                var actualAfter = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                Log($"[VERIFY] {item.Id}: desired=<absent factory>, actual={actualAfter ?? "null"}");
                item.IsOn = IsExplorerItem(item) ? ComputeExplorerIsOn(item, actualAfter) : ComputeIsOn(item, actualAfter);
                if (dOk && actualAfter == null)
                {
                    item.IsBlocked = false; item.IsPending = false;
                    return "OK";
                }
                var why = dOk ? "verify mismatch (value still present)" : dMsg;
                var classifiedDel = ClassifyWriteFailure(item, why);
                Log($"BLOCKED: {item.Label}: {classifiedDel}");
                item.IsBlocked = true; item.IsPending = false;
                return "BLOCKED";
            }
            catch (Exception ex)
            {
                var classifiedDel = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classifiedDel}");
                item.IsBlocked = true; item.IsPending = false;
                return "BLOCKED";
            }
        }
        private void ExportCfg_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // B32 EXPORT-FIX (WYSIWYG): export = what you see is what gets exported.
                // Still reads LIVE state for every item (B31 mirror of LoadRegistryStates
                // READ branches - read-only pass), then OVERLAYS the deferred queue:
                // any item with a pending (unapplied) state exports its PENDING value,
                // so toggle positions in the UI == exported JSON values. Import path
                // unchanged; nothing is written - read-only pass.
                int pendingCount = _allItems?.Count(i => i.IsPending) ?? 0;
                if (pendingCount > 0)
                    Log($">> Export includes {pendingCount} pending (unapplied) toggle(s) as their pending state.");

                var items = new List<object>();
                foreach (var i in _allItems.Where(i => !i.IsMergedRow))
                {
                    bool liveIsOn = ComputeLiveIsOnForExport(i, out object liveValue);

                    // B32 WYSIWYG overlay: pending queue wins over live state.
                    bool hasPending = i.IsPending;
                    bool pendingVal = i.PendingState;
                    bool exportedIsOn = hasPending ? pendingVal : liveIsOn;
                    string pendingStr = hasPending ? pendingVal.ToString() : "none";
                    Log($"[EXPORT] {i.Id}: live={liveIsOn}, pending={pendingStr}, exported={exportedIsOn}");

                    items.Add(new
                    {
                        i.Id,
                        i.Category,
                        IsOn = exportedIsOn,
                        Value = (exportedIsOn ? i.CfgValue : i.DefaultValue) ?? i.DefaultValue
                    });
                }

                var payload = new
                {
                    appVersion = "1.1.0",
                    profileVersion = "1.2.0",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    items
                };

                var json = Newtonsoft.Json.JsonConvert.SerializeObject(payload, Newtonsoft.Json.Formatting.Indented);

                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = "1MoreClick_Profile.json",
                    Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                    Title = "Export Toggle Configuration"
                };

                if (dlg.ShowDialog() != true) return;

                File.WriteAllText(dlg.FileName, json);

                Log($">> Exported FULL profile ({items.Count} items, version {payload.profileVersion}) to:\n    {dlg.FileName}");

                // B31: file-level verification — size + LastWriteTime must be current.
                var fi = new FileInfo(dlg.FileName);
                fi.Refresh();
                Log($">> File size: {fi.Length} bytes, LastWriteTime: {fi.LastWriteTime:yyyy-MM-dd HH:mm:ss}");
                double ageSec = (DateTime.Now - fi.LastWriteTime).TotalSeconds;
                if (Math.Abs(ageSec) <= 5)
                    Log($"[EXPORT] File timestamp verified: {fi.LastWriteTime:yyyy-MM-dd HH:mm:ss}");
                else
                    Log($"[EXPORT] WARNING: timestamp NOT verified (delta {ageSec:F1}s > 5s)");
            }
            catch (Exception ex)
            {
                Log($">> Export failed: {ex.Message}");
            }
        }

        // ── B31 EXPORT-FIX: live-state computation ───────────────────────────────────
        // Mirrors LoadRegistryStates READ semantics (same branches, strictly read-only:
        // no snapshot mutation, no writes) so Export reflects the real system state.
        // Returns the effective IsOn plus the raw live value (null for cmd rows
        // without a safe query). Falls back to VM state ONLY on read failure, with a
        // truthful log line — never silently.
        private bool ComputeLiveIsOnForExport(CfgItemVm item, out object liveValue)
        {
            liveValue = null;
            try
            {
                if (item == null) return false;

                // Command-type rows (bcd_timeout / monitor_timeoff / sleep_timeoff /
                // sec_devdrive / sec_exclusion) have no single registry value. Safe
                // read-only live queries are used where they exist.
                if (item.IsCmdType)
                {
                    switch (item.Id)
                    {
                        case "bcd_timeout":
                            {
                                // B38: QueryBcdTimeout now uses "bcdedit /enum" (expanded
                                // path + full output). Live semantics aligned with LOAD /
                                // ORIDEF-REFRESH: ON = boot menu timeout > 0.
                                var timeoutVal = QueryBcdTimeout();
                                if (timeoutVal.HasValue)
                                {
                                    liveValue = timeoutVal.Value;
                                    return timeoutVal.Value > 0;
                                }
                                Log($"[EXPORT] {item.Id}: bcdedit query unavailable — using last-applied UI state");
                                return item.IsOn;
                            }

                        case "monitor_timeoff":
                            {
                                int monMin = ReadPowerIdleMin(SleepMonitorAlias, ac: true, SleepMonitorDefaultMin);
                                liveValue = monMin;
                                return monMin == 0; // ON = display timeout set to 0
                            }

                        case "sleep_timeoff":
                            {
                                int slpMin = ReadPowerIdleMin(SleepStandbyAlias, ac: true, SleepStandbyDefaultMin);
                                liveValue = slpMin;
                                return slpMin == 0; // ON = sleep timeout set to 0
                            }

                        default:
                            // sec_devdrive (fsutil) / sec_exclusion (Add-MpPreference):
                            // no safe read-only query — last-applied state, flagged type=cmd.
                            return item.IsOn;
                    }
                }

                if (IsUacItem(item))
                {
                    var enableLua = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableLUA");
                    var consent = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "ConsentPromptBehaviorAdmin");
                    var secure = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "PromptOnSecureDesktop");
                    liveValue = enableLua;
                    return ComputeUacIsOn(enableLua, consent, secure);
                }

                if (IsActctrItem(item))
                {
                    bool actctrOn = ComputeActctrIsOn();
                    liveValue = actctrOn ? 1 : 0;
                    return actctrOn;
                }

                if (IsShortcutArrowItem(item))
                {
                    liveValue = RegistryHelper.ReadValue("HKLM", ShellIconsKey, ShellIconsValueName);
                    return liveValue != null; // ON ⇔ Shell Icons "29" value exists
                }

                if (IsClassicContextItem(item))
                {
                    bool keyExists = RegistryHelper.KeyExists("HKCU", ClassicCtxKey);
                    liveValue = keyExists ? "" : null;
                    return keyExists; // ON ⇔ InprocServer32 key exists
                }

                if (item.Id == "sys_protect")
                {
                    bool protectedOn = IsSystemDriveProtected();
                    liveValue = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                    return protectedOn;
                }

                if (item.Id == "best_appear")
                {
                    liveValue = RegistryHelper.ReadValue("HKCU", VisualFxKey, "VisualFXSetting");
                    return liveValue != null && Convert.ToInt32(liveValue) == 1;
                }

                if (IsExplorerItem(item))
                {
                    liveValue = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                    return ComputeExplorerIsOn(item, liveValue);
                }

                // Generic registry row (system / wu / security).
                liveValue = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                return ComputeIsOn(item, liveValue);
            }
            catch (Exception ex)
            {
                Log($"[EXPORT] {item?.Id}: live read failed ({ex.Message}) — falling back to UI state");
                return item?.IsOn ?? false;
            }
        }

        
private void ImportCfg_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                    Title = "Import Toggle Configuration"
                };
                if (dlg.ShowDialog() != true) return;

                var json = File.ReadAllText(dlg.FileName);

                // B31 ROUND-TRIP FIX: current exports are wrapper objects
                // { appVersion, profileVersion, timestamp, items:[...] } while legacy
                // profiles are a root-level LIST. Accept BOTH — legacy semantics kept.
                List<Dictionary<string, object>> data;
                try
                {
                    var root = Newtonsoft.Json.Linq.JToken.Parse(json);
                    if (root is Newtonsoft.Json.Linq.JObject wrapper &&
                        wrapper["items"] is Newtonsoft.Json.Linq.JArray itemsArr)
                    {
                        data = itemsArr.ToObject<List<Dictionary<string, object>>>();
                        Log($">> Import: wrapper profile detected (version={(wrapper["profileVersion"] ?? wrapper["appVersion"])?.ToString() ?? "unknown"}).");
                    }
                    else
                    {
                        data = root.ToObject<List<Dictionary<string, object>>>();
                        Log(">> Import: legacy root-list profile detected.");
                    }
                }
                catch (Exception pex)
                {
                    Log($">> Import failed: {pex.Message}");
                    return;
                }
                if (data == null) { Log(">> Import failed: invalid file."); return; }

                // Confirmation before queuing.
                if (!ModernPopup.Confirm(Window.GetWindow(this),
                        "จะ import โปรไฟล์จริงๆ เหรอ?",
                        "แกจะโหลดการตั้งค่าจากไฟล์ภายนอกนะ? ค่าที่อ่านได้จะถูกจัดคิวทับ pending ปัจจุบันทั้งหมด!\n" +
                        "ถ้าไฟล์นั้น corrupt หรือไม่ถูกต้อง ระบบอาจพังได้นะ... ฉันเตือนแล้วนะ!",
                        "ตกลง (import)", "ยกเลิก"))
                {
                    return;
                }

                int queued = 0, skipped = 0;
                foreach (var dict in data)
                {
                    // Old profiles with partial schema load gracefully (skip missing keys).
                    if (!dict.TryGetValue("Id", out var idObj)) { skipped++; continue; }
                    var id = idObj.ToString();
                    var item = _allItems.FirstOrDefault(i => i.Id == id);
                    if (item == null || item.IsMergedRow) { skipped++; continue; }

                    if (!dict.TryGetValue("IsOn", out var isOnObj))
                    {
                        // Some legacy profiles only have "Value" — fall back to CfgValue match.
                        if (dict.TryGetValue("Value", out var legacyVal))
                        {
                            isOnObj = legacyVal != null && item.CfgValue != null &&
                                      legacyVal.ToString() == item.CfgValue.ToString();
                        }
                        else { skipped++; continue; }
                    }
                    bool isOn;
                    if (isOnObj is bool bb) isOn = bb;
                    else if (bool.TryParse(isOnObj?.ToString(), out var parsed)) isOn = parsed;
                    else { skipped++; continue; }

                    // Only queue items whose state differs from the current state.
                    if (item.IsOn == isOn) continue;

                    item.IsPending = true;
                    item.PendingState = isOn;
                    item.IsOn = isOn;
                    item.IsBlocked = false; // B-3 Phase 2: fresh import queue clears BLOCKED chip
                    _systemPendingStates[item.Id] = isOn;
                    _hasSystemPending = true;

                    if (IsUacItem(item)) { _uacPendingState = isOn; _hasUacPending = true; }
                    else if (IsActctrItem(item)) { _actctrPendingState = isOn; _hasActctrPending = true; }

                    queued++;
                }

                RenderList();
                Log($">> Import: {queued} items queued, {skipped} skipped. Press APPLY ALL to commit.");
            }
            catch (Exception ex)
            {
                Log($">> Import failed: {ex.Message}");
            }
        }
    }
}
