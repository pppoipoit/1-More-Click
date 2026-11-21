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

    }
}