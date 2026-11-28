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
        private readonly CfgItemVm[] _allItems;
        private string _os  = "win11";
        private string _cat = "explorer";
        private bool _hasUacPending = false;
        private bool _uacPendingState = false;
        private bool _hasActctrPending = false;
        private bool _actctrPendingState = false;

        private static readonly Dictionary<string, string> CatLabels = new()
        {
            { "explorer", "File Explorer" },
            { "system",   "System Settings" },
            { "wu",       "Windows Update" },
            // B-3 P4: legacy "defender" category deleted; its unique item (enc_off)
            // migrated here as sec_devencrypt. Label keeps the familiar name.
            { "security", "Windows Security" },
        };

        private static readonly Dictionary<string, string> MasterSwitchIds = new()
        {
            { "wu", "wu_master" },
            // A1: Defender master = EXTREME LOCK — reuse the same extreme-mode render
            // path as WU: master OFF grays+disables every security sub-toggle.
            // B-3 P5: id corrected to the real catalog id (was the stale legacy id
            // "win_defender" — the master lock had been silently dead since P4).
            { "security", "sec_defender" }
        };

        /// <summary>B-3 P5: resolved Defender-master id for the security category.
        /// Spec texts call this item "win_defender"; in the catalog it is sec_defender.</summary>
        private static string SecurityMasterId =>
            MasterSwitchIds.TryGetValue("security", out var mid) ? mid : null;
        private static int DetectOsBuild()
        {
            try
            {
                using (var baseKey = Microsoft.Win32.RegistryKey.OpenBaseKey(
                    Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64))
                using (var cv = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (int.TryParse(cv?.GetValue("CurrentBuildNumber") as string, out var b))
                        return b;
                }
            }
            catch { }
            try { return Environment.OSVersion.Version.Build; } catch { return 0; }
        }

        private const string UacPolicyKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
        private const string SecurityMaintenanceChecksBase = @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks";

        private static readonly (string ValueName, int DisabledValue, int DefaultValue)[] UacPolicyValues = new[]
        {
            ("EnableLUA", 0, 1),
            ("ConsentPromptBehaviorAdmin", 0, 5),
            ("PromptOnSecureDesktop", 0, 1),
            ("EnableInstallerDetection", 0, 1),
        };

        // ── actctr_off configuration moved to OneMoreClick.Services.ActionCenter ──

        // ── HEADSHOT / SUPERCOMBO macro mapping (pure function, re-evaluated on any change) ─────────────────────
        // Derives the 8 WU item ON/OFF states from the macro heads.
        //   engine = (OS || Driver) && !DeadEnd
        // DeadEnd ON forces ALL 8 items to OFF-state values.
        // Paradise7 button = (OS=1, Driver=1, Store=1, DeadEnd=0)
        // "Custom" when hand-flipped toggles don't match any preset combo.
        private (bool DeadEnd, bool OS, bool Driver, bool Store, bool Paradise7) _macroState = (false, false, false, false, false);
        private bool _isCustom = false;

        // The 8 WU items in their fixed order (matching RegistryCatalog)
        private static readonly string[] WuItemIds = new[] { "wu_service", "wu_uso", "wu_medic", "wu_os", "wu_latest", "wu_msprod", "wu_driver", "wu_store" };

        // ON-values for each WU item (from RegistryCatalog OnValue)
        private static readonly Dictionary<string, int> WuOnValues = new()
        {
            ["wu_service"] = 3,
            ["wu_uso"] = 2,
            ["wu_medic"] = 3,
            ["wu_os"] = 0,
            ["wu_latest"] = 1,
            ["wu_msprod"] = 1,
            ["wu_driver"] = 0,
            ["wu_store"] = 4
        };

        // OFF-values for each WU item (the inverse of OnValue, used when DeadEnd forces OFF)
        private static readonly Dictionary<string, int> WuOffValues = new()
        {
            ["wu_service"] = 4,
            ["wu_uso"] = 4,
            ["wu_medic"] = 4,
            ["wu_os"] = 1,
            ["wu_latest"] = 0,
            ["wu_msprod"] = 0,
            ["wu_driver"] = 1,
            ["wu_store"] = 2
        };

        private Dictionary<string, bool> _macroDesired = new Dictionary<string, bool>();
        private bool GetItemIsOn(string id)
        {
            var item = _allItems?.FirstOrDefault(i => i.Id == id);
            if (item == null) return false;
            return item.IsPending ? item.PendingState : item.IsOn;
        }

        // -------------------------------------------------------------------------

        // ── System Settings dedicated-action configuration ─────────────────────────
        // These items have real system-level side effects (PowerShell/bcdedit/powercfg
        // /multi-key registry). They are routed through ApplySystemAction() inside the
        // Apply pipeline instead of the generic ApplyToggle(). Merge children map to the
        // same logical action so the action runs exactly once per APPLY.
        private static readonly Dictionary<string, string> SystemSpecialAction = new()
        {
            { "sys_protect",     "sys_protect"   },
            { "no_remote",       "no_remote"     },
            { "best_appear",     "best_appear"   },
            { "no_autoreboot",   "no_autoreboot" },
            { "no_logevent",     "startup_delay" },   // child of "System Startup Delay"
            { "bcd_timeout",     "startup_delay" },   // child of "System Startup Delay"
            { "monitor_timeoff", "sleep_mode"    },   // child of "Sleep Mode"
            { "sleep_timeoff",   "sleep_mode"    },   // child of "Sleep Mode"
            { "autoplay_off",    "autoplay_off"  },
            // ── B-5: Explorer additions (delete-semantics on OFF) ─────────────────
            { "lnk_arrow_off",   "shortcut_arrow"  },
            { "ctx_classic",     "classic_context" },
        };

        /// <summary>
        /// B38: Queries live boot-menu timeout via bcdedit (read-only).
        /// B37 bug: "bcdedit /timeout" with no value is a SET-only command and
        /// always fails ("The timeout value is not valid as specified"), so the
        /// query returned null at LOAD and post-OriDef refresh. Now uses
        /// "bcdedit /enum" with an expanded path + full-output capture, and
        /// parses both formats: /enum ("timeout                 30") and
        /// /timeout display ("The time-out value is 30" -> bare number scan).
        /// Returns timeout in seconds, or null if unavailable.
        /// </summary>
        // ─────────────────────────────────────────────────────────────────────────
        // Dedicated System Settings actions (run ONLY inside the Apply pipeline).
        // The toggle click handler remains queue-only — these never run on click.
        // ─────────────────────────────────────────────────────────────────────────
        /// <summary>
        /// B35 UI-SYNC: refreshes a toggle's UI after a live re-query (OriDef post-batch).
        /// Forces the IsOn PropertyChanged notification even when the value did not change
        /// (a plain same-value assignment raises no PropertyChanged, so WPF would not
        /// repaint), clears the PENDING chip, and re-syncs the merged-row child mapping
        /// so the next RenderList shows truthful toggles.
        /// </summary>

        // One-shot deep rescue for a broken Windows Update / Store environment.
        // Runs 4 independent steps, never aborting on a partial failure.
                // LAZ1 - danger-zone confirm dialog entry (modal, scrim overlay, no action on cancel).
        // LAZ1 - rescue sequence: (a) snapshot first, (b) run the existing rescue
        // logic, (c) result lines appended via the existing Log() writer.
        // The dialog stays open until this sequence finishes.
        // LAZ2 order: snapshot -> WMI -> ACL -> Hard-Disable Revive -> Cache Purge -> Store -> summary.
        // LAZ6: Store Reset now also runs the silent wsreset Store cache reset, and the
        // rescue optionally continues with the opt-in stage 2 "Deep Repair" (DISM + SFC).
        // LAZ2 thread fix: ALL state reads from _allItems (IsToggleOn / CfgItemVm fields)
        // happen HERE on the UI thread BEFORE any background work starts — background
        // threads receive plain immutable parameters only.
        private bool IsToggleOn(string id)
            => _allItems?.FirstOrDefault(i => i.Id == id)?.IsOn == true;

        // ── LAZ2 — Hard-Disable Revive step ──────────────────────────────────────
        // Reuses the EXISTING Windows Update toggle definitions (RegistryCatalog +
        // GetValueToApply + the ApplyToggle write routing) as the single source of
        // registry paths + service config. No parallel registry knowledge here.

        /// <summary>
        /// LAZ2 — immutable descriptor captured on the UI thread before any
        /// background work, so background threads never touch _allItems VMs.
        /// Desired = GetValueToApply(item, true) — the engine's ON / System Default
        /// value (wuauserv=3 Manual, WaaSMedicSvc=3 Manual, UsoSvc=2 Auto, policies ON).
        /// </summary>
        private sealed class ReviveItemSpec
        {
            public string Id;
            public string Label;
            public string Hive;
            public string Key;
            public string ValueName;
            public string ValueType;
            public object Desired;
            public bool UseAclBypass;
        }

        /// <summary>LAZ2 — snapshot the "wu" catalog items into ReviveItemSpecs.
        /// MUST be called on the UI thread (reads _allItems).</summary>
        private static bool IsServiceRunningNow(string serviceName)
        {
            try
            {
                using (var svc = new ServiceController(serviceName))
                    return svc.Status != ServiceControllerStatus.Stopped;
            }
            catch { return false; }
        }
        // ── Build marker helpers (read version.json deployed next to the exe) ─────
        private static string ReadBuildNumber()
        {
            try
            {
                var versionPath = FindVersionFilePath();
                if (versionPath == null) return "?";
                var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<string, object>>(
                    File.ReadAllText(versionPath));
                return dict != null && dict.TryGetValue("build_number", out var bn) ? bn?.ToString() : "?";
            }
            catch { return "?"; }
        }

        private static string FindVersionFilePath()
        {
            var candidate = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "version.json");
            if (File.Exists(candidate)) return candidate;

            var asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrEmpty(asmPath)) return null;
            candidate = Path.Combine(Path.GetDirectoryName(asmPath), "version.json");
            return File.Exists(candidate) ? candidate : null;
        }

        private static string ReadBuildStamp()
        {
            try
            {
                var exePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "1MoreClick.exe");
                if (!File.Exists(exePath))
                {
                    var asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    if (!string.IsNullOrEmpty(asmPath) && File.Exists(asmPath)) exePath = asmPath;
                }
                if (File.Exists(exePath)) return File.GetLastWriteTime(exePath).ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch { }
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private void Log(string text)
        {
            // LAZ2 thread fix: rescue steps run inside Task.Run — marshal every log
            // line to the UI thread, otherwise WPF throws "different thread owns it".
            var ts = DateTime.Now.ToString("HH:mm:ss");
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => AppendLogLine(ts, text));
                return;
            }
            AppendLogLine(ts, text);
        }

        private void AppendLogLine(string ts, string text)
        {
            LogText.Text += $"\n[{ts}] {text}";
            LogScroll.ScrollToBottom();
        }

    }

}
