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
                        Log($">> actctr_off โ€” BLOCKED: {actctrItem.Id}");
                    else
                        Log($">> actctr_off โ€” OK: {actctrItem.Id}");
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

            // Re-apply pass covers currently-ON items. WU items are excluded: their writes
            // are driven solely by the WU deferred queue above (avoids double-writing in
            // Paradise7 where all 8 come back as ON).
            var toApply = _allItems
                .Where(i => i.IsCompatible && i.IsOn && !IsUacItem(i) && !IsActctrItem(i) && !WuItemIds.Contains(i.Id))
                .ToList();

            if (toApply.Count == 0)
            {
                Log(">> Nothing is toggled ON. Nothing to re-apply.");
                // ── B-5: still honor Explorer-shell changes queued in this batch ─────
                ShowAggregatedApplyNotice();
                RenderList();  // reflect WU queue consumption (clear PENDING chips) before returning
                return;
            }
            Log($">> Re-applying {toApply.Count} ON items across ALL categories...");

            // Dedicated system actions are re-applied via their real mechanisms too,
            // deduplicated per logical action (merge children collapse to one).
            var reAppliedSpecial = new HashSet<string>();
            var reOkList = new List<string>();
            var reBlockedList = new List<string>();

            // ── B-3 Phase 3: security re-apply FIRST, same strict sequence ──────────
            var secReApply = toApply.Where(i => i.Category == "security").ToList();
            if (secReApply.Count > 0)
            {
                var secOrderRe = GetOrderedSecurityIds();
                secReApply.Sort((a, b) => SecurityRank(a.Id, secOrderRe) - SecurityRank(b.Id, secOrderRe));
                Log("[ORDER] security batch sequenced: tamper first ("
                    + string.Join(" -> ", secReApply.Select(i => i.Id)) + ")");
                foreach (var item in secReApply)
                {
                    var result = ApplyQueuedSecurityItem(item, true);
                    if (result == "OK") reOkList.Add(item.Id);
                    else reBlockedList.Add($"{item.Id}: see [VERIFY]/BLOCKED lines above");
                }
            }

            foreach (var item in toApply)
            {
                if (item.Category == "security") continue; // already handled above (ordered batch)
                if (TryGetSystemAction(item.Id, out var action))
                {
                    if (reAppliedSpecial.Add(action))
                    {
                        try {
                        var arrowMsg2 = ApplySystemAction(action, true);
                        if (!string.IsNullOrEmpty(arrowMsg2)) _applyMessages.Add((action, arrowMsg2));
                            reOkList.Add(action);
                        } catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }
                    }
                }
                else
                {
                    var (ok, msg) = ApplyToggle(item, true);
                    item.IsBlocked = !ok; // B-3 Phase 2
                    if (ok) reOkList.Add(item.Label); else reBlockedList.Add($"{item.Label}: {msg}");
                }
            }
            Log(">> Batch done.");

            // ── B-3 hotfix: re-apply summary (single failure never aborts the batch) ──
            Log($"Re-apply summary — OK ({reOkList.Count}): {string.Join(", ", reOkList)}");
            if (reBlockedList.Count > 0)
                Log($"Re-apply summary — BLOCKED ({reBlockedList.Count}): {string.Join(" | ", reBlockedList)}");

            // ── STEP 6: Shell refresh for actctr_off (SHChangeNotify + WM_SETTINGCHANGE) ──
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
        private List<string> GetDevDriveVolumes()
        {
            var volumes = new List<string>();
            try
            {
                var (ok, output) = ProcessHelper.RunCommand("fsutil devdrv query");
                Log($"[DEVDRIVE] fsutil devdrv query -> {(ok ? "OK" : "FAILED")}");
                if (!ok || string.IsNullOrEmpty(output)) return volumes;

                foreach (var rawLine in output.Split('\n'))
                {
                    var line = rawLine.Trim();
                    // Volume lines look like "D:\" possibly followed by descriptive text.
                    var m = System.Text.RegularExpressions.Regex.Match(line, @"^([A-Za-z]):\\");
                    if (m.Success)
                    {
                        volumes.Add(m.Groups[1].Value.ToUpperInvariant() + ":");
                        Log($"[DEVDRIVE] found Dev Drive volume {m.Groups[1].Value.ToUpperInvariant()}:");
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"[DEVDRIVE] query threw: {ex.Message}");
            }
            return volumes;
        }

        /// <summary>Applies Dev Drive Protection per volume:
        /// ON  → `fsutil devdrv setFsFilterPolicy &lt;vol&gt; default`    (AV filters attached),
        /// OFF → `fsutil devdrv setFsFilterPolicy &lt;vol&gt; detachable` (performance mode).
        /// A denied/unsupported write is reported BLOCKED truthfully.</summary>
        private bool ApplyDevDriveProtection(bool protectOn)
        {
            string policyArg = protectOn ? "default" : "detachable";
            var drives = GetDevDriveVolumes();
            if (drives.Count == 0)
            {
                Log("BLOCKED: sec_devdrive: no Dev Drive volumes found on this system (fsutil devdrv query). Protection state unchanged.");
                return false;
            }

            bool anyOk = false;
            foreach (var vol in drives)
            {
                try
                {
                    Log($"[DEVDRIVE] setFsFilterPolicy {vol} {policyArg} ...");
                    var (ok, msg) = ProcessHelper.RunCommand($"fsutil devdrv setFsFilterPolicy {vol} {policyArg}");
                    Log((ok ? ">> [DEVDRIVE] OK: " : ">> [DEVDRIVE] FAILED: ") + msg.Trim());
                    if (ok)
                    {
                        anyOk = true;
                    }
                    else
                    {
                        Log($"BLOCKED: sec_devdrive ({vol}): {ClassifyWriteFailure(null, msg)}");
                    }
                }
                catch (Exception ex)
                {
                    Log($"BLOCKED: sec_devdrive ({vol}): {ClassifyWriteFailure(null, ex.Message)}");
                }
            }

            Log($">> [DEVDRIVE] summary — protection {(protectOn ? "ON (default filter policy)" : "OFF (detachable/performance mode)")}, " +
                $"volumes processed: {drives.Count}, ok={anyOk}");
            return anyOk;
        }

        private static readonly string ExclusionsFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "exclusions_added.json");

        /// <summary>Drives eligible for exclusion: ready Fixed/Removable volumes.</summary>
        private static List<string> GetExclusionCandidateDrives()
        {
            var result = new List<string>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                    result.Add(d.RootDirectory.FullName);
                }
            }
            catch { }
            return result;
        }

        /// <summary>Apply exclusions ON via Add-MpPreference per drive; persist our list.</summary>
        private bool ApplyExclusionsOn(List<string> addedOk, List<string> blocked)
        {
            bool anyOk = false;
            var drives = GetExclusionCandidateDrives();
            if (drives.Count == 0)
            {
                blocked.Add("sec_exclusion: no ready Fixed/Removable drives found");
                return false;
            }

            var ours = new List<string>();
            foreach (var drive in drives)
            {
                try
                {
                    // -ErrorAction Stop so a Defender refusal becomes a catchable failure.
                    var script = $"Add-MpPreference -ExclusionPath '{drive}' -ErrorAction Stop;";
                    Log($"[EXCLUSION] adding '{drive}' via Add-MpPreference...");
                    var (ok, msg) = ProcessHelper.RunPowerShell(script);
                    if (ok)
                    {
                        ours.Add(drive);
                        addedOk.Add(drive);
                        anyOk = true;
                        Log($">> [EXCLUSION] OK: '{drive}' added to Defender exclusions.");
                    }
                    else
                    {
                        blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, msg)}");
                    }
                }
                catch (Exception ex)
                {
                    blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, ex.Message)}");
                }
            }

            try
            {
                File.WriteAllText(ExclusionsFilePath,
                    Newtonsoft.Json.JsonConvert.SerializeObject(ours, Newtonsoft.Json.Formatting.Indented));
            }
            catch (Exception ex)
            {
                Log($">> [EXCLUSION] failed to save exclusions_added.json: {ex.Message}");
            }
            Log($">> [EXCLUSION] ON summary — added ({addedOk.Count}): {string.Join(", ", addedOk)}" +
                (blocked.Count > 0 ? $" | BLOCKED ({blocked.Count}): {string.Join(" | ", blocked)}" : ""));
            return anyOk;
        }

        /// <summary>Remove ONLY the drives this app previously added; never touch manual ones.</summary>
        private bool ApplyExclusionsOff(List<string> removedOk, List<string> blocked)
        {
            var ours = new List<string>();
            try
            {
                if (File.Exists(ExclusionsFilePath))
                    ours = Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(
                               File.ReadAllText(ExclusionsFilePath)) ?? new List<string>();
            }
            catch (Exception ex)
            {
                Log($">> [EXCLUSION] could not read exclusions_added.json ({ex.Message}) — nothing will be removed.");
                return false;
            }

            if (ours.Count == 0)
            {
                Log(">> [EXCLUSION] no app-managed exclusions saved — user-manual exclusions untouched.");
                return true;
            }

            bool anyOk = false;
            foreach (var drive in ours)
            {
                try
                {
                    var script = $"Remove-MpPreference -ExclusionPath '{drive}' -ErrorAction Stop;";
                    Log($"[EXCLUSION] removing app-added '{drive}' via Remove-MpPreference...");
                    var (ok, msg) = ProcessHelper.RunPowerShell(script);
                    if (ok) { removedOk.Add(drive); anyOk = true; }
                    else blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, msg)}");
                }
                catch (Exception ex)
                {
                    blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, ex.Message)}");
                }
            }

            try { File.Delete(ExclusionsFilePath); } catch { }
            Log($">> [EXCLUSION] OFF summary — removed ({removedOk.Count}): {string.Join(", ", removedOk)}" +
                (blocked.Count > 0 ? $" | BLOCKED ({blocked.Count}): {string.Join(" | ", blocked)}" : ""));
            return anyOk;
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