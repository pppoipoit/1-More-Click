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
        private void HeadshotToggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not ToggleButton tb) return;
            string tag = tb.Tag?.ToString();
            bool turningOn = tb.IsChecked == true;

            // DEBUG: capture the extreme state BEFORE this handler mutates it.
            // If [DEBUG-REVMAP] Result set DEext/P7ext correctly on load but they are
            // already false here, something wiped them between load and this click.
            Log($"[DEBUG-REVMAP-IN] HeadshotToggle_Click tag={tag} turningOn={turningOn} BEFORE: DE={_macroState.DeadEnd},P7={_macroState.Paradise7},DEext={_deadEndExtreme},P7ext={_paradise7Extreme}");

            if (tag == "deadEnd")
            {
                _macroState.DeadEnd = turningOn;
                if (turningOn)
                {
                    // DeadEnd ON: all OFF, lock everything
                    _deadEndExtreme = true;
                    _paradise7Extreme = false;
                    _macroState.OS = false;
                    _macroState.Driver = false;
                    _macroState.Store = false;
                    _macroState.Paradise7 = false;
                }
                else
                {
                    _deadEndExtreme = false;
                }
            }
            else if (tag == "paradise7")
            {
                _macroState.Paradise7 = turningOn;
                if (turningOn)
                {
                    // Paradise7 ON: all ON, lock everything
                    _paradise7Extreme = true;
                    _deadEndExtreme = false;
                    _macroState.DeadEnd = false;
                    _macroState.OS = true;
                    _macroState.Driver = true;
                    _macroState.Store = true;
                }
                else
                {
                    _paradise7Extreme = false;
                    // Keep the ON states when Paradise7 turned OFF
                }
            }
            else if (tag == "os")
            {
                _macroState.OS = turningOn;
                if (_macroState.DeadEnd) _macroState.OS = false;
            }
            else if (tag == "driver")
            {
                _macroState.Driver = turningOn;
                if (_macroState.DeadEnd) _macroState.Driver = false;
            }
            else if (tag == "store")
            {
                _macroState.Store = turningOn;
                if (_macroState.DeadEnd) _macroState.Store = false;
            }

            ComputeMacroStates();
            Log($"[HEADSHOT] {tag} = {turningOn}. DE={_macroState.DeadEnd},OS={_macroState.OS},DRV={_macroState.Driver},STORE={_macroState.Store},P7={_macroState.Paradise7},DEext={_deadEndExtreme},P7ext={_paradise7Extreme}");
        }
        private void Paradise7_Click(object sender, RoutedEventArgs e)
        {
            ApplyParadise7();
        }
        public bool ConfirmClose()
        {
            int n = PendingChangeCount;
            if (n == 0) return true; // not dirty → close silently

            var dlg = new CloseGuardDialog(n) { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            switch (dlg.Choice)
            {
                case CloseGuardDialog.CloseGuardChoice.ApplyNow:
                    Log("[CLOSE-GUARD] Apply now");
                    ApplyAll_Click(this, new RoutedEventArgs()); // existing APPLY ALL handler
                    return true;                                 // writes done → close

                case CloseGuardDialog.CloseGuardChoice.Discard:
                    Log("[CLOSE-GUARD] Discard");
                    return true; // close without writing anything

                default:
                    Log("[CLOSE-GUARD] Cancel");
                    return false; // abort close, pending queue intact
            }
        }
        private bool IsRunningAsAdministrator()
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
        private void LoadRegistryStates()
        {
            var snapshotSeed = new Dictionary<string, object>();
            foreach (var item in _allItems)
            {
                // Mark parent relationships for children of merged rows
                if (IsChildOfMergedRow(item.Id))
                {
                    item.ParentMergedRowId = GetParentMergedRowId(item.Id);
                }

                // System Settings items whose state is read via a real system check
                // (C: System Protection) or a non-generic registry semantic (VisualFXSetting).
                if (item.Id == "sys_protect" || item.Id == "best_appear")
                {
                    LoadSystemSpecialState(item, snapshotSeed);
                    continue;
                }

                // Sleep Mode children: capture current powercfg timeouts into the snapshot
                // so the "Restore" side of ApplySleepMode can bring the user's values back.
                if (item.Id == "monitor_timeoff" || item.Id == "sleep_timeoff")

                {

                    LoadSleepState(item, snapshotSeed);

                    continue;

                }


                // B39: bcd_timeout is command-type --- query live boot-menu timeout

                // (bcdedit /enum) BEFORE the generic "command type, assumed off"

                // fallback. Same read-only query as ORIDEF-REFRESH / EXPORT.

                if (item.Id == "bcd_timeout")

                {

                    var timeoutVal = QueryBcdTimeout();

                    if (timeoutVal == null)

                        Log("[ERROR] bcd_timeout query failed - using assumed off");

                    item.IsOn = timeoutVal.HasValue && timeoutVal.Value > 0;

                    Log($"[LOAD] bcd_timeout: live={item.IsOn} (timeout={timeoutVal})");

                    continue;

                }


                if (!item.IsCmdType)
                {
                    if (IsUacItem(item))
                    {
                        LoadUacState(item, snapshotSeed);
                        continue;
                    }

                    if (IsActctrItem(item))
                    {
                        LoadActctrState(item, snapshotSeed);
                        continue;
                    }

                    // ── B-5: Explorer additions have their own READ semantics ──────
                    if (IsShortcutArrowItem(item))
                    {
                        LoadShortcutArrowState(item, snapshotSeed);
                        continue;
                    }

                    if (IsClassicContextItem(item))
                    {
                        LoadClassicContextMenuState(item, snapshotSeed);
                        continue;
                    }

                    if (IsExplorerItem(item))
                    {
                        LoadExplorerState(item, snapshotSeed);
                        continue;
                    }

                    var current = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                    item.IsOn = ComputeIsOn(item, current);
                    snapshotSeed[item.Id] = current;

                    Log($"[LOAD] {item.Id}: registry={current ?? "null"}, IsOn={item.IsOn}, Invert={item.InvertToggleValue}");
                }
                else
                {
                    // Command-type: cannot read state, default to false (not applied)
                    item.IsOn = false;
                    snapshotSeed[item.Id] = 0;
                    Log($"[LOAD] {item.Id}: (command type, assumed off)");
                }
            }
            SnapshotManager.TakeIfNotExists(snapshotSeed);
            Log("[LOAD] Registry states read. Snapshot ensured.");

            // Reverse-map WU registry states to macro states (HEADSHOT buttons)
            LoadWuState(snapshotSeed);

            // B-3 P7 R2: bake the Defender-master lock BEFORE the first RenderList pass
            RefreshSecurityMasterLockFromRegistry();

            // B40 UI-SYNC: children live states are final here (bcd_timeout live query
            // included) - recompute every merged parent row from them. Parent VMs only
            // exist once their category is rendered; the [UI-SYNC] log still records
            // the merged truth and the next RenderList creates the rows from it.
            RefreshMergedParentRows();
        }

        private void Os_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb) { _os = rb.Tag?.ToString() ?? "win11"; RenderList(); }
        }
        private void Cat_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb) { _cat = rb.Tag?.ToString() ?? "explorer"; RenderList(); }
        }

        private void ItemToggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not ToggleButton tb) return;
            var id = tb.Tag?.ToString();
            if (string.IsNullOrEmpty(id)) return;

            bool turningOn = tb.IsChecked == true;

            // Find the actual item in _allItems (merged rows are virtual, not in _allItems)
            var item = _allItems?.FirstOrDefault(i => i.Id == id);

            // NOTE: uac_off / actctr_off intentionally have NO early-return special
            // case anymore. They must flow through the exact same deferred queue path
            // below (set IsPending/PendingState, add to _systemPendingStates, log,
            // RenderList) so the "◉ PENDING" marker appears like every other row.
            // Their dedicated apply methods (ApplyUacToggle / ApplyActctrToggle) are
            // invoked ONLY from ApplyAll_Click, keyed off _hasUacPending / _hasActctrPending.

            // Handle merged row parent toggle
            if (IsMergedRowId(id))
            {
                if (MergedRowDefs.TryGetValue(id, out var mergeDef))
                {
                    foreach (var childId in mergeDef.ChildrenIds)
                    {
                        var child = _allItems?.FirstOrDefault(i => i.Id == childId);
                        if (child != null)
                        {
                            child.IsPending = true;
                            child.PendingState = turningOn;
                            child.IsOn = turningOn; // Update visual state immediately (fans out)
                            child.IsBlocked = false; // B-3 Phase 2: fresh queue clears BLOCKED chip
                            _systemPendingStates[childId] = turningOn;
                        }
                    }
                    _hasSystemPending = true;
                    Log($">> Merged row \"{mergeDef.Label}\" queued for {(turningOn ? "ON" : "OFF")}. Fans out to {mergeDef.ChildrenIds.Length} children. Press APPLY to commit.");
                    RenderList(); // Refresh to show pending marker
                    return;
                }
            }

            // If item is null but id is valid, it might be a merged row child that's hidden
            // In that case, find by id in _allItems
            if (item == null)
            {
                item = _allItems?.FirstOrDefault(i => i.Id == id);
                if (item == null) return;
            }

            // GLOBAL DEFERRED ENFORCEMENT: every toggle, in every category, only
            // queues an in-memory pending change here. No registry write and no
            // command executes on click — APPLY ALL commits everything centrally.
            item.IsPending = true;
            item.PendingState = turningOn;
            item.IsOn = turningOn; // Update visual state immediately
            item.IsBlocked = false; // B-3 Phase 2: fresh queue clears any prior BLOCKED chip
            _systemPendingStates[item.Id] = turningOn;
            _hasSystemPending = true;
            Log($">> {item.Label} queued for {(turningOn ? "ON" : "OFF")}. Press APPLY to commit.");

                                    // Track uac/actctr in their dedicated pending fields too
            if (IsUacItem(item))
            {
                _uacPendingState = turningOn;
                _hasUacPending = true;
            }
            else if (IsActctrItem(item))
            {
                _actctrPendingState = turningOn;
                _hasActctrPending = true;
            }

            // WU items in SUPERCOMBO: reverse-map to update HEADSHOT button states
            if (WuItemIds.Contains(item.Id))
            {
                ReverseMapMacroState();
            }

            // B-3 P6 Task 3: popup once per ACTION — re-arm at the start of every
            // click so each triggering action gets its own prompt.
            _tamperDepPopupShown = false;

            // B-3 P5/P6: Tamper dependency UX — auto-queue Tamper OFF when a
            // Defender-family item goes OFF while Windows reports TP still ON, and
            // guide the user to flip it manually in Windows Security.
            HandleTamperDependency(item, turningOn);

            // B-3 P7 R2: master-cascade WITH extreme lock. Queuing the master OFF
            // slides its cascade targets OFF into the same deferred queue AND
            // locks+grays them. Queueing it ON unlocks and cancels exactly the
            // OFF-queues this cascade itself created (states preserved).
            if (IsSecurityMaster(item))
            {
                if (!turningOn) CascadeSecuritySubItemsOff();
                else UnlockSecuritySubItems();
            }

            RenderList(); // Refresh to show pending marker
        }
        private void ApplyAll_Click(object sender, RoutedEventArgs e)
        {
            if (!IsRunningAsAdministrator())
            {
                ModernPopup.Error(Window.GetWindow(this),
                    "Apply All ทำไม่ได้นะ!",
                    "เฮ้ย! APPLY ALL ต้องใช้สิทธิ์ Administrator นะ!\n\n" +
                    "ปิดแอปแล้วรันใหม่แบบ Run as Administrator ก่อน แล้วค่อยมาคุยกันใหม่...\n" +
                    "ไม่ใช่ว่าฉันไม่ช่วยแกนะ แต่ Windows เขาไม่ยอมให้สิทธิ์ฉันต่างหาก!");
                return;
            }

            // R2: Clear aggregated messages at the START of APPLY ALL.
            _applyMessages.Clear();

            // B-4: reset the TP self-defense popup state for this APPLY ALL session.
            // B36: the TP-enable (sec_tamper ON) guide popup is also one-per-session.
            _tpSelfDefenseBlocked = false;
            _tpSessionPopupShown = false;
            _tpEnableSessionPopupShown = false;
            
            if (_hasUacPending)
            {
                var uacItem = _allItems.FirstOrDefault(i => IsUacItem(i));
                if (uacItem != null)
                {
                    Log(">> Applying pending UAC change...");
                    ApplyUacToggle(uacItem, _uacPendingState);
                    _hasUacPending = false;
                }
            }

            if (_hasActctrPending)
            {
                var actctrItem = _allItems.FirstOrDefault(i => IsActctrItem(i));
                if (actctrItem != null)
                {
                    Log(">> Applying pending Security & Maintenance Notification change...");
                    ApplyActctrToggle(actctrItem, _actctrPendingState);
                    _hasActctrPending = false;
                    // FIX 5: Include actctr_off in Apply summary accounting
                    if (actctrItem.IsBlocked)
                        Log($">> actctr_off: BLOCKED: {actctrItem.Id}");
                    else
                        Log($">> actctr_off: OK: {actctrItem.Id}");
                }
            }

            // Apply pending system items (deferred enforcement)
            if (_hasSystemPending)
            {
                Log(">> Applying pending changes...");

                // uac_off / actctr_off are excluded here — they were already applied
                // by ApplyUacToggle / ApplyActctrToggle above; the generic ApplyToggle
                // loop must not run them a second time.
                // WU items are ALSO excluded — they live in their own deferred queue
                // (item.IsPending + _macroDesired, populated by ComputeMacroStates /
                // ReverseMapMacroState). They are consumed by the dedicated WU block
                // below so they are never double-written here.
                var pending = _systemPendingStates
                    .Select(kv => (Item: _allItems.FirstOrDefault(i => i.Id == kv.Key), State: kv.Value))
                    .Where(t => t.Item != null && !IsUacItem(t.Item) && !IsActctrItem(t.Item) && !WuItemIds.Contains(t.Item.Id))
                    .ToList();

                // Split into generic registry rows vs. dedicated system actions.
                // Merge children (startup_delay / sleep_mode) collapse to a single action
                // via SystemSpecialAction so the command runs exactly once.
                var genericOff = new List<(CfgItemVm Item, bool State)>();
                var genericOn  = new List<(CfgItemVm Item, bool State)>();
                var specialActions = new List<(string Action, bool State)>();
                var securityBatch  = new List<(CfgItemVm Item, bool State)>();   // B-3 Phase 3
                var appliedSpecial = new HashSet<string>();

                void RoutePending((CfgItemVm Item, bool State) t)
                {
                    if (TryGetSystemAction(t.Item.Id, out var action))
                    {
                        if (appliedSpecial.Add(action))
                            specialActions.Add((action, t.State));
                    }
                    else if (t.Item.Category == "security") securityBatch.Add(t); // Phase 3: own ordered batch
                    else if (t.State) genericOn.Add(t);
                    else genericOff.Add(t);
                }

                foreach (var t in pending) RoutePending(t);

                // OFF first, then ON (preserved ordering intent of the original loop).
                var okList = new List<string>();
                var blockedList = new List<string>();

                // ── B-3 Phase 3: security batch runs FIRST, strictly sequenced ────────
                // Spec order: sec_tamper -> win_defender -> rtp -> everything else.
                if (securityBatch.Count > 0)
                {
                    var secOrder = GetOrderedSecurityIds();
                    securityBatch.Sort((a, b) => SecurityRank(a.Item.Id, secOrder)
                                               - SecurityRank(b.Item.Id, secOrder));
                    Log("[ORDER] security batch sequenced: tamper first ("
                        + string.Join(" -> ", securityBatch.Select(s => s.Item.Id)) + ")");
                    foreach (var s in securityBatch)
                    {
                        // Real OS Gate (Rule 09)
                        if (!OSCapabilityService.Current.Supports(s.Item.SupportedOS))
                        {
                            string realOs = OSCapabilityService.Current.IsWin7 ? "win7"
                                : OSCapabilityService.Current.IsWin11OrNewer ? "win11" : "win10";
                            Log($"[{realOs}] {s.Item.Id} บากะ! ไม่รองรับบน {OSCapabilityService.Current.OsName} (ต้องการ: {string.Join(",", s.Item.SupportedOS ?? new string[0])})");
                            s.Item.IsPending = false;
                            s.Item.IsBlocked = true;
                            blockedList.Add($"{s.Item.Id}: OS not supported on {realOs}");
                            continue;
                        }
                        Log($"[APPLY] Security {s.Item.Id} -> {(s.State ? "ON" : "OFF")}");
                        var result = ApplyQueuedSecurityItem(s.Item, s.State);
                        if (result == "OK") okList.Add(s.Item.Id);
                        else blockedList.Add($"{s.Item.Id}: see [VERIFY]/BLOCKED lines above");
                    }
                    // B-3 P7 R2: the batch consumed every queued state (OK or BLOCKED —
                    // both clear IsPending), so the pre-cascade snapshot has no purpose.
                    _cascadeSavedStates.Clear();
                }
                foreach (var g in genericOff)
                {
                    Log($"[APPLY] Pending OFF: {g.Item.Label}");
                    var (ok, msg) = ApplyToggle(g.Item, false);
                    // B-3 Phase 2: reflect per-item result so the BLOCKED chip clears/lands.
                    g.Item.IsBlocked = !ok;
                    if (ok) okList.Add(g.Item.Label); else blockedList.Add($"{g.Item.Label}: {msg}");
                }
                foreach (var g in genericOn)
                {
                    Log($"[APPLY] Pending ON: {g.Item.Label}");
                    var (ok, msg) = ApplyToggle(g.Item, true);
                    g.Item.IsBlocked = !ok;
                    if (ok) okList.Add(g.Item.Label); else blockedList.Add($"{g.Item.Label}: {msg}");
                }

                foreach (var s in specialActions)
                {
                    // Find the item for this action to check SupportedOS
                    var actionItem = _allItems.FirstOrDefault(i => TryGetSystemAction(i.Id, out var a) && a == s.Action);
                    // Real OS Gate (Rule 09)
                    if (actionItem != null && !OSCapabilityService.Current.Supports(actionItem.SupportedOS))
                    {
                        string realOs = OSCapabilityService.Current.IsWin7 ? "win7"
                            : OSCapabilityService.Current.IsWin11OrNewer ? "win11" : "win10";
                        Log($"[{realOs}] {s.Action} บากะ! ไม่รองรับบน {OSCapabilityService.Current.OsName} (ต้องการ: {string.Join(",", actionItem.SupportedOS ?? new string[0])})");
                        blockedList.Add($"{s.Action}: OS not supported on {realOs}");
                        continue;
                    }
                    Log($"[APPLY] System Action: {s.Action} -> {(s.State ? "ON" : "OFF")}");
                    try {
                    var arrowMsg = ApplySystemAction(s.Action, s.State);
                    if (!string.IsNullOrEmpty(arrowMsg)) _applyMessages.Add((s.Action, arrowMsg));
                    okList.Add(s.Action);
                    } catch (Exception ex) { blockedList.Add($"{s.Action}: {ex.Message}"); }
                }

                // Clear all pending states (WU items are excluded — their queue is
                // consumed by the dedicated WU block below, after this system block).
                _systemPendingStates.Clear();
                _hasSystemPending = false;
                foreach (var item in _allItems)
                {
                    if (WuItemIds.Contains(item.Id)) continue;
                    item.IsPending = false;
                    item.PendingState = false;
                }
                _tamperDepPopupShown = false; // B-3 P5: fresh dependency prompt next episode

                Log(">> Pending changes applied.");

                // ── B-3 hotfix: APPLY ALL summary (queue never aborts on a single failure) ──
                Log($"Apply summary — OK ({okList.Count}): {string.Join(", ", okList)}");
                if (blockedList.Count > 0)
                    Log($"Apply summary — BLOCKED ({blockedList.Count}): {string.Join(" | ", blockedList)}");
            }

            // ── B-4: Defender OFF blocked by Tamper Protection self-defense ────────────
            // One guided popup per APPLY ALL session. The toggle STAYS PENDING (re-queued)
            // so the user can manually disable Tamper Protection in Windows Security, then
            // retry APPLY ALL — the OFF intent is preserved, not cleared by the apply loop.
            if (_tpSelfDefenseBlocked && !_tpSessionPopupShown)
            {
                _tpSessionPopupShown = true;
                ShowTamperActivePopup();

                var defender = _allItems?.FirstOrDefault(i => IsSecurityMaster(i));
                if (defender != null)
                {
                    defender.IsOn = false;
                    defender.IsPending = true;
                    defender.PendingState = false;
                    defender.IsBlocked = false;
                    _systemPendingStates[defender.Id] = false; // re-queue OFF (retryable)
                    _hasSystemPending = true;                   // next APPLY ALL retries it
                }
            }

            // ── WU deferred queue (HEADSHOT / SUPERCOMBO) ──────────────────────────────
            // WU items are queued via ComputeMacroStates() — which sets item.IsPending and
            // seeds _macroDesired — NOT via _systemPendingStates. In an extreme mode the
            // board is locked (SUPERCOMBO toggles IsEnabled=false), so the UI-based loops
            // never write them (and in DeadEnd all 8 are OFF, so the re-apply filter would
            // skip them anyway). Iterate the pending WU queue directly so locked items
            // write exactly like normal ones.
            var wuPending = WuItemIds
                .Select(id => _allItems?.FirstOrDefault(i => i.Id == id))
                .Where(i => i != null && i.IsPending)
                .ToList();

            var wuOk = new List<string>();
            var wuBlocked = new List<string>();
            if (wuPending.Count > 0)
            {
                Log($">> Applying {wuPending.Count} pending Windows Update changes...");
            }

            foreach (var item in wuPending)
            {
                bool desiredOn = _macroDesired.TryGetValue(item.Id, out var d) ? d : item.PendingState;
                Log($"[APPLY] WU {item.Id} -> {(desiredOn ? "ON" : "OFF")}");

                var (ok, msg) = ApplyToggle(item, desiredOn);

                // Refresh actual state; clear the PENDING chip only when the write truly
                // landed (desired == actual). A blocked/wrong write leaves the PENDING chip
                // so the user can retry after unlocking (turn the extreme off).
                var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                bool actualOn = ComputeIsOn(item, actual);
                Log($"[VERIFY] {item.Id}: desired={desiredOn}, registry={actual ?? "null"}, actual={actualOn}");
                if (ok && actualOn == desiredOn)
                {
                    item.IsPending = false;
                    item.PendingState = false;
                    item.IsOn = desiredOn;
                    item.IsBlocked = false; // B-3 Phase 2: landed clean → no chip
                    wuOk.Add(item.Id);
                }
                else
                {
                    // B-3 Phase 2: a blocked WU write shows the BLOCKED chip; PENDING is cleared
                    // so the chips do not double-report. Retry = re-toggle (fresh queue).
                    item.IsBlocked = true;
                    item.IsPending = false;
                    item.PendingState = false;
                    if (ok)
                        wuBlocked.Add($"{item.Id}: verification mismatch (actual={(actualOn ? "ON" : "OFF")}, desired={(desiredOn ? "ON" : "OFF")})");
                    else
                        wuBlocked.Add($"{item.Id}: {msg}");
                }
            }

            if (wuPending.Count > 0)
            {
                Log($">> WU changes — OK ({wuOk.Count}): {string.Join(", ", wuOk)}");
                if (wuBlocked.Count > 0)
                    Log($">> WU changes BLOCKED ({wuBlocked.Count}): {string.Join(" | ", wuBlocked)}");
            }

            // ── STEP 6: Shell refresh for actctr_off (SHChangeNotify + WM_SETTINGCHANGE) ──
            // No Explorer kill, no auto-reboot — soft notification only.

            // No Explorer kill, no auto-reboot — soft notification only.
            RefreshActctrShell();

            // ── B-5: one-shot info message when Explorer-shell settings changed ──────
            // We do NOT auto-restart Explorer — the user may have unsaved work.
            ShowAggregatedApplyNotice();

            RenderList();  // Refresh UI to clear pending markers and reflect updated states
            RefreshMergedParentRows(); // B40: verify merged parents recomputed from post-apply children states
        }
        private void SetItemOnOff(string id, bool isOn)
        {
            var item = _allItems.FirstOrDefault(i => i.Id == id);
            if (item != null) item.IsOn = isOn;
        }
        private static bool IsMergedRowId(string id)
            => MergedRowDefs.ContainsKey(id);
        private static bool IsChildOfMergedRow(string id)
            => MergedRowDefs.Values.Any(v => v.ChildrenIds.Contains(id));
        private static string GetParentMergedRowId(string childId)
        {
            foreach (var kv in MergedRowDefs)
            {
                if (kv.Value.ChildrenIds.Contains(childId))
                    return kv.Key;
            }
            return null;
        }
        private void RefreshTamperFromRegistry(object sender, EventArgs e)
        {
            var tamper = _allItems?.FirstOrDefault(i => i.Id == "sec_tamper");
            bool tamperChanged = false;

            if (tamper != null && !tamper.IsPending)
            {
                bool active = IsTamperProtectionActive();
                if (tamper.IsOn != active)
                {
                    Log($"[DEP] refocus re-read: Tamper registry -> {(active ? "ON" : "OFF")}; UI refreshed.");
                    tamper.IsOn = active;
                    tamperChanged = true;
                }
            }

            // B-3 P6 Task 4: BLOCKED rows from the last APPLY — re-read registry,
            // snap to truth, clear the red chip. Command-type rows have no
            // single registry value and are skipped.
            bool changed = false;
            foreach (var item in _allItems.Where(i => i.Category == "security"
                                                       && !i.IsCmdType
                                                       && !i.IsPending
                                                       && i.IsBlocked).ToList())
            {
                var raw = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                bool truth = ComputeIsOn(item, raw);
                Log($"[VERIFY-SNAP] {item.Id}: refocus re-read -> {raw ?? "null"} (truth={(truth ? "ON" : "OFF")}); BLOCKED chip cleared.");
                item.IsOn = truth;
                item.IsBlocked = false;
                changed = true;
            }

            if (changed || tamperChanged)
                RenderList();
        }
        private void LazarusPitRescueAction(object sender, RoutedEventArgs e)
        {
            var dlg = new LazarusConfirmDialog(Window.GetWindow(this), RunLazarusRescueAsync);
            dlg.ShowDialog();
        }

        // ── P4: aggregated end-of-APPLY notice ─────────────────────────────────────────
        // Shows ONE consolidated dialog listing each changed toggle's message under its
        // own header. Fires only when ≥1 message was collected during this APPLY ALL.
        // Consent button restarts Explorer (kill + always relaunch safeguard).
        private void ShowAggregatedApplyNotice()
        {
            if (_applyMessages.Count == 0) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("มีรายการที่แกเปลี่ยนค่าแล้ว แต่ยังต้องรีเฟรชก่อนนะ!");
            sb.AppendLine();
            foreach (var (menu, msg) in _applyMessages)
            {
                sb.AppendLine(menu);
                sb.AppendLine("  " + msg);
                sb.AppendLine();
            }
            sb.AppendLine("ถ้า soft refresh แล้วยังไม่เปลี่ยน ให้ logoff หรือ restart เครื่อง — รับรองมีผลชัวร์หลัง restart");
            sb.AppendLine();

            var confirmed = ModernPopup.Confirm(
                Window.GetWindow(this),
                "เปลี่ยนค่าแล้ว แต่ต้องรีเฟรชก่อนนะ!",
                sb.ToString(),
                "Restart Explorer เดี๋ยวนี้",
                "ไว้ทีหลัง (logoff/restart เอง)"
            );

            _applyMessages.Clear();

            if (confirmed)
            {
                RestartExplorerNow();
            }
        }

    }
}
