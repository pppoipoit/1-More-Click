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
        private async Task RunLazarusRescueAsync(bool deepRepair, Action onStage2Started)
        {
            string snapPath = EnsureRescueSnapshot();
            Log("[LAZARUS] Pre-rescue snapshot -> " + snapPath);

            // LAZ2: capture toggle states + WU catalog specs on the UI thread now.
            bool wuServiceOn = IsToggleOn("wu_service");
            bool wuUsoOn = IsToggleOn("wu_uso");
            List<ReviveItemSpec> reviveSpecs = CaptureReviveSpecs();

            // Run all 5 steps INDEPENDENTLY - never abort on failure.
            var results = new List<(string name, bool ok, string error)>();

            var (wmiOk, wmiErr) = await RunWmiRepairAsync();
            results.Add(("WMI Repair", wmiOk, wmiErr));

            var (aclOk, aclErr) = await AttemptAclResetAsync();
            results.Add(("ACL Reset", aclOk, aclErr));

            // LAZ2 - new step: re-enable hard-disabled Windows Update (engine + raw).
            var (reviveOk, reviveErr) = await AttemptReviveAsync(reviveSpecs);
            results.Add(("Hard-Disable Revive", reviveOk, reviveErr));

            var (cacheOk, cacheErr) = await AttemptCachePurgeAsync(wuServiceOn, wuUsoOn);
            results.Add(("Cache Purge", cacheOk, cacheErr));

            var (storeOk, storeErr) = await AttemptStoreResetAsync();
            results.Add(("Store Reset", storeOk, storeErr));

            // LAZ6 - optional stage 2 (opt-in via the confirm-dialog checkbox). The flag
            // was captured on the UI thread; the work itself lives inside Task.Run so the
            // modal dialog stays responsive and its elapsed-time caption keeps ticking.
            // Stage 2 never affects the steps above and never aborts the run.
            bool deepRan = false;
            if (deepRepair)
            {
                deepRan = true;
                if (onStage2Started != null) onStage2Started();
                var (deepOk, deepErr) = await RunDeepRepairAsync(wuServiceOn, wuUsoOn);
                results.Add(("Deep Repair", deepOk, deepErr));
            }

            // Append result lines to the pipeline log (existing writer).
            foreach (var r in results)
            {
                if (r.ok)
                    Log("[LAZARUS] " + r.name + ": PASS");
                else
                    Log("[LAZARUS] " + r.name + ": FAIL - " + r.error);
            }

            // Final summary.
            var allPassed = results.All(x => x.ok);
            Log(allPassed ? "LAZARUS PIT: All steps completed. Reboot recommended."
                          : "LAZARUS PIT: Some steps failed. Check log above.");
            // LAZ3 - post-run notice modal (card style, AccentBrush info icon).
            // NO reboot API is called anywhere - only the message recommends it.
            var resultDialog = new LazarusResultDialog(Window.GetWindow(this), allPassed, deepRan);
            resultDialog.ShowDialog();
        }

        // LAZ3 - always-fresh rescue snapshot: every RUN RESCUE writes a NEW
        // timestamped file snapshots\lazarus_rescue_<yyyyMMdd_HHmmss>.json with the
        // current settings payload - the SnapshotManager reuse branch is gone.
        // Old files remain (no auto-delete). Returns the path actually used
        // (reported to the pipeline log by the caller).
        private string EnsureRescueSnapshot()
        {
            try
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "snapshots");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir,
                    "lazarus_rescue_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json");
                var items = new List<object>();
                if (_allItems != null)
                {
                    foreach (var i in _allItems.Where(x => !x.IsMergedRow))
                    {
                        bool exportedIsOn = i.IsPending ? i.PendingState : i.IsOn;
                        items.Add(new { i.Id, i.Category, IsOn = exportedIsOn });
                    }
                }
                var payload = new
                {
                    kind = "lazarus_rescue_pre_snapshot",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    items
                };
                File.WriteAllText(path,
                    Newtonsoft.Json.JsonConvert.SerializeObject(payload, Newtonsoft.Json.Formatting.Indented));
                return path;
            }
            catch (Exception ex)
            {
                return "(snapshot export FAILED - " + ex.Message + ")";
            }
        }

        /// <summary>
        /// Applies one Phase-3 security item with truthful verification. Returns
        /// "OK" | "BLOCKED". Uses only existing write paths (ACL-bypass helper).
        /// </summary>
        private List<ReviveItemSpec> CaptureReviveSpecs()
        {
            var specs = new List<ReviveItemSpec>();
            if (_allItems == null) return specs;
            foreach (var item in _allItems.Where(i => i.Category == "wu" && !i.IsMergedRow && !i.IsCmdType && i.Key != null))
            {
                specs.Add(new ReviveItemSpec
                {
                    Id = item.Id,
                    Label = item.Label,
                    Hive = item.Hive,
                    Key = item.Key,
                    ValueName = item.ValueName,
                    ValueType = item.ValueType,
                    Desired = GetValueToApply(item, true),
                    // Same routing the toggle engine uses in ApplyToggle: WU service
                    // keys (wu_service/wu_medic/wu_uso) are ACL-locked → bypass.
                    UseAclBypass = IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security"
                });
            }
            return specs;
        }

        /// <summary>
        /// LAZ2 Step 3 — Hard-Disable Revive: sets every Windows Update category
        /// item to its System Default via the existing toggle engine, then enforces
        /// the service start types not covered (or not matched) by the engine:
        /// wuauserv=Manual(3), UsoSvc=Manual(3), cryptSvc=Auto(2), WaaSMedicSvc=Manual(3).
        /// Logs which services came from the engine vs raw. Never throws.
        /// </summary>
        private Task<(bool ok, string error)> AttemptReviveAsync(List<ReviveItemSpec> specs)
        {
            return Task.Run(() =>
            {
                try
                {
                    var errors = new List<string>();

                    // 1. Engine pass — same write routing as ApplyToggle.
                    foreach (var s in specs)
                    {
                        try
                        {
                            Log($"[LAZARUS] Revive engine: {s.Id} -> {s.Desired} ({s.Label})");
                            var (ok, msg) = s.UseAclBypass
                                ? RegistryHelper.WriteValueWithAclBypass(s.Hive, s.Key, s.ValueName, s.Desired, s.ValueType)
                                : RegistryHelper.WriteValue(s.Hive, s.Key, s.ValueName, s.Desired, s.ValueType);
                            var actual = RegistryHelper.ReadValue(s.Hive, s.Key, s.ValueName);
                            bool verified = ok && actual?.ToString() == s.Desired?.ToString();
                            Log($"[LAZARUS] Revive engine verify: {s.Id} desired={s.Desired}, actual={actual ?? "null"} -> {(verified ? "OK" : "FAILED")}");
                            if (!verified)
                                errors.Add($"engine {s.Id}: {(ok ? "verify mismatch" : msg)}");
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"engine {s.Id}: {ex.Message}");
                        }
                    }

                    // 2. Raw pass — service start types. wuauserv/WaaSMedicSvc/UsoSvc
                    //    ARE covered by the engine (wu_service/wu_medic/wu_uso) but
                    //    UsoSvc's engine System Default is Auto(2) while the rescue
                    //    target is Manual(3) → raw override. cryptSvc is NOT in the
                    //    engine at all → raw.
                    var rawTargets = new[]
                    {
                        (svc: "wuauserv",     key: @"SYSTEM\CurrentControlSet\Services\wuauserv",     start: 3),
                        (svc: "UsoSvc",       key: @"SYSTEM\CurrentControlSet\Services\UsoSvc",       start: 3),
                        (svc: "cryptSvc",     key: @"SYSTEM\CurrentControlSet\Services\cryptSvc",     start: 2),
                        (svc: "WaaSMedicSvc", key: @"SYSTEM\CurrentControlSet\Services\WaaSMedicSvc", start: 3)
                    };
                    var coverage = new List<string>();
                    foreach (var t in rawTargets)
                    {
                        var engineSpec = specs.FirstOrDefault(sp =>
                            sp.ValueName == "Start" &&
                            string.Equals(sp.Key, t.key, StringComparison.OrdinalIgnoreCase));
                        if (engineSpec != null && engineSpec.Desired?.ToString() == t.start.ToString())
                        {
                            // Engine already produced the target start type — no raw write.
                            coverage.Add($"{t.svc}=engine({engineSpec.Desired})");
                            continue;
                        }

                        // Services keys are ACL-locked → take-ownership bypass (same helper).
                        var (ok, msg) = RegistryHelper.WriteValueWithAclBypass("HKLM", t.key, "Start", t.start, "DWORD");
                        var actual = RegistryHelper.ReadValue("HKLM", t.key, "Start");
                        bool good = ok && actual?.ToString() == t.start.ToString();
                        coverage.Add(engineSpec != null
                            ? $"{t.svc}=raw({t.start}; engine gave {engineSpec.Desired})"
                            : $"{t.svc}=raw({t.start})");
                        Log($"[LAZARUS] Revive raw: {t.svc} Start={t.start} -> {(good ? "OK" : "FAILED " + msg)}");
                        if (!good)
                            errors.Add($"raw {t.svc}: {(ok ? "verify mismatch" : msg)}");
                    }

                    Log("[LAZARUS] Revive coverage: " + string.Join(", ", coverage));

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
        /// Step 1 — WMI repair. Try to salvage the repository first; if that exits
        /// non-zero, fall back to a full reset. Returns (success, error).
        /// </summary>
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
        private Task<(bool ok, string error)> AttemptCachePurgeAsync(bool restartWuauserv, bool restartUsoSvc)
        {
            return Task.Run(() =>
            {
                try
                {
                    var errors = new List<string>();

                    // 1. Stop WU-related services (non-fatal if already stopped).
                    // LAZ3 robustness: "service is not started" = already stopped /
                    // not installed -> log OK-SKIP instead of an error; remember if
                    // cryptSvc could not be stopped so the catroot2 rename below can
                    // be SKIPped (cryptSvc holds the lock) instead of FAIL.
                    bool cryptSvcStopFailed = false;
                    foreach (var svc in new[] { "wuauserv", "UsoSvc", "cryptSvc" })
                    {
                        var (ok, msg) = ProcessHelper.RunCommand($"net stop {svc} /y");
                        if (ok)
                        {
                            Log($"[LAZARUS] CachePurge: {svc} stopped.");
                        }
                        else if (msg != null && msg.IndexOf("not started", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Log($"[LAZARUS] CachePurge: {svc} OK-SKIP (service is not started).");
                        }
                        else
                        {
                            Log($"[LAZARUS] CachePurge: {svc} not stopped ({msg}).");
                            if (svc == "cryptSvc") cryptSvcStopFailed = true;
                        }
                    }

                    // 2. Rename the cache folders to .bak (drop old bak first).
                    // LAZ3 robustness: when cryptSvc could not be stopped it still
                    // holds a lock on catroot2 -> log that rename as SKIP (NOT FAIL)
                    // and continue the pipeline.
                    var folders = new[]
                    {
                        (src: @"C:\Windows\SoftwareDistribution", bak: @"C:\Windows\SoftwareDistribution.bak"),
                        (src: @"C:\Windows\System32\catroot2",     bak: @"C:\Windows\System32\catroot2.bak")
                    };
                    foreach (var f in folders)
                    {
                        bool isCatroot2 = f.src.IndexOf("catroot2", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (isCatroot2 && cryptSvcStopFailed)
                        {
                            Log("[LAZARUS] CachePurge: SKIP catroot2 rename (cryptSvc holding lock - continue).");
                            continue;
                        }
                        try
                        {
                            if (Directory.Exists(f.bak)) Directory.Delete(f.bak, recursive: true);
                            if (Directory.Exists(f.src)) Directory.Move(f.src, f.bak);
                            Log($"[LAZARUS] CachePurge: renamed {f.src} -> {f.bak}");
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"rename {f.src}: {ex.Message}");
                        }
                    }

                    // 3. Restart services only where the matching toggles were ON
                    //    (captured on the UI thread before this background work).
                    if (restartWuauserv)
                    {
                        // LAZ3 robustness: start failing with error 2186 (service not
                        // responding) is transient - wait 3s and retry once before log.
                        var (ok, msg) = ProcessHelper.RunCommand("net start wuauserv");
                        if (!ok && msg != null && msg.IndexOf("2186", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Log("[LAZARUS] CachePurge: wuauserv start error 2186 - waiting 3s, retrying once.");
                            System.Threading.Thread.Sleep(3000);
                            (ok, msg) = ProcessHelper.RunCommand("net start wuauserv");
                        }
                        Log($"[LAZARUS] CachePurge: wuauserv restart {(ok ? "OK" : "FAIL")} - {msg}");
                        if (!ok) errors.Add($"restart wuauserv: {msg}");
                    }
                    else
                    {
                        Log("[LAZARUS] CachePurge: wu_service toggle OFF → skipping wuauserv restart.");
                    }

                    if (restartUsoSvc)
                    {
                        var (ok, msg) = ProcessHelper.RunCommand("net start UsoSvc");
                        Log($"[LAZARUS] CachePurge: UsoSvc restart {(ok ? "OK" : "FAIL")} - {msg}");
                        if (!ok) errors.Add($"restart UsoSvc: {msg}");
                    }
                    else
                    {
                        Log("[LAZARUS] CachePurge: wu_uso toggle OFF → skipping UsoSvc restart.");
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
        /// Step 4 — Store re-register via PowerShell (re-install the Store app packages
        /// for all users from their on-disk manifests).
        /// </summary>
        /// LAZ6: after the AppX re-register it always runs "wsreset.exe -i" (silent Store cache reset).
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
        private Task<(bool ok, string error)> RunDeepRepairAsync(bool restartWuauserv, bool restartUsoSvc)
        {
            return Task.Run(() =>
            {
                var subs = new List<(string name, bool ok, string note)>();
                bool cryptSvcStopped = false;

                try
                {                    // (a) DISM RestoreHealth - stdout/stderr streamed live through Log()
                    // (Log marshals to the UI thread: the LAZ2 streaming path).
                    Log("[LAZARUS] DeepRepair: (a) DISM /Online /Cleanup-Image /RestoreHealth - up to 60 min, do not interrupt.");
                    var (dismOk, dismMsg) = ProcessHelper.RunCommand(
                        "DISM /Online /Cleanup-Image /RestoreHealth", DeepRepairDismTimeoutMs, Log);
                    subs.Add(("DISM RestoreHealth", dismOk, dismMsg));
                    Log($"[LAZARUS] DeepRepair: DISM RestoreHealth: {(dismOk ? "PASS" : "FAIL")} - {dismMsg}");

                    // (b) SFC
                    Log("[LAZARUS] DeepRepair: (b) sfc /scannow - up to 30 min, do not interrupt.");
                    var (sfcOk, sfcMsg) = ProcessHelper.RunCommand("sfc /scannow", DeepRepairSfcTimeoutMs, Log);
                    subs.Add(("SFC scannow", sfcOk, sfcMsg));
                    Log($"[LAZARUS] DeepRepair: SFC: {(sfcOk ? "PASS" : "FAIL")} - {sfcMsg}");

                    // (c) stop the WU services. "service is not started" is NOT a failure.
                    bool stopOk = true;
                    foreach (var svc in new[] { "wuauserv", "UsoSvc", "cryptSvc" })
                    {
                        var (ok, msg) = ProcessHelper.RunCommand($"net stop {svc} /y");
                        if (!IsServiceRunningNow(svc))
                        {
                            Log(ok
                                ? $"[LAZARUS] DeepRepair: {svc} stopped."
                                : $"[LAZARUS] DeepRepair: {svc} OK-SKIP (service is not started).");
                            if (svc == "cryptSvc") cryptSvcStopped = true;
                        }
                        else
                        {
                            Log($"[LAZARUS] DeepRepair: {svc} FAIL - still running after net stop ({msg}).");
                            stopOk = false;
                        }
                    }
                    subs.Add(("Stop WU services", stopOk, stopOk ? "" : "one or more services are still running"));                    // (d) wipe the CONTENTS only - the folders themselves stay untouched.
                    foreach (var folder in new[] { @"C:\Windows\SoftwareDistribution", @"C:\Windows\System32\catroot2" })
                    {
                        string label = Path.GetFileName(folder);
                        if (!Directory.Exists(folder))
                        {
                            Log($"[LAZARUS] DeepRepair: {label} SKIP (folder not found).");
                            subs.Add((label + " contents", true, "folder not found"));
                            continue;
                        }
                        try
                        {
                            int deleted = 0, skipped = 0;
                            foreach (var child in Directory.GetFileSystemEntries(folder))
                            {
                                try
                                {
                                    if (Directory.Exists(child)) Directory.Delete(child, recursive: true);
                                    else File.Delete(child);
                                    deleted++;
                                }
                                catch (Exception exChild)
                                {
                                    // locked child (still in use) - log SKIP + name, keep going
                                    skipped++;
                                    Log($"[LAZARUS] DeepRepair: {label} SKIP {Path.GetFileName(child)} ({exChild.Message})");
                                }
                            }
                            Log($"[LAZARUS] DeepRepair: {label} contents: deleted={deleted}, skipped={skipped} (folder itself kept).");
                            subs.Add((label + " contents", true, $"deleted={deleted}, skipped={skipped}"));
                        }
                        catch (Exception exRoot)
                        {
                            Log($"[LAZARUS] DeepRepair: {label} contents FAIL - {exRoot.Message}");
                            subs.Add((label + " contents", false, exRoot.Message));
                        }
                    }

                    // (e) restart only what the toggles ask for (both captured on the UI thread).
                    var restartErrors = new List<string>();
                    if (restartWuauserv)
                    {
                        var (ok, msg) = ProcessHelper.RunCommand("net start wuauserv");
                        Log($"[LAZARUS] DeepRepair: wuauserv restart {(ok ? "OK" : "FAIL")} - {msg}");
                        if (!ok) restartErrors.Add("restart wuauserv: " + msg);
                    }
                    else
                    {
                        Log("[LAZARUS] DeepRepair: wu_service toggle OFF -> skipping wuauserv restart.");
                    }
                    if (restartUsoSvc)
                    {
                        var (ok, msg) = ProcessHelper.RunCommand("net start UsoSvc");
                        Log($"[LAZARUS] DeepRepair: UsoSvc restart {(ok ? "OK" : "FAIL")} - {msg}");
                        if (!ok) restartErrors.Add("restart UsoSvc: " + msg);
                    }
                    else
                    {
                        Log("[LAZARUS] DeepRepair: wu_uso toggle OFF -> skipping UsoSvc restart.");
                    }
                    if (cryptSvcStopped)
                    {
                        var (ok, msg) = ProcessHelper.RunCommand("net start cryptSvc");
                        Log($"[LAZARUS] DeepRepair: cryptSvc restart {(ok ? "OK" : "FAIL")} - {msg}");
                        if (!ok) restartErrors.Add("restart cryptSvc: " + msg);
                    }
                    else
                    {
                        Log("[LAZARUS] DeepRepair: cryptSvc was not stopped in (c) -> skipping its restart.");
                    }
                    subs.Add(("Service restart", restartErrors.Count == 0, string.Join(" | ", restartErrors)));
                }
                catch (Exception ex)
                {
                    Log("[LAZARUS] DeepRepair: unexpected error - " + ex.Message);
                    subs.Add(("Deep Repair", false, ex.Message));
                }

                // (f) summary - "[LAZARUS] Deep Repair: n/m sub-steps OK".
                int okCount = subs.Count(x => x.ok);
                Log($"[LAZARUS] Deep Repair: {okCount}/{subs.Count} sub-steps OK");
                var failed = subs.Where(x => !x.ok).Select(x => x.name + ": " + x.note).ToList();
                return failed.Count == 0
                    ? (true, "")
                    : (false, string.Join(" | ", failed));
            });
        }

        /// <summary>LAZ6 - real OS service state, used for the FAIL vs OK-SKIP call after net stop.</summary>

    }
}