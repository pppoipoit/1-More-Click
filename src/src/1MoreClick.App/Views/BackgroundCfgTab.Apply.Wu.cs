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
        private void LoadWuState(Dictionary<string, object> snapshotSeed)
        {
            foreach (var id in WuItemIds)
            {
                var item = _allItems?.FirstOrDefault(i => i.Id == id);
                if (item == null) continue;
                var current = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                item.IsOn = ComputeIsOn(item, current);
                item.IsPending = false; item.PendingState = false;
                snapshotSeed[item.Id] = current;
                Log($"[LOAD] WU {item.Id}: registry={current ?? "null"}, IsOn={item.IsOn}");
            }
            ReverseMapMacroState();
        }

        private void ComputeMacroStates()
        {
            // Reset custom flag
            _isCustom = false;

            // Extreme modes take precedence
            if (_paradise7Extreme)
            {
                // Paradise7 extreme: all 8 ON
                foreach (var id in WuItemIds)
                {
                    _macroDesired[id] = true;
                }
            }
            else if (_deadEndExtreme)
            {
                // DeadEnd extreme: all 8 OFF
                foreach (var id in WuItemIds)
                {
                    _macroDesired[id] = false;
                }
            }
            else
            {
                // Normal macro mapping
                bool deadEnd = _macroState.DeadEnd;

                // Engine: (OS || Driver) && !DeadEnd
                bool engine = (_macroState.OS || _macroState.Driver) && !deadEnd;

                var desired = new Dictionary<string, bool>();

                desired["wu_service"] = !deadEnd && engine;
                desired["wu_uso"] = !deadEnd && engine;
                desired["wu_medic"] = !deadEnd && engine;
                desired["wu_os"] = _macroState.OS;
                desired["wu_latest"] = _macroState.OS;
                desired["wu_msprod"] = _macroState.OS;
                desired["wu_driver"] = _macroState.Driver;
                desired["wu_store"] = _macroState.Store;

                if (deadEnd)
                {
                    foreach (var id in WuItemIds)
                    {
                        desired[id] = false;
                    }
                }

                _macroDesired = desired;
            }

            // Update all item IsPending/IsOn states
            for (int i = 0; i < WuItemIds.Length; i++)
            {
                string id = WuItemIds[i];
                bool targetIsOn = _macroDesired[id];
                var item = _allItems?.FirstOrDefault(i => i.Id == id);
                if (item != null)
                {
                    item.IsPending = true;
                    item.PendingState = targetIsOn;
                    item.IsOn = targetIsOn;
                    item.IsBlocked = false; // B-3 Phase 2: a fresh queue clears any prior BLOCKED chip
                }
            }
            RenderList();
        }

        private bool _hasAppliedHEADSHOT = false;
        private bool _deadEndExtreme = false;   // true when DeadEnd extreme is active (all OFF + locked)
        private bool _paradise7Extreme = false; // true when Paradise7 extreme is active (all ON + locked)

        // Paradise7 toggle: sets OS=Driver=Store=ON, DeadEnd=OFF; queues all 8 ON; locks other HEADSHOT+SUPERCOMBO toggles
        private void ReverseMapMacroState()
        {
            // ── ON-LOAD DEBUG: capture what the app actually sees for all 8 WU items
            // BEFORE any extreme-mode decision is made. null = not loaded / uninitialized.
            var states = WuItemIds.Select(id =>
            {
                var item = _allItems?.FirstOrDefault(i => i.Id == id);
                if (item == null) return (Id: id, State: (bool?)null);
                return (Id: id, State: item.IsPending ? item.PendingState : item.IsOn);
            }).ToArray();

            Log("On-load WU states: " +
                string.Join(", ", states.Select(s => $"{s.Id}={(s.State == null ? "null" : s.State.Value ? "true" : "false")}")));

            // ── STRICT EXTREME EVALUATION ──
            // Only when ALL 8 items are fully loaded AND all strictly equal the same
            // polarity may an extreme mode be enabled. Any null/uninitialized/mixed
            // state means BOTH extremes stay OFF and the board stays unlocked.
            bool allLoaded = states.All(s => s.State.HasValue);
            bool allOff    = allLoaded && states.All(s => s.State == false);
            bool allOn     = allLoaded && states.All(s => s.State == true);

            Log($"[DEBUG-REVMAP] All 8 WU = false? Checking... allLoaded={allLoaded}, allOff={allOff}, allOn={allOn}");

            // Extreme flags must be set BEFORE the first render so the lock is baked in
            // from the very first RenderWuUi() pass (deadEnd = all OFF, paradise7 = all ON).
            _deadEndExtreme = allOff;
            _paradise7Extreme = allOn;

            // Derive macro heads strictly from the same loaded states (null = OFF for macro purposes).
            bool? osState     = states.FirstOrDefault(s => s.Id == "wu_os").State;
            bool? latestState = states.FirstOrDefault(s => s.Id == "wu_latest").State;
            bool? msprodState = states.FirstOrDefault(s => s.Id == "wu_msprod").State;
            bool? driverState = states.FirstOrDefault(s => s.Id == "wu_driver").State;
            bool? storeState  = states.FirstOrDefault(s => s.Id == "wu_store").State;

            bool osMacro = osState == true && latestState == true && msprodState == true;
            bool driverMacro = driverState == true;
            bool storeMacro = storeState == true;
            _macroState = (allOff, osMacro, driverMacro, storeMacro, allOn);
            _macroDesired = new Dictionary<string, bool>();
            foreach (var id in WuItemIds) _macroDesired[id] = GetItemIsOn(id);

            Log($"[DEBUG-REVMAP] Result: Paradise7={_macroState.Paradise7}, DeadEnd={_macroState.DeadEnd}, P7ext={_paradise7Extreme}, DEext={_deadEndExtreme}");
        }

        private void ApplyParadise7()
        {
            _macroState = (false, true, true, true, true); // OS=1, Driver=1, Store=1, DeadEnd=0, Paradise7=1
            _paradise7Extreme = true;  // Lock other toggles (must be set BEFORE ComputeMacroStates so the extreme branch runs)
            _deadEndExtreme = false;
            ComputeMacroStates();      // sets all 8 ON + re-renders (lock baked in via render path)
            Log("[HEADSHOT] Paradise7 applied: OS=1, Driver=1, Store=1, DeadEnd=0, Paradise7=1");
        }

        // ── HEADSHOT / SUPERCOMBO UI rendering (code-behind, built-in controls only) ─────

        private static readonly (string Tag, string Label, string Hint)[] HeadshotCards = new[]
        {
            ("deadEnd", "💀 DeadEnd",       "Master override: forces all OFF"),
            ("os",      "🖥️ OS Update",    "Windows OS updates"),
            ("driver",  "🖥️ Driver Update","Driver updates"),
            ("store",   "🛒 Microsoft Store","Microsoft Store updates"),
            ("paradise7", "✨ Paradise7",   "Extreme: all 8 ON + lock board"),
        };

        private Expander _headshotExpander;
        private StackPanel _headshotPanel;
        private Expander _supercomboExpander;
        private StackPanel _supercomboPanel;

        private void UpdateHeadshotButtonStates()
        {
            if (_headshotPanel == null) return;
            foreach (var card in HeadshotCards)
            {
                // Toggles are now nested inside per-card Border>Grid rows, so search the logical tree.
                var btn = FindLogicalChildren<ToggleButton>(_headshotPanel).FirstOrDefault(b => b.Tag?.ToString() == card.Tag);
                if (btn == null) continue;
                if (card.Tag == "deadEnd") btn.IsChecked = _macroState.DeadEnd;
                else if (card.Tag == "os") btn.IsChecked = _macroState.OS;
                else if (card.Tag == "driver") btn.IsChecked = _macroState.Driver;
                else if (card.Tag == "store") btn.IsChecked = _macroState.Store;
                else if (card.Tag == "paradise7") btn.IsChecked = _macroState.Paradise7;

                // NOTE: IsEnabled / Opacity are baked in the render path (RenderWuUi /
                // RenderSupercomboToggles) so the lock survives re-renders. Do NOT override
                // them here — that would wipe the extreme lock on every render pass.
            }
        }

        /// <summary>Recursively walks the logical tree of <paramref name="parent"/> yielding every
        /// descendant of type <typeparamref name="T"/>. Logical tree (not visual) is used because the
        /// HEADSHOT toggles are populated immediately when the rows are built, before layout runs.</summary>
        private static IEnumerable<T> FindLogicalChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            foreach (var childObj in LogicalTreeHelper.GetChildren(parent))
            {
                var child = childObj as DependencyObject;
                if (child is T match) yield return match;
                if (child != null)
                    foreach (var sub in FindLogicalChildren<T>(child))
                        yield return sub;
            }
        }

        private static bool IsWuServiceItem(CfgItemVm item)
            => item != null && WuServiceIds.Contains(item.Id);

        /// <summary>Enumeration of internal fixed-drive roots (e.g. "C:\", "D:\").
        /// DriveType == 3 (Fixed Disk) only — USB/Removable/Network drives are skipped.</summary>
        private static object GetValueToApply(CfgItemVm item, bool turnOn)
        {
            if (turnOn)
            {
                // Use OnValue for the "ON" state if specified, otherwise fall back to CfgValue
                return item.OnValue ?? item.CfgValue;
            }
            // OFF state uses DefaultValue (Windows default)
            return item.DefaultValue;
        }

        private void NormalizeWuSnapshotKeys(Dictionary<string, object> snap)
        {
            // Map old snapshot keys to new keys for backward compatibility.
            // WU — old keys (pre-fix) -> new keys:
            //   wu_never, wu_store_off, wu_ci_off, wu_driver_off, wu_msprod_off
            //   -> wu_os, wu_store, (removed), wu_driver, wu_msprod
            // B-3 P4 defender merge — old key -> new key:
            //   enc_off (legacy `defender` category, deleted) -> sec_devencrypt.
            //   Same registry value (PreventDeviceEncryption), so the raw snapshot
            //   value carries over 1:1 and OriDef keeps its delete-if-absent semantics.
            var mapping = new Dictionary<string, string>
            {
                { "wu_never", "wu_os" },
                { "wu_store_off", "wu_store" },
                { "wu_driver_off", "wu_driver" },
                { "wu_msprod_off", "wu_msprod" },
                { "enc_off", "sec_devencrypt" },
                // wu_ci_off has no direct new key mapping (was removed/replaced)
            };

            foreach (var kvp in mapping)
            {
                string oldKey = kvp.Key;
                string newKey = kvp.Value;

                if (snap.ContainsKey(oldKey) && snap[oldKey] != null)
                {
                    // If new key doesn't exist or is null, copy from old key
                    if (!snap.ContainsKey(newKey) || snap[newKey] == null)
                    {
                        snap[newKey] = snap[oldKey];
                        Log($"[COMPAT] Mapped snapshot key '{oldKey}' -> '{newKey}' = {snap[oldKey]}");
                    }
                }
            }
        }
        // ── B-3 PHASE 3: Windows Security full catalog ────────────────────────────────
        // Truthful hardening rules:
        //   * Every write goes through WriteValueWithAclBypass + ClassifyWriteFailure
        //     (no new write paths).
        //   * Per-item try/catch; a single failure never aborts the batch.
        //   * RTP durability check: after an OFF write, wait 3s and re-read. If Defender's
        //     self-defense reverted it -> BLOCKED with the real reason. No fake OK.
        //   * win_defender runtime verification: registry alone is not enough on modern
        //     Win10/11 — MsMpEng/WinDefend must actually stop, else BLOCKED (A2).
        // B-3 P4: legacy tamper_off deleted — sec_tamper is now the first write of the batch.
        private static readonly string[] SecurityOrderFirst = { "sec_tamper", "sec_defender" };
        private static readonly string[] SecuritySubItemIds =
        {
            "sec_rtp", "sec_cloudprot", "sec_samplesubmit",
            "sec_ss_defender", "sec_ss_edge", "sec_ss_store", "sec_pua"
        };

        /// <summary>True when the Defender engine is still running (process or service).</summary>
        private Task<(bool ok, string error)> RunWmiRepairAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var (ok, msg) = ProcessHelper.RunCommand("winmgmt /salvagerepository");
                    if (ok) return (true, msg);

                    Log($"[LAZARUS] WMI salvage failed ({msg}) → trying /resetrepository...");
                    var (ok2, msg2) = ProcessHelper.RunCommand("winmgmt /resetrepository");
                    if (ok2) return (true, msg2);
                    return (false, $"{msg2} (salvage: {msg})");
                }
                catch (Exception ex)
                {
                    return (false, ex.Message);
                }
            });
        }

        /// <summary>
        /// Step 2 — ACL reset on the WU cache roots (icacls /reset /t /c /q).
        /// Returns failure only if ANY path fails; never throws.
        /// </summary>
        private Task<(bool ok, string error)> AttemptAclResetAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var paths = new[]
                    {
                        @"C:\Windows\SoftwareDistribution",
                        @"C:\Windows\System32\catroot2"
                    };
                    var errors = new List<string>();
                    foreach (var path in paths)
                    {
                        var (ok, msg) = ProcessHelper.RunCommand($"icacls \"{path}\" /reset /t /c /q");
                        if (!ok) errors.Add($"{path}: {msg}");
                    }
                    return errors.Count == 0
                        ? (true, "")
                        : (false, string.Join(" | ", errors));
                }
                catch (Exception ex)
                {
                    return (false, ex.Message);
                }
            });
        }



        /// <summary>
        /// Step 3 — Cache purge: stop WU services, rename the cache folders, then
        /// restart services only where the app's wu_service / wu_uso toggles are ON.
        /// LAZ2 thread fix: toggle states are captured on the UI thread by the caller
        /// and passed in — no _allItems access from this background thread.
        /// </summary>
        private Task<(bool ok, string error)> AttemptStoreResetAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    const string script =
                        "Get-AppxPackage -AllUsers *WindowsStore* | ForEach { Add-AppxPackage -DisableDevelopmentMode -Register \"$($_.InstallLocation)\\AppXManifest.xml\" }";
                    var (appxOk, appxMsg) = ProcessHelper.RunPowerShell(script);

                    // LAZ6 A - Store cache reset. ALWAYS runs, AFTER the AppX re-register.
                    // Build-machine probe (Win11 24H2 26100 / Store 22401.1400.6.0):
                    //   "wsreset.exe -i" exits code 0 in ~2s, opens NO Store window and
                    //   prints nothing, yet it does clear the cache (marker files inside
                    //   ...\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache were deleted,
                    //   children 2 -> 0). => SILENT = YES, so the "-i" variant is used and
                    //   no Store window ever has to be closed here.
                    // A reset failure NEVER aborts the step: the Store Reset result stays
                    // the AppX re-register outcome, the reset is only logged.
                    var (wsOk, wsMsg) = ProcessHelper.RunCommand("wsreset.exe -i", 60000, null);
                    Log($"[LAZARUS] Store cache reset: {(wsOk ? "OK" : "FAIL")} - variant wsreset.exe -i (silent, 60s timeout): {wsMsg}");

                    return (appxOk, appxMsg);
                }
                catch (Exception ex)
                {
                    return (false, ex.Message);
                }
            });
        }

        // ================================================================
        // LAZ6 - optional stage 2: DEEP REPAIR (opt-in only).
        // DISM RestoreHealth + sfc /scannow (both streamed live into the pipeline log with
        // a custom timeout), then a WU cache wipe that deletes the CONTENTS of
        // SoftwareDistribution / catroot2 only - the folders themselves are NEVER renamed
        // or deleted (System32 ACL lesson: rename/delete breaks the OS, contents are safe).
        // Every sub-step runs INDEPENDENTLY and is logged PASS / FAIL / SKIP: one failure
        // never aborts the rest of the run. Lives inside Task.Run so the modal dialog stays
        // responsive (buttons disabled + 1s elapsed caption). No reboot / shutdown API.
        // ================================================================

        // LAZ6 stage-2 timeouts (ms).
        private const int DeepRepairDismTimeoutMs = 3600000; // 60 min - DISM RestoreHealth
        private const int DeepRepairSfcTimeoutMs  = 1800000; // 30 min - sfc /scannow

        /// <summary>
        /// LAZ6 stage 2 (opt-in). Sub-steps, each independent:
        ///   a) DISM /Online /Cleanup-Image /RestoreHealth (streamed, 3600s timeout)
        ///   b) sfc /scannow                                (streamed, 1800s timeout)
        ///   c) net stop wuauserv / UsoSvc / cryptSvc /y    ("service is not started" = OK-SKIP)
        ///   d) delete the CONTENTS of SoftwareDistribution + catroot2 (recursive, children
        ///      only; every locked child = SKIP + name, then continue)
        ///   e) net start per the wu_service / wu_uso toggles captured on the UI thread
        ///      (+ cryptSvc only when it was really stopped in (c))
        ///   f) summary "[LAZARUS] Deep Repair: n/m sub-steps OK"
        /// </summary>
    }
}
