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
using System.Windows.Media;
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

        private static bool IsSecurityMaster(CfgItemVm item)
            => item != null && item.Id == SecurityMasterId;

        // B-3 P5 Task 2: hidden from the Windows Security display list (superseded by
        // the three specific SmartScreen rows). Still covered by SysDef/OriDef/Export/Import.
        private static readonly HashSet<string> SecurityHiddenIds = new()
        {
            "sec_smartscreen"
        };

        // B-3 P6 Task 3: exact dependency-popup set. Queueing any of these OFF while
        // TP reads ON auto-queues Tamper OFF + shows the guiding popup (once per
        // action). sec_defender (spec "win_defender") joins via IsSecurityMaster().
        private static readonly HashSet<string> TamperDependentIds = new()
        {
            "sec_rtp", "sec_cloudprot", "sec_samplesubmit",
            "sec_pua", "sec_devdrive"
        };

        // B-3 P6 Task 2: master-cascade targets. When the Defender master
        // (sec_defender) is queued OFF these are auto-queued OFF through the SAME
        // deferred queue (toggles SLIDE OFF + ◉ PENDING — never gray/locked).
        // Drive Exclusion (sec_exclusion) and Device Encryption (sec_devencrypt)
        // are intentionally NOT cascaded. Queueing the master ON cascades NOTHING
        // (additive principle).
        private static readonly string[] SecurityCascadeOffIds =
        {
            "sec_tamper", "sec_rtp", "sec_cloudprot", "sec_samplesubmit",
            "sec_ss_defender", "sec_ss_edge", "sec_ss_store", "sec_pua"
        };

        // One popup per ACTION (B-3 P6): re-armed at the start of every toggle click,
        // so each triggering action gets its own guiding prompt; a single click
        // (including its whole cascade) still shows at most ONE popup.
        private bool _tamperDepPopupShown = false;
        // B-4: Defender OFF blocked by TP self-defense → guided auto-open popup,
        // shown at most once per APPLY ALL session.
        private bool _tpSelfDefenseBlocked = false;
        private bool _tpSessionPopupShown = false;

        // Merged row definitions: parent id -> (label, children ids, description)
        private static readonly Dictionary<string, (string Label, string[] ChildrenIds, string Description)> MergedRowDefs = new()
        {
            ["system_startup_delay"] = (
                "System Startup Delay",
                new[] { "no_logevent", "bcd_timeout" },
                "Controls: Time to display recovery options (CrashControl\\LogEvent) + Time to display list of operating systems (BCD timeout)"),
            ["sleep_mode"] = (
                "Sleep Mode",
                new[] { "monitor_timeoff", "sleep_timeoff" },
                "Controls: Display monitor timeout + System sleep timeout (powercfg)")
        };

        // Pending states for deferred enforcement (system items other than uac/actctr)
        private readonly Dictionary<string, bool> _systemPendingStates = new();
        private bool _hasSystemPending = false;

        // B-3 P7 R2: A1 extreme-lock RESTORED on top of the P6 master-cascade.
        // Master OFF still slides every cascade target OFF through the SAME deferred
        // queue AND additionally locks+grays those rows (IsLocked=true → toggle
        // disabled + opacity 0.3 — extreme-mode render semantics). Master ON unlocks;
        // pre-cascade states are remembered in _cascadeSavedStates and restored when
        // the cascade-originated OFF-queues are cancelled. On-load, a detected
        // DISABLED Defender (registry read) renders the sub-toggles locked.
        private bool _securityMasterLock = false;
        private readonly Dictionary<string, bool> _cascadeSavedStates = new();

        // B-3 P7 R3: Dev Drive Protection requires Windows 11 23H2+ (OS build >= 22631).
        // Below this build the row renders grayed "not supported on this OS".
        private const int DevDriveMinBuild = 22631;
        private int _osBuild = 0;

        /// <summary>Real OS build number (registry CurrentBuildNumber, fallback
        /// Environment.OSVersion) — used for the Dev Drive gating decision.</summary>
        private int OsBuild
        {
            get
            {
                if (_osBuild == 0) _osBuild = DetectOsBuild();
                return _osBuild;
            }
        }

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

        private void RenderWuUi()
        {
            WuCtrlHost.Children.Clear();
            _headshotExpander = new Expander { IsExpanded = true };
            var hdr = new WrapPanel { Orientation = Orientation.Horizontal };
            hdr.Children.Add(new TextBlock { Text = "▼ HEADSHOT", FontWeight = FontWeights.Black, FontSize = 13, Margin = new Thickness(2) });
            _headshotExpander.Header = hdr;
            _headshotPanel = new StackPanel { Orientation = Orientation.Vertical };
            bool anyExtremeActive = _deadEndExtreme || _paradise7Extreme;
            foreach (var card in HeadshotCards)
            {
                // Extreme toggles (DeadEnd / Paradise7) are ALWAYS enabled + full opacity.
                // The non-extreme macro heads (os/driver/store) lock when ANY extreme is active.
                bool isExtremeToggle = card.Tag == "deadEnd" || card.Tag == "paradise7";
                bool rowLocked = !isExtremeToggle && anyExtremeActive;

                // Row layout mirrors SUPERCOMBO toggle rows: label left, toggle right.
                var border = new Border
                {
                    Background = (Brush)Application.Current.FindResource("BgMainBrush"),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var labelPanel = new StackPanel { Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
                if (rowLocked) labelPanel.Opacity = 0.3;
                labelPanel.Children.Add(new TextBlock
                {
                    Text = card.Label,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12.5,
                    Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                    VerticalAlignment = VerticalAlignment.Center
                });
                labelPanel.Children.Add(new TextBlock
                {
                    Text = card.Hint,
                    FontFamily = new FontFamily("Courier New"),
                    FontSize = 10,
                    Foreground = (Brush)Application.Current.FindResource("TextMutedBrush")
                });
                var btn = new ToggleButton
                {
                    Style = (Style)Application.Current.FindResource("ToggleSwitch"),
                    Tag = card.Tag,
                    IsEnabled = !rowLocked,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (rowLocked) btn.Opacity = 0.3;
                btn.Click += HeadshotToggle_Click;
                Grid.SetColumn(labelPanel, 0);
                grid.Children.Add(labelPanel);
                Grid.SetColumn(btn, 1);
                grid.Children.Add(btn);
                border.Child = grid;
                _headshotPanel.Children.Add(border);
            }
            // Old Paradise7 button REMOVED — now a toggle in HeadshotCards
            _headshotExpander.Content = _headshotPanel;

            _supercomboExpander = new Expander
            {
                IsExpanded = true,
                Header = new TextBlock { Text = "▼ SUPERCOMBO", FontWeight = FontWeights.Black, FontSize = 13, Margin = new Thickness(2) }
            };
            _supercomboPanel = new StackPanel { Orientation = Orientation.Vertical };
            RenderSupercomboToggles();
            _supercomboExpander.Content = _supercomboPanel;

            WuCtrlHost.Children.Add(_headshotExpander);
            WuCtrlHost.Children.Add(_supercomboExpander);
            UpdateHeadshotButtonStates();
        }

        private void RenderSupercomboToggles()
        {
            _supercomboPanel.Children.Clear();
            bool extremeLocked = _deadEndExtreme || _paradise7Extreme;
            foreach (var id in WuItemIds)
            {
                var item = _allItems?.FirstOrDefault(i => i.Id == id);
                if (item == null) continue;
                var border = new Border
                {
                    Background = (Brush)Application.Current.FindResource("BgMainBrush"),
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var labelPanel = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
                if (extremeLocked) labelPanel.Opacity = 0.3;
                labelPanel.Children.Add(new TextBlock { Text = item.Label, FontWeight = FontWeights.Bold, FontSize = 12.5, Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush") });
                labelPanel.Children.Add(new TextBlock { Text = item.ShortKeyPath, FontFamily = new FontFamily("Courier New"), FontSize = 10, Foreground = (Brush)Application.Current.FindResource("TextMutedBrush") });
                var pendingText = new TextBlock { Text = "◉ PENDING", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.Orange, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) };
                pendingText.SetBinding(UIElement.VisibilityProperty, new Binding("IsPendingVisible") { Source = item, Converter = new BooleanToVisibilityConverter() });
                labelPanel.Children.Add(pendingText);
                var blockedText = new TextBlock { Text = "◉ BLOCKED", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.Red, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) };
                blockedText.SetBinding(UIElement.VisibilityProperty, new Binding("IsBlockedVisible") { Source = item, Converter = new BooleanToVisibilityConverter() });
                labelPanel.Children.Add(blockedText);
                var toggle = new ToggleButton
                {
                    Style = (Style)Application.Current.FindResource("ToggleSwitch"),
                    IsChecked = item.IsOn,
                    Tag = item.Id,
                    IsEnabled = !extremeLocked
                };
                if (extremeLocked) toggle.Opacity = 0.3;
                toggle.Click += ItemToggle_Click;
                Grid.SetColumn(labelPanel, 0);
                grid.Children.Add(labelPanel);
                Grid.SetColumn(toggle, 1);
                grid.Children.Add(toggle);
                border.Child = grid;
                _supercomboPanel.Children.Add(border);
            }
        }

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
            _allItems = CfgItemVm.All();

            Log($"[BOOT] build {ReadBuildNumber()} @ {ReadBuildStamp()}");

            if (!IsRunningAsAdministrator())
            {
                MessageBox.Show(
                    "This application requires Administrator privileges to modify Windows settings.\n\n" +
                    "Please right-click the app and select 'Run as Administrator'.\n\n" +
                    "Without admin rights, registry changes will fail and nothing will happen.",
                    "Administrator Rights Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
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
        }

        private void RenderList()
        {
            if (_allItems == null) return;

            CatHeader.Text = CatLabels.ContainsKey(_cat) ? CatLabels[_cat] : _cat;
            OsHint.Text = $"{_os.ToUpper()} — grayed items not supported on this OS";

            // WU category uses the HEADSHOT/SUPERCOMBO Accordion UI (built in code-behind)
            if (_cat == "wu")
            {
                CfgList.Visibility = Visibility.Collapsed;
                WuCtrlHost.Visibility = Visibility.Visible;
                RenderWuUi();
                return;
            }

            // All other categories use the existing ItemsControl rendering
            CfgList.Visibility = Visibility.Visible;
            WuCtrlHost.Visibility = Visibility.Collapsed;

            List<CfgItemVm> displayItems;

            if (_cat == "system")
            {
                // Build display list with merged rows
                var systemItems = _allItems.Where(i => i.Category == _cat).ToList();
                var hiddenChildIds = new HashSet<string>();
                var mergedParents = new Dictionary<string, CfgItemVm>();
                var mergedPositions = new Dictionary<string, int>();

                // Identify children to hide and compute merged row positions
                foreach (var kv in MergedRowDefs)
                {
                    foreach (var childId in kv.Value.ChildrenIds)
                        hiddenChildIds.Add(childId);

                    // Position = index of first child in original list
                    int firstChildIndex = systemItems.FindIndex(i => i.Id == kv.Value.ChildrenIds[0]);
                    if (firstChildIndex >= 0)
                        mergedPositions[kv.Key] = firstChildIndex;
                }

                // Create merged row view models
                foreach (var kv in MergedRowDefs)
                {
                    var children = kv.Value.ChildrenIds
                        .Select(id => systemItems.FirstOrDefault(i => i.Id == id))
                        .Where(i => i != null)
                        .ToList();

                    bool allChildrenOn = children.All(c => c.IsOn);
                    bool anyChildPending = children.Any(c => c.IsPending);

                    var parent = new CfgItemVm
                    {
                        Id = kv.Key,
                        Label = kv.Value.Label,
                        Category = "system",
                        IsMergedRow = true,
                        ChildrenIds = kv.Value.ChildrenIds.ToArray(),
                        MergeDescription = kv.Value.Description,
                        IsCompatible = children.All(c => c.IsCompatible),
                        IsOn = allChildrenOn,
                        IsPending = anyChildPending,
                        PendingState = anyChildPending ? children.First(c => c.IsPending).PendingState : false,
                        ShortKeyPath = string.Join(" + ", children.Select(c => c.ShortKeyPath))
                    };
                    mergedParents[kv.Key] = parent;
                }

                // Build final display list preserving original order
                var result = new List<CfgItemVm>();
                int mergeIndex = 0;
                var mergedKeys = mergedPositions.Keys.OrderBy(k => mergedPositions[k]).ToList();

                for (int i = 0; i < systemItems.Count; i++)
                {
                    // Insert merged rows at their designated positions
                    while (mergeIndex < mergedKeys.Count && mergedPositions[mergedKeys[mergeIndex]] == i)
                    {
                        result.Add(mergedParents[mergedKeys[mergeIndex]]);
                        mergeIndex++;
                    }

                    if (hiddenChildIds.Contains(systemItems[i].Id))
                        continue;

                    result.Add(systemItems[i]);
                }
                // Append any remaining merged rows
                while (mergeIndex < mergedKeys.Count)
                {
                    result.Add(mergedParents[mergedKeys[mergeIndex]]);
                    mergeIndex++;
                }

                displayItems = result;
            }
            else if (_cat == "security")
            {
                // B-3 P5 Task 2: exact 12-row display order comes from catalog order;
                // superseded rows are filtered out here (still restored by SysDef/OriDef).
                displayItems = _allItems.Where(i => i.Category == _cat && !SecurityHiddenIds.Contains(i.Id)).ToList();
            }
            else
            {
                displayItems = _allItems.Where(i => i.Category == _cat).ToList();
            }

            foreach (var item in displayItems)
            {
                if (item.IsMergedRow) continue; // IsCompatible already computed from children

                if (item.Id == "sec_devdrive")
                {
                    // B-3 P7 R3: Dev Drive Protection is a WORKING toggle on Windows 11
                    // 23H2+ (real OS build >= 22631). Grayed "not supported" ONLY below
                    // that build — never blanket-grayed anymore.
                    item.IsCompatible = OsBuild >= DevDriveMinBuild && _os == "win11";
                    continue;
                }

                item.IsCompatible = item.SupportedOS?.Contains(_os) ?? true;
            }

            CfgList.ItemsSource = null;
            CfgList.ItemsSource = displayItems;
            // B-3 P6 Task 1/2: ApplyMasterSwitchLock() removed — it re-set ItemsSource
            // WITHOUT the SecurityHiddenIds filter (which resurrected the leftover
            // sec_smartscreen row) and grayed security sub-toggles (replaced by the
            // master-cascade). OS gating stays in the IsCompatible loop above.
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
                MessageBox.Show(
                    "Please run as Administrator.\n\nThis action requires elevated privileges to modify Windows settings.",
                    "Administrator Rights Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // B-4: reset the TP self-defense popup state for this APPLY ALL session.
            _tpSelfDefenseBlocked = false;
            _tpSessionPopupShown = false;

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
                    Log($"[APPLY] System Action: {s.Action} -> {(s.State ? "ON" : "OFF")}");
                    try { ApplySystemAction(s.Action, s.State); okList.Add(s.Action); }
                    catch (Exception ex) { blockedList.Add($"{s.Action}: {ex.Message}"); }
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
                NotifyExplorerRestartIfNeeded();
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
                        try { ApplySystemAction(action, true); reOkList.Add(action); }
                        catch (Exception ex) { reBlockedList.Add($"{action}: {ex.Message}"); }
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

            // ── B-5: one-shot info message when Explorer-shell settings changed ──────
            // We do NOT auto-restart Explorer — the user may have unsaved work.
            NotifyExplorerRestartIfNeeded();

            RenderList();  // Refresh UI to clear pending markers and reflect updated states
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Dedicated System Settings actions (run ONLY inside the Apply pipeline).
        // The toggle click handler remains queue-only — these never run on click.
        // ─────────────────────────────────────────────────────────────────────────

        private static bool TryGetSystemAction(string id, out string action)
        {
            if (SystemSpecialAction.TryGetValue(id, out action)) return true;
            action = null;
            return false;
        }

        private void ApplySystemAction(string action, bool isOn)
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
                // ── B-5: Explorer additions ─────────────────────────────────────────
                case "shortcut_arrow":  ApplyShortcutArrow(isOn);     break;
                case "classic_context": ApplyClassicContextMenu(isOn); break;
            }
        }

        private void SetItemOnOff(string id, bool isOn)
        {
            var item = _allItems.FirstOrDefault(i => i.Id == id);
            if (item != null) item.IsOn = isOn;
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

        private static bool IsWuServiceItem(CfgItemVm item)
            => item != null && WuServiceIds.Contains(item.Id);

        /// <summary>Enumeration of internal fixed-drive roots (e.g. "C:\", "D:\").
        /// DriveType == 3 (Fixed Disk) only — USB/Removable/Network drives are skipped.</summary>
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
            var fixedDrives = GetFixedDriveRoots();
            if (fixedDrives.Count == 0)
            {
                Log("[APPLY] SystemRestore: no internal fixed drives found — nothing to change.");
                SetItemOnOff("sys_protect", isOn);
                return;
            }

            // H1 hardening: enable/disable PER DRIVE with an individual try/catch each.
            // A single failed drive (e.g. shadow-storage provider error) never aborts the
            // remaining drives. Failed drives are reported in the summary and reflected
            // in the sys_protect chip (BLOCKED) via _sysRestoreFailedDrives.
            int okDrives = 0;
            var failedDrives = new List<string>();
            foreach (var drive in fixedDrives)
            {
                try
                {
                    var cmdlet = isOn ? "Enable-ComputerRestore" : "Disable-ComputerRestore";
                    var script = $"{cmdlet} -Drive '{drive}';";
                    Log($"[APPLY] SystemRestore: {(isOn ? "Enable" : "Disable")} protection on '{drive}'");
                    var (ok, msg) = ProcessHelper.RunPowerShell(script);
                    Log((ok ? ">> OK: " : ">> FAILED: ") + msg);
                    if (ok) okDrives++;
                    else failedDrives.Add($"{drive}: {msg}");
                }
                catch (Exception ex)
                {
                    failedDrives.Add($"{drive}: {ex.Message}");
                }
            }

            if (failedDrives.Count == 0)
            {
                _sysRestoreFailedDrives.Clear();
                SetItemOnOff("sys_protect", isOn);
            }
            else
            {
                // Partial success still counts as blocked for the chip — truthful reporting.
                _sysRestoreFailedDrives.Clear();
                _sysRestoreFailedDrives.AddRange(failedDrives);
                var item = _allItems.FirstOrDefault(i => i.Id == "sys_protect");
                if (item != null) item.IsBlocked = true;
                Log($">> SystemRestore BLOCKED ({failedDrives.Count} drive(s)): {string.Join(" | ", failedDrives)}");
            }
        }

        /// <summary>Item 2 — Remote Assistance: fAllowToGetHelp (1 = Allowed/ON, 0 = Denied/OFF).</summary>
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
            int val = isOn ? 2 : 0;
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
            var (ok, msg) = ProcessHelper.RunCommand($"bcdedit /timeout {timeout}");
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
                    // Read state per spec: if the system drive (C:) is protected → assume ON.
                    bool protectedOn = IsSystemDriveProtected();
                    item.IsOn = protectedOn;
                    // Keep snapshot in DisableSR raw semantics (0=on, 1=off) so the
                    // existing SysDef bulk restore generic registry write stays correct.
                    var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                    seed[item.Id] = disableSR != null ? Convert.ToInt32(disableSR) : (protectedOn ? 0 : 1);
                    Log($"[LOAD] {item.Id}: C:Protection={(protectedOn ? "ON" : "OFF")}, IsOn={item.IsOn}, DisableSR={seed[item.Id]}");
                    break;

                case "best_appear":
                    // Spec: VisualFXSetting 2 = Best Appearance → ON. 0 = Custom/Best Performance → OFF.
                    var fx = RegistryHelper.ReadValue("HKCU", VisualFxKey, "VisualFXSetting");
                    item.IsOn = fx != null && Convert.ToInt32(fx) == 2;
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

        /// <summary>Reads System Protection ON/OFF for the system drive (C:) — Win32_ShadowStorage check with DisableSR fallback.</summary>
        private static bool IsSystemDriveProtected()
        {
            try
            {
                var (ok, msg) = ProcessHelper.RunPowerShell(
                    "$ss = Get-CimInstance Win32_ShadowStorage -ErrorAction SilentlyContinue | Where-Object { $_.Volume -like 'C:*' }; " +
                    "if ($ss) { 'PROTECTION_ON' } else { 'PROTECTION_OFF' }");
                if (ok)
                {
                    if (msg.Contains("PROTECTION_ON")) return true;
                    if (msg.Contains("PROTECTION_OFF")) return false;
                }
                // Fallback: DisableSR == 0 means System Protection is enabled.
                var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                return disableSR == null || Convert.ToInt32(disableSR) == 0;
            }
            catch { return false; }
        }

        /// <summary>Reads a powercfg /get(ac|dc)valueindex value (seconds) and returns whole minutes.</summary>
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
        // WM_SETTINGCHANGE is NOT enough for these two — an Explorer restart or
        // logoff/logon is required, so we never call RefreshExplorer() here.
        private const string ShortcutArrowKey      = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
        private const string ClassicCtxClsidParent = @"Software\Classes\CLSID";
        private const string ClassicCtxClsidName   = "{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        private const string ClassicCtxKey         = ClassicCtxClsidParent + "\\" + ClassicCtxClsidName + @"\InprocServer32";

        private static bool IsShortcutArrowItem(CfgItemVm item)  => item?.Id == "lnk_arrow_off";
        private static bool IsClassicContextItem(CfgItemVm item) => item?.Id == "ctx_classic";

        // Set when an APPLY batch changed either item — drives the one-shot info
        // message at the end of APPLY ALL. We NEVER restart Explorer automatically
        // (user may have unsaved work).
        private bool _explorerShellChanged = false;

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
            MessageBox.Show(
                "Explorer settings changed. Restart Explorer or log off to apply.",
                "Explorer Settings",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        // READ: arrow overlay removed ⇔ IsShortcut value EXISTS (any data, incl. "").
        private void LoadShortcutArrowState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var current = RegistryHelper.ReadValue("HKCU", ShortcutArrowKey, "IsShortcut");
            item.IsOn = current != null;
            Log($"[LOAD] explorer {item.Id}: IsShortcut={(current != null ? "\"\" (present)" : "ABSENT")} → IsOn={item.IsOn}");
            snapshotSeed[item.Id] = current; // null ⇒ snapshot records ABSENT (SysDef deletes)
        }

        // READ: classic context menu ON ⇔ InprocServer32 key exists.
        private void LoadClassicContextMenuState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            bool keyExists = RegistryHelper.KeyExists("HKCU", ClassicCtxKey);
            item.IsOn = keyExists;
            Log($"[LOAD] explorer {item.Id}: InprocServer32 key {(keyExists ? "EXISTS" : "missing")} → IsOn={item.IsOn}");
            snapshotSeed[item.Id] = keyExists ? "" : null;
        }

        // EXECUTE (APPLY ALL only): ON = remove arrow (write IsShortcut="") ;
        // OFF = restore arrow (DELETE the IsShortcut value).
        private void ApplyShortcutArrow(bool turnOn)
        {
            var item = _allItems.FirstOrDefault(i => IsShortcutArrowItem(i));
            try
            {
                Log($"[EXPLORER] Shortcut arrow: {(turnOn ? "ON" : "OFF")}");

                var (ok, msg) = turnOn
                    ? RegistryHelper.WriteValue("HKCU", ShortcutArrowKey, "IsShortcut", "", "STRING", broadcast: false)
                    : RegistryHelper.DeleteValue("HKCU", ShortcutArrowKey, "IsShortcut");

                var actual = RegistryHelper.ReadValue("HKCU", ShortcutArrowKey, "IsShortcut");
                bool verified = turnOn
                    ? actual != null && actual.ToString() == ""
                    : actual == null;
                Log($"[VERIFY] lnk_arrow_off: desired={(turnOn ? "\"\" (present)" : "ABSENT")}, actual={(actual != null ? "\"" + actual + "\"" : "ABSENT")}");

                if (ok && verified)
                {
                    if (item != null) { item.IsOn = turnOn; item.IsBlocked = false; }
                    MarkExplorerShellChanged();
                    return;
                }

                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log($"BLOCKED: Shortcut Arrow Removal: {msg}");
            }
            catch (Exception ex)
            {
                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log($"BLOCKED: Shortcut Arrow Removal: {ex.Message}");
            }
        }

        // EXECUTE (APPLY ALL only): ON = force classic menu (create InprocServer32 with
        // default "") ; OFF = DELETE the whole {86ca1aa0-...} CLSID key (modern Win11).
        private void ApplyClassicContextMenu(bool turnOn)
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
                    return;
                }

                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log($"BLOCKED: Classic Context Menu: {msg}");
            }
            catch (Exception ex)
            {
                if (item != null) { item.IsOn = !turnOn; item.IsBlocked = true; }
                Log($"BLOCKED: Classic Context Menu: {ex.Message}");
            }
        }

        private static bool IsUacItem(CfgItemVm item)
            => item?.Id == "uac_off";

        private static bool ValueEquals(object value, int expected)
        {
            if (value == null) return false;
            try { return Convert.ToInt32(value) == expected; }
            catch { return value.ToString() == expected.ToString(); }
        }

        private static int SnapshotInt(Dictionary<string, object> snapshot, string key, int fallback)
        {
            if (snapshot == null || !snapshot.TryGetValue(key, out var value) || value == null)
                return fallback;

            try { return Convert.ToInt32(value); }
            catch { return fallback; }
        }

        private static bool ComputeUacIsOn(object enableLua, object consentPrompt, object secureDesktop)
        {
            if (ValueEquals(enableLua, 1)) return true;
            return ValueEquals(consentPrompt, 5) && ValueEquals(secureDesktop, 1);
        }

        private bool ComputeActctrIsOn()
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView);
                using var checksKey = baseKey.OpenSubKey(SecurityMaintenanceChecksBase, writable: false);
                if (checksKey == null)
                {
                    Log("[LOAD] actctr_off: Checks key missing → assumed checked (all on)");
                    return true;
                }

                var subkeyNames = checksKey.GetSubKeyNames();
                if (subkeyNames.Length == 0)
                {
                    Log("[LOAD] actctr_off: no subkeys under Checks → assumed checked (all on)");
                    return true;
                }

                var uncheckedBlob = RegistryCatalog.SecurityMaintenance["actctr_off"].UncheckedBlob;
                bool anyUnchecked = false;

                foreach (var subkeyName in subkeyNames)
                {
                    using var subKey = baseKey.OpenSubKey(SecurityMaintenanceChecksBase + "\\" + subkeyName, writable: false);
                    if (subKey == null)
                    {
                        Log($"[LOAD] actctr_off: {subkeyName} missing → assumed checked");
                        continue;
                    }

                    var value = subKey.GetValue("CheckSetting");
                    if (value == null)
                    {
                        Log($"[LOAD] actctr_off: {subkeyName}\\CheckSetting missing → assumed checked");
                        continue;
                    }

                    if (value is byte[] bytes && bytes.SequenceEqual(uncheckedBlob))
                    {
                        Log($"[LOAD] actctr_off: {subkeyName} is unchecked → notifications off");
                        anyUnchecked = true;
                    }
                }

                return !anyUnchecked;
            }
            catch (Exception ex)
            {
                Log($"[LOAD] actctr_off: ERROR reading registry: {ex.Message}");
                return true;
            }
        }

        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            item.IsOn = ComputeActctrIsOn();
            snapshotSeed[item.Id] = item.IsOn ? 1 : 0;
            Log($"[LOAD] {item.Id}: IsOn={item.IsOn}");
        }

        private void LoadUacState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var enableLua = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableLUA");
            var consentPrompt = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "ConsentPromptBehaviorAdmin");
            var secureDesktop = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "PromptOnSecureDesktop");
            var installerDetection = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableInstallerDetection");

            item.IsOn = ComputeUacIsOn(enableLua, consentPrompt, secureDesktop);
            snapshotSeed[item.Id] = enableLua;
            snapshotSeed["uac_consent_prompt_behavior_admin"] = consentPrompt;
            snapshotSeed["uac_prompt_on_secure_desktop"] = secureDesktop;
            snapshotSeed["uac_enable_installer_detection"] = installerDetection;

            Log($"[LOAD] {item.Id}: EnableLUA={enableLua ?? "null"}, ConsentPromptBehaviorAdmin={consentPrompt ?? "null"}, PromptOnSecureDesktop={secureDesktop ?? "null"}, IsOn={item.IsOn}");
        }

        private static bool IsActctrItem(CfgItemVm item)
            => item?.Id == "actctr_off";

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

        private static bool IsSystemItem(CfgItemVm item)
            => item?.Category == "system" && !IsUacItem(item) && !IsActctrItem(item);

        private static bool IsDefenderCommand(CfgItemVm item)
        {
            if (item?.Command == null) return false;
            return item.Command.Contains("Set-MpPreference") ||
                   item.Command.Contains("Add-MpPreference") ||
                   item.Command.Contains("Remove-MpPreference");
        }

        // ── B-3 P5 Task 3: Tamper dependency UX v2 ───────────────────────────────
        // Windows requires a HUMAN to disable Tamper Protection. When any
        // Defender-family item is queued OFF while TP reads ON, auto-queue Tamper OFF
        // (deferred queue only — no registry write here) and show ONE guiding popup.
        private void HandleTamperDependency(CfgItemVm changed, bool turningOn)
        {
            var tamper = _allItems?.FirstOrDefault(i => i.Id == "sec_tamper");
            if (tamper == null) return;

            if (changed.Id == tamper.Id)
            {
                // Case B: Tamper queued OFF directly (popup per spec).
                if (turningOn)
                {
                    // Manual flip back ON = last click wins — respect it and re-arm the prompt.
                    _tamperDepPopupShown = false;
                    Log("[DEP] Tamper pending state overridden by manual flip (last click wins).");
                    return;
                }
                // Registry already says TP OFF → no popup, writes proceed normally.
                if (!IsTamperProtectionActive()) return;
            }
            else
            {
                // Case A: Defender-family item queued OFF while Tamper reads ON.
                if (turningOn) return;
                if (!IsSecurityMaster(changed) && !TamperDependentIds.Contains(changed.Id)) return;
                if (!IsTamperProtectionActive())
                {
                    Log($"[DEP] {changed.Id}: Tamper registry state = OFF — no auto-queue needed.");
                    return;
                }

                bool tamperQueuedOff = tamper.IsPending && !tamper.PendingState;
                if (!tamperQueuedOff)
                {
                    tamper.IsPending = true;
                    tamper.PendingState = false;
                    tamper.IsOn = false;
                    tamper.IsBlocked = false;
                    _systemPendingStates[tamper.Id] = false;
                    _hasSystemPending = true;
                    Log("[DEP] Tamper auto-queued OFF (master lock)");
                }
            }

            // ONE popup per queue episode.
            if (!_tamperDepPopupShown)
            {
                _tamperDepPopupShown = true;
                ShowTamperDependencyPopup();
            }
        }

        private void ShowTamperDependencyPopup()
        {
            var dlg = new TamperDependencyDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://Threats") { UseShellExecute = true });
                    Log(">> [DEP] Opened Windows Security — switch Tamper Protection off, then press APPLY ALL.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log(">> [DEP] Opened Windows Defender settings (fallback) — switch Tamper Protection off, then press APPLY ALL.");
                    }
                    catch (Exception ex)
                    {
                        Log($">> [DEP] Could not open Windows Security: {ex.Message}");
                    }
                }
            }
            else
            {
                Log("[DEP] Postponed — Tamper stays queued OFF until APPLY ALL.");
            }
        }

        /// <summary>B-4: records (once per APPLY ALL) that the Defender master (sec_defender)
        /// OFF write was blocked by the Tamper Protection self-defense message. The guided
        /// "Tamper Protection Active" popup + PENDING-retry is shown after the batch settles.</summary>
        private void MarkDefenderTpBlock(CfgItemVm item, bool turnOn, string classified)
        {
            if (_tpSelfDefenseBlocked) return;
            if (turnOn) return;
            if (item == null || !IsSecurityMaster(item)) return;
            if (classified == null || !classified.Contains("Tamper Protection self-defense ACTIVE")) return;
            _tpSelfDefenseBlocked = true;
        }

        /// <summary>B-4: modal popup when Defender OFF is blocked by Tamper Protection.
        /// "Open Windows Security" → ms-settings:windowsdefender; "Later" keeps the toggle
        /// PENDING (handled by the caller after this returns).</summary>
        private void ShowTamperActivePopup()
        {
            var dlg = new TamperActiveDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                bool opened = false;
                try
                {
                    Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                    opened = true;
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("windowsdefender://Threats") { UseShellExecute = true });
                        opened = true;
                    }
                    catch (Exception ex)
                    {
                        Log($"[POPUP] Could not open Windows Security: {ex.Message}");
                    }
                }
                if (opened)
                    Log("[POPUP] TP self-defense detected, opened Windows Security.");
            }
            else
            {
                Log("[POPUP] TP self-defense detected — user chose Later; Defender toggle stays PENDING.");
            }
        }

        /// <summary>B-3 P5/P6: window regained focus — re-read the Tamper registry
        /// value and refresh the UI. Pending queues always win over the re-read.
        /// B-3 P6 Task 4: also re-reads every security row still showing a BLOCKED
        /// chip after APPLY and snaps it to registry truth, clearing chip/pending —
        /// so APPLY keeps the desired position honestly until focus returns.</summary>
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

        private void ShowTamperProtectionDialog(string featureName)
        {
            var result = MessageBox.Show(
                $"Cannot modify '{featureName}'.\n\n" +
                "This is likely because Tamper Protection is enabled in Windows Security.\n\n" +
                "Tamper Protection prevents changes to Windows Defender settings\n" +
                "even when running as Administrator.\n\n" +
                "Would you like to open Windows Security to turn off Tamper Protection manually?",
                "Tamper Protection Enabled",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threat/")
                    {
                        UseShellExecute = true
                    });
                    Log(">> Opened Windows Security — please turn off Tamper Protection, then try again.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender")
                        {
                            UseShellExecute = true
                        });
                        Log(">> Opened Windows Defender Settings — please turn off Tamper Protection, then try again.");
                    }
                    catch (Exception ex)
                    {
                        Log($">> Could not open Windows Security: {ex.Message}");
                    }
                }
            }
        }

        private (bool ok, string msg) ApplyToggle(CfgItemVm item, bool turnOn)
        {
            try
            {
                // File Explorer rows use a dedicated EXECUTE path (correct DWORD write,
                // per-item [APPLY] log, and WM_SETTINGCHANGE refresh after commit).
                // B-5 safety net: shortcut arrow / classic context menu normally never
                // reach here (SystemSpecialAction routing intercepts first), but if they
                // do, route them to their delete-semantics applies instead of the DWORD path.
                if (IsShortcutArrowItem(item))
                {
                    ApplyShortcutArrow(turnOn);
                    return (true, $"{item.Label}: applied");
                }
                if (IsClassicContextItem(item))
                {
                    ApplyClassicContextMenu(turnOn);
                    return (true, $"{item.Label}: applied");
                }
                if (IsExplorerItem(item))
                {
                    ApplyExplorerToggle(item, turnOn);
                    return (true, $"{item.Label}: applied");
                }

                Log($"{(turnOn ? "[ON] " : "[OFF]")} {item.Label}");

                if (item.IsCmdType)
                {
                    var cmd = turnOn ? item.Command : item.ReverseCmd;
                    if (string.IsNullOrEmpty(cmd))
                    {
                        Log("  (no reverse command defined — skipped)");
                        item.IsOn = !turnOn;
                        return (false, $"{item.Label}: no reverse command");
                    }
                    var (ok, msg) = ProcessHelper.RunCommand(cmd);
                    Log((ok ? ">> " : ">> ") + msg);

                    if (!ok && IsDefenderCommand(item))
                    {
                        ShowTamperProtectionDialog(item.Label);
                        item.IsOn = !turnOn;
                        return (false, ClassifyWriteFailure(item, msg));
                    }

                    item.IsOn = ok ? turnOn : !turnOn;
                    return ok ? (true, $"{item.Label}: {msg}")
                              : (false, ClassifyWriteFailure(item, msg));
                }
                else if (item.ValueType == "BINARY" && item.Key != null && item.Key.Contains("Security and Maintenance"))
                {
                    ApplySecurityMaintenanceToggle(item, turnOn);
                    return (true, $"{item.Label}: applied");
                }
                else
                {
                    var valueToWrite = GetValueToApply(item, turnOn);

                    bool ok;
                    string msg;
                    if (IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security")
                    {
                        // WU service keys (wu_service / wu_medic / wu_uso) + ALL
                        // Security-category keys (sec_defender/sec_tamper/sec_smartscreen)
                        // are ACL-locked on Win11 — write via take-ownership + FullControl
                        // bypass, then retry. Never a plain WriteValue for Defender keys.
                        (ok, msg) = RegistryHelper.WriteValueWithAclBypass(
                            item.Hive, item.Key, item.ValueName, valueToWrite, item.ValueType);
                        Log($"[APPLY] {item.Label} set to {valueToWrite} (ACL bypass).");
                    }
                    else
                    {
                        (ok, msg) = RegistryHelper.WriteValue(
                            item.Hive, item.Key, item.ValueName, valueToWrite, item.ValueType);
                    }

                    if (ok)
                    {
                        var verify = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                        if (verify?.ToString() != valueToWrite?.ToString())
                        {
                            ok = false;
                            msg = $"WARNING: Write reported success but registry still shows '{verify}' instead of '{valueToWrite}'.";
                        }
                    }

                    item.IsOn = ok ? turnOn : !turnOn;

                    if (!ok)
                    {
                        var classified = ClassifyWriteFailure(item, msg);
                        Log($"BLOCKED: {item.Label}: {classified}");
                        return (false, classified);
                    }

                    Log($">> {msg}");
                    return (true, $"{item.Label}: {msg}");
                }
            }
            catch (Exception ex)
            {
                var classified = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classified}");
                return (false, classified);
            }
        }

        // ── B-3 hotfix: truthful failure classification ─────────────────────────────
        // The old code showed "run as administrator" whenever an access-denied/unauthorized
        // write occurred. That is a FALSE diagnosis when the process is already elevated:
        // the real cause is Defender Tamper Protection / TrustedInstaller ACL on the key.
        private string ClassifyWriteFailure(CfgItemVm item, string rawMsg)
        {
            bool elevated = IsRunningAsAdministrator();
            bool selfDefenseItem = IsDefenderSelfDefenseItem(item);

            // 1) Not elevated at runtime → the honest reason is missing admin rights.
            if (!elevated)
            {
                var needsAdmin = "Requires Administrator";
                Log($"[DEBUG-TP] Elevated={elevated}, Item={item?.Id}, Category={item?.Category}, Result={needsAdmin}");
                return needsAdmin;
            }

            // 2) Elevated + Security/Tamper/Defender key → the cause is Defender
            //    self-defense, which denies even admin writes. Per spec flow this does
            //    NOT depend on reading the TamperProtection registry value — that read
            //    itself can fail/misreport while TP is still enforcing.
            if (selfDefenseItem)
            {
                var tpBlocked = "BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.";
                // H3 hardening: report WHY tamper self-defense is active instead of a raw
                // boolean — elevated + access-denied means TP policy enforcement, otherwise
                // the registry policy itself is still active.
                Log($"[DEBUG-TP] Elevated={elevated}, Item={item?.Id}, Category={item?.Category}, Raw=\"{rawMsg}\", " +
                    $"Reason={(elevated ? "tp-registry-active" : "elevated+access-denied")}");
                return tpBlocked;
            }

            // 3) Anything else → surface the raw error truthfully.
            var fallback = "BLOCKED: " + rawMsg;
            Log($"[DEBUG-TP] Elevated={elevated}, Item={item?.Id}, Category={item?.Category}, Result={fallback}");
            return fallback;
        }

        // True for any item that writes a Defender / Tamper Protection self-defended key.
        // B-3 P4: the legacy `defender` category is gone — the `security` category check
        // covers all Defender/Tamper rows (sec_defender/sec_tamper/...). The ValueName
        // guard stays as a generic safety net for any TamperProtection write.
        private static bool IsDefenderSelfDefenseItem(CfgItemVm item)
        {
            if (item == null) return false;
            if (item.Category == "security") return true;
            if (item.ValueName == "TamperProtection") return true;
            return false;
        }

        private static bool IsTamperProtectionActive()
        {
            var raw = RegistryHelper.ReadValue("HKLM", @"SOFTWARE\Microsoft\Windows Defender\Features", "TamperProtection");
            // Per catalog: sec_tamper OnValue=5 (enabled) / DefaultValue=0 (disabled), MissingMeansOn=true.
            if (raw == null) return true;  // missing → enabled (MissingMeansOn)
            return raw.ToString() == "5";  // 5 = Tamper Protection enabled
        }

        private void ApplySecurityMaintenanceToggle(CfgItemVm item, bool turnOn)
        {
            if (!RegistryCatalog.SecurityMaintenance.TryGetValue(item.Id, out var target))
            {
                Log($"WARNING: No Security & Maintenance mapping for {item.Id}");
                item.IsOn = !turnOn;
                return;
            }

            var valueToWrite = turnOn ? target.CheckedBlob : target.UncheckedBlob;
            var (ok, msg) = RegistryHelper.WriteValue(
                item.Hive, target.Key, target.ValueName, valueToWrite, "BINARY");

            if (ok)
            {
                var verify = RegistryHelper.ReadValue(item.Hive, target.Key, target.ValueName);
                var writtenBytes = verify as byte[];
                if (writtenBytes != null && writtenBytes.SequenceEqual(valueToWrite))
                {
                    Log($">> OK: {item.Id} = {(turnOn ? "ON" : "OFF")}");
                    item.IsOn = turnOn;
                }
                else
                {
                    ok = false;
                    Log($"VERIFY FAILED: {item.Id}: registry={BitConverter.ToString(writtenBytes ?? Array.Empty<byte>())}, expected={BitConverter.ToString(valueToWrite)}");
                    item.IsOn = !turnOn;
                }
            }
            else
            {
                Log($"FAILED: {item.Id}: {msg}");
                item.IsOn = !turnOn;
            }
        }

        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            try
            {
                DebugActctrLog("--- ApplyActctrToggle START ---");
                DebugActctrLog($"Requested state: {(turnOn ? "ON/checked" : "OFF/unchecked")}");

                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView);

                string[] existingSubkeys;
                using (var checksKey = baseKey.OpenSubKey(SecurityMaintenanceChecksBase, writable: false))
                {
                    existingSubkeys = checksKey?.GetSubKeyNames() ?? Array.Empty<string>();
                }

                DebugActctrLog($"Found {existingSubkeys.Length} existing subkeys under Checks");
                if (existingSubkeys.Length > 0)
                {
                    DebugActctrLog("Existing subkeys: " + string.Join(", ", existingSubkeys));
                }

                var existingSet = new HashSet<string>(existingSubkeys);

                // Also include known subkeys from catalog (might not exist yet on fresh install)
                var knownSubkeys = RegistryCatalog.SecurityMaintenance
                    .Where(kv => kv.Key != "actctr_off")
                    .Select(kv => System.IO.Path.GetFileName(kv.Value.Key))
                    .Distinct()
                    .ToList();

                DebugActctrLog($"Found {knownSubkeys.Count} known subkeys from catalog");
                if (knownSubkeys.Count > 0)
                {
                    DebugActctrLog("Known subkeys: " + string.Join(", ", knownSubkeys));
                }

                var allSubkeys = new HashSet<string>(existingSubkeys);
                foreach (var known in knownSubkeys)
                {
                    allSubkeys.Add(known);
                }

                DebugActctrLog($"Total subkeys to apply: {allSubkeys.Count}");

                var checkedBlob = RegistryCatalog.SecurityMaintenance["actctr_off"].CheckedBlob;
                var uncheckedBlob = RegistryCatalog.SecurityMaintenance["actctr_off"].UncheckedBlob;
                var blobToWrite = turnOn ? checkedBlob : uncheckedBlob;

                int iterated = allSubkeys.Count;
                int wrote = 0;
                int created = 0;
                var writeOk = true;

                foreach (var subkeyName in allSubkeys)
                {
                    var fullKeyPath = SecurityMaintenanceChecksBase + "\\" + subkeyName;
                    DebugActctrLog($"Processing {subkeyName} ...");

                    // Create the key if missing (CreateSubKey is recursive and creates if missing)
                    using var createdKey = baseKey.CreateSubKey(fullKeyPath);
                    bool isNew = !existingSet.Contains(subkeyName);
                    if (isNew)
                    {
                        created++;
                        DebugActctrLog($"Created key: {subkeyName}");
                    }

                    var (ok, msg) = RegistryHelper.WriteValue("HKCU", fullKeyPath, "CheckSetting", blobToWrite, "BINARY");
                    if (!ok)
                    {
                        writeOk = false;
                        DebugActctrLog($"FAILED: {subkeyName}: {msg}");
                        Log($"FAILED: {subkeyName}: {msg}");
                        continue;
                    }
                    wrote++;
                    DebugActctrLog($"Wrote CheckSetting for {subkeyName}");
                }

                if (writeOk)
                {
                    item.IsOn = turnOn;
                }
                else
                {
                    item.IsOn = !turnOn;
                }

                var summary = $"[APPLY] secmaint: iterated {iterated} items, wrote {wrote} values, created {created} new keys";
                Log(summary);
                DebugActctrLog(summary);
                DebugActctrLog("--- ApplyActctrToggle END ---");
            }
            catch (Exception ex)
            {
                Log($"[APPLY] secmaint: EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"StackTrace: {ex.StackTrace}");
                item.IsOn = !turnOn;
            }
        }

        private void DebugActctrLog(string message)
        {
            try
            {
                var exeFolder = AppDomain.CurrentDomain.BaseDirectory;
                var logPath = System.IO.Path.Combine(exeFolder, "debug_actctr.log");
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}";
                System.IO.File.AppendAllText(logPath, line + Environment.NewLine);
            }
            catch
            {
                // never throw from debug logging
            }
        }

        private void ApplyUacToggle(CfgItemVm item, bool turnOn, bool showRestartMessage = true)
        {
            var desiredValues = UacPolicyValues.ToDictionary(
                v => v.ValueName,
                v => turnOn ? v.DefaultValue : v.DisabledValue);

            var failures = new List<string>();

            foreach (var kv in desiredValues)
            {
                var (ok, msg) = RegistryHelper.WriteValue(
                    "HKLM", UacPolicyKey, kv.Key, kv.Value, "DWORD", broadcast: false);

                if (!ok)
                {
                    failures.Add($"{kv.Key}: {msg}");
                    Log($"FAILED: {msg}");
                    continue;
                }

                var verify = RegistryHelper.ReadValue("HKLM", UacPolicyKey, kv.Key);
                if (!ValueEquals(verify, kv.Value))
                {
                    failures.Add($"{kv.Key}: registry still shows '{verify ?? "null"}' instead of '{kv.Value}'");
                    continue;
                }

                Log($">> OK: HKLM\\...\\{kv.Key} = {kv.Value}");
            }

            if (failures.Count > 0)
            {
                item.IsOn = !turnOn;
                MessageBox.Show(
                    "Cannot change UAC completely.\n\n" +
                    string.Join("\n", failures.Take(4)) +
                    "\n\nPlease make sure the app is running as Administrator.",
                    "UAC Change Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            item.IsOn = turnOn;
            // H2 hardening: the message must reflect the values actually written.
            // turnOn=true writes EnableLUA=0 / ConsentPromptBehaviorAdmin=0 → "Never notify".
            // turnOn=false writes defaults (EnableLUA=1 / Consent=5) → "restored to default".
            Log(turnOn
                ? ">> UAC set to Never notify / disabled."
                : ">> UAC restored to default (enabled).");
            Log(">> Note: UAC change requires a Windows REBOOT to take visible effect.");

            if (showRestartMessage)
            {
                MessageBox.Show(
                    "UAC setting changed. Please restart Windows for changes to take effect.",
                    "Restart Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        // ── B-3 Phase 2: unified per-item registry restore (SysDef + OriDef) ──────────
        // `wantDelete` = the snapshot recorded this value as ABSENT at first run, so the
        // only true "restore" of the pre-app/original state is DELETE (not a synthetic
        // default write). Every write/delete is try/catch + Classified + [VERIFY]; a single
        // item never aborts the batch. Returns "OK" or "BLOCKED".
        private string RestoreRegistryValue(CfgItemVm item, object desiredValue, bool wantDelete)
        {
            if (wantDelete)
            {
                try
                {
                    // H4 hardening: explicit per-item snapshot-path decision log.
                    Log($"[RESTORE] {item.Id}: absent in snapshot -> DELETE value ({item.Hive}\\{item.Key}\\{item.ValueName}).");
                    var (dOk, dMsg) = RegistryHelper.DeleteValue(item.Hive, item.Key, item.ValueName);
                    if (dOk)
                    {
                        var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                        Log($"[VERIFY] {item.Id}: delete OK (actual={actual ?? "null"})");
                        item.IsOn = IsExplorerItem(item) ? ComputeExplorerIsOn(item, null) : ComputeIsOn(item, null);
                        item.IsBlocked = false; item.IsPending = false;
                        return "OK";
                    }
                    var classified = ClassifyWriteFailure(item, dMsg);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
                    return "BLOCKED";
                }
                catch (Exception ex)
                {
                    var classified = ClassifyWriteFailure(item, ex.Message);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
                    return "BLOCKED";
                }
            }
            try
            {
                // ACL-locked WU services + ALL Security/RequiresAclBypass keys must use the
                // take-ownership bypass path — never a plain write for Defender keys.
                var (ok, msg) = (IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security")
                    ? RegistryHelper.WriteValueWithAclBypass(item.Hive, item.Key, item.ValueName, desiredValue, item.ValueType)
                    : RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, desiredValue, item.ValueType);
                var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                // H4 hardening: explicit per-item snapshot-path decision log (present branch).
                Log($"[RESTORE] {item.Id}: present in snapshot -> write {desiredValue ?? "null"} ({item.Hive}\\{item.Key}\\{item.ValueName}).");
                Log($"[VERIFY] {item.Id}: desired={desiredValue ?? "null"}, actual={actual ?? "null"}");
                item.IsOn = IsExplorerItem(item) ? ComputeExplorerIsOn(item, desiredValue) : ComputeIsOn(item, desiredValue);
                if (ok && actual?.ToString() == desiredValue?.ToString())
                {
                    item.IsBlocked = false; item.IsPending = false;
                    return "OK";
                }
                var reason = ok ? "verify mismatch" : msg;
                var classified = ClassifyWriteFailure(item, reason);
                Log($"BLOCKED: {item.Label}: {classified}");
                item.IsBlocked = true; item.IsPending = false;
                return "BLOCKED";
            }
            catch (Exception ex)
            {
                var classified = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classified}");
                item.IsBlocked = true; item.IsPending = false;
                return "BLOCKED";
            }
        }

        private void SysDef_Click(object sender, RoutedEventArgs e)
        {
            if (!IsRunningAsAdministrator())
            {
                MessageBox.Show(
                    "Please run as Administrator.\n\nThis action requires elevated privileges to modify Windows settings.",
                    "Administrator Rights Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // Confirmation before any write.
            if (MessageBox.Show(
                    "System Default: คืนค่าทุกเมนูกลับ snapshot แรก ดำเนินการหรือไม่?",
                    "System Default",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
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
                        bool off = Convert.ToInt32(snap[item.Id]) == 0;
                        ApplyActctrToggle(item, !off);
                    }
                    else Log($"[SYSDEF] skip {item.Id}: not in snapshot");
                    continue;
                }

                if (item.Id == "sys_protect")
                {
                    if (snapshotKeys.Contains(item.Id))
                    {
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
                        var (ok, msg) = ProcessHelper.RunCommand($"bcdedit /timeout {timeout}");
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
                MessageBox.Show(
                    "Please run as Administrator.\n\nThis action requires elevated privileges to modify Windows settings.",
                    "Administrator Rights Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // Confirmation before any write.
            if (MessageBox.Show(
                    "Original Default: รีเซ็ตค่า Microsoft original defaults ให้ทุกเมนู ดำเนินการหรือไม่?",
                    "Original Default",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            Log(">> Original Default: restoring Microsoft defaults...");
            
            // Clear any pending system states since we're applying directly
            _systemPendingStates.Clear();
            _hasSystemPending = false;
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
            if (actctrItem != null) ApplyActctrToggle(actctrItem, true);

            foreach (var item in _allItems.Where(i => !i.IsMergedRow && i.Id != "uac_off" && i.Id != "actctr_off"))
            {

                if (item.Id == "sys_protect")
                {
                    Log(">> [ORIDEF] sys_protect: Enable Computer Restore on fixed drives (MS default = protected)");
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
                    var (ok, msg) = ProcessHelper.RunCommand("bcdedit /timeout 30");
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
                    return "BLOCKED";
                }
                catch (Exception ex)
                {
                    var classified = ClassifyWriteFailure(item, ex.Message);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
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

        private void RestoreUacFromSnapshot(CfgItemVm item, Dictionary<string, object> snapshot)
        {
            int enableLua = SnapshotInt(snapshot, item.Id, 1);
            int fallbackConsent = enableLua == 0 ? 0 : 5;
            int fallbackSecure = enableLua == 0 ? 0 : 1;
            int fallbackInstaller = enableLua == 0 ? 0 : 1;

            var desiredValues = new Dictionary<string, int>
            {
                ["EnableLUA"] = enableLua,
                ["ConsentPromptBehaviorAdmin"] = SnapshotInt(snapshot, "uac_consent_prompt_behavior_admin", fallbackConsent),
                ["PromptOnSecureDesktop"] = SnapshotInt(snapshot, "uac_prompt_on_secure_desktop", fallbackSecure),
                ["EnableInstallerDetection"] = SnapshotInt(snapshot, "uac_enable_installer_detection", fallbackInstaller),
            };

            foreach (var kv in desiredValues)
                RegistryHelper.WriteValue("HKLM", UacPolicyKey, kv.Key, kv.Value, "DWORD", broadcast: false);

            var currentEnableLua = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableLUA");
            var currentConsent = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "ConsentPromptBehaviorAdmin");
            var currentSecure = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "PromptOnSecureDesktop");
            item.IsOn = ComputeUacIsOn(currentEnableLua, currentConsent, currentSecure);
        }

        private void ExportCfg_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Full coverage: every managed item (registry + special + cmd), all categories,
                // with current effective state plus app version + timestamp.
                var items = _allItems
                    .Where(i => !i.IsMergedRow)
                    .Select(i => new
                    {
                        i.Id,
                        i.Category,
                        IsOn = i.IsOn,
                        Value = (i.IsOn ? i.CfgValue : i.DefaultValue) ?? i.DefaultValue
                    })
                    .ToList();

                var payload = new
                {
                    appVersion = "1.1.0",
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
                Log($">> Exported FULL profile ({items.Count} items, version {payload.appVersion}) to:\n    {dlg.FileName}");
            }
            catch (Exception ex)
            {
                Log($">> Export failed: {ex.Message}");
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
                var data = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);
                if (data == null) { Log(">> Import failed: invalid file."); return; }

                // Confirmation before queuing.
                if (MessageBox.Show(
                        "Import: นำเข้าการตั้งค่าและจัดคิวรอ Apply All ใช่หรือไม่?",
                        "Import Configuration",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question) != MessageBoxResult.Yes)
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
        private static bool IsDefenderEngineRunning()
        {
            try
            {
                var ps = Process.GetProcessesByName("MsMpEng");
                if (ps != null && ps.Length > 0)
                {
                    foreach (var p in ps) { try { p.Dispose(); } catch { } }
                    return true;
                }
            }
            catch { }
            try
            {
                using (var svc = new ServiceController("WinDefend"))
                    return svc.Status != ServiceControllerStatus.Stopped;
            }
            catch { return false; }
        }


        // ── B-3 P6: DEFENDER MASTER CASCADE ────────────────────────────────────────────
        /// <summary>
        /// B-3 P7 R2: when the Defender master (sec_defender) is queued OFF its
        /// cascade targets are auto-queued OFF through the SAME deferred queue AND
        /// locked + grayed (IsLocked=true, extreme-mode render semantics).
        /// Drive Exclusion / Device Encryption are NOT touched. Idempotent per action.
        /// Pre-slide states are saved for restore on unlock.
        /// </summary>
        private void CascadeSecuritySubItemsOff()
        {
            foreach (var id in SecurityCascadeOffIds)
            {
                var sub = _allItems.FirstOrDefault(i => i.Id == id);
                if (sub == null || !sub.IsCompatible) continue;
                if (sub.IsPending && !sub.PendingState) continue;      // already queued OFF
                if (!sub.IsOn && !sub.IsPending) continue;             // already OFF — nothing to slide

                if (!_cascadeSavedStates.ContainsKey(id))
                    _cascadeSavedStates[id] = sub.IsOn;                // remember pre-cascade state

                sub.IsPending = true;
                sub.PendingState = false;
                sub.IsOn = false;
                sub.IsBlocked = false;
                sub.IsLocked = true;                                   // B-3 P7 R2: lock + gray
                _systemPendingStates[sub.Id] = false;
                Log($"[CASCADE] {sub.Id}: defender master OFF -> queued OFF + pending + LOCKED");
            }
            _securityMasterLock = true;
            _hasSystemPending = true;
        }

        /// <summary>B-3 P7 R2: master queued/flipped ON — unlock every cascade row and
        /// cancel ONLY the OFF-queues this cascade itself created (rows the user had
        /// already queued OFF before the cascade keep their queue — last-click-wins
        /// applies to the master click, not to independent user queues).</summary>
        private void UnlockSecuritySubItems()
        {
            foreach (var id in SecurityCascadeOffIds)
            {
                var sub = _allItems.FirstOrDefault(i => i.Id == id);
                if (sub == null) continue;

                bool wasSlidByCascade = _cascadeSavedStates.TryGetValue(id, out var savedState);
                if (wasSlidByCascade && sub.IsPending && !sub.PendingState)
                {
                    sub.IsPending = false;
                    sub.IsOn = savedState;                 // restore pre-cascade state
                    _systemPendingStates.Remove(sub.Id);
                    Log($"[UNLOCK] {sub.Id}: cascade OFF-queue cancelled, state restored to {(savedState ? "ON" : "OFF")}");
                }
                sub.IsLocked = false;
            }
            _cascadeSavedStates.Clear();
            _securityMasterLock = false;
            Log("[UNLOCK] security sub-toggles unlocked (defender master ON)");
        }

        /// <summary>B-3 P7 R2: on-load — render the security sub-toggles locked when a
        /// DISABLED Defender is detected from the loaded registry state
        /// (sec_defender.IsOn == false). Queueing is NOT touched here.</summary>
        private void RefreshSecurityMasterLockFromRegistry()
        {
            var master = _allItems?.FirstOrDefault(IsSecurityMaster);
            if (master == null) return;

            bool lockSubs = !master.IsOn;
            foreach (var id in SecurityCascadeOffIds)
            {
                var sub = _allItems.FirstOrDefault(i => i.Id == id);
                if (sub != null) sub.IsLocked = lockSubs;
            }
            _securityMasterLock = lockSubs;
            if (lockSubs)
                Log("[LOCK] security sub-toggles locked (Defender disabled detected on load)");
        }

        /// <summary>
        /// RTP durability check (truthful): after writing DisableRealtimeMonitoring=1,
        /// wait 3s and re-read. Reverted by self-defense -> BLOCKED with the real reason.
        /// No fake OK, no background watcher.
        /// </summary>
        private bool VerifyRtpDurability(CfgItemVm item)
        {
            System.Threading.Thread.Sleep(3000);   // spec: wait 3s before re-read
            var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
            int asInt = 0;
            try { asInt = Convert.ToInt32(actual); } catch { }
            bool stillOff = asInt == 1;            // 1 = realtime monitoring disabled
            Log($"[VERIFY-DURABILITY] {item.Id}: after 3s re-read DisableRealtimeMonitoring={actual ?? "null"} " +
                $"({(stillOff ? "still off — durable OK" : "reverted by Defender self-defense")})");
            return stillOff;
        }

        /// <summary>A2: runtime verification for win_defender — engine must actually stop.</summary>
        private bool VerifyDefenderRuntimeDisabled(string itemId)
        {
            bool alive = IsDefenderEngineRunning();
            Log($"[VERIFY-RUNTIME] {itemId}: process={(alive ? "alive" : "dead")} (MsMpEng / WinDefend)");
            return !alive;
        }

        /// <summary>Phase 3 APPLY ALL sequencing: sec_tamper -> win_defender -> rtp -> rest.</summary>
        private List<string> GetOrderedSecurityIds()
        {
            var ordered = new List<string>();
            ordered.AddRange(SecurityOrderFirst.Where(id => _allItems.Any(i => i.Id == id)));
            ordered.AddRange(SecuritySubItemIds);
            return ordered;
        }

        /// <summary>Rank of an id inside the security sequence (unknown ids go last).</summary>
        private static int SecurityRank(string id, List<string> order)
        {
            var ix = order.IndexOf(id);
            return ix < 0 ? int.MaxValue : ix;
        }

        /// <summary>
        /// Applies ONE queued/re-applied security item through the Phase-3 truthful path.
        /// Command-type (sec_exclusion) routes to the exclusions machinery; registry rows
        /// route to ApplySecurityCatalogItem (ACL-bypass write + [VERIFY] + RTP durability +
        /// Defender runtime check). Returns "OK" | "BLOCKED" — never throws upward.
        /// </summary>
        private string ApplyQueuedSecurityItem(CfgItemVm item, bool state)
        {
            try
            {
                if (item.Id == "sec_devdrive")
                {
                    // B-3 P7 R3: Dev Drive Protection via `fsutil devdrv` — the documented
                    // OS control surface. Uses the EXISTING command path; every failure is
                    // classified truthfully (no fake OK, no silent gray).
                    bool devOk = ApplyDevDriveProtection(state);
                    item.IsPending = false;
                    item.IsBlocked = !devOk;
                    if (devOk)
                    {
                        item.IsOn = state;
                        Log($">> Dev Drive Protection {(state ? "ON (default filter policy — AV attached)" : "OFF (detachable/performance mode)")}. Volumes updated: see [DEVDRIVE] lines above.");
                        return "OK";
                    }
                    return "BLOCKED";
                }
                else if (item.IsCmdType || item.Id == "sec_exclusion")
                {
                    var exclOk = new List<string>();
                    var exclBlocked = new List<string>();
                    bool anyOk = state
                        ? ApplyExclusionsOn(exclOk, exclBlocked)
                        : ApplyExclusionsOff(exclOk, exclBlocked);
                    item.IsPending = false;
                    item.IsBlocked = !anyOk;
                    if (anyOk)
                    {
                        item.IsOn = state;
                        Log($">> Exclusions {(state ? "added" : "removed")} ({exclOk.Count}): {string.Join(", ", exclOk)}");
                        return "OK";
                    }
                    Log("BLOCKED: sec_exclusion: " + string.Join(" | ", exclBlocked));
                    return "BLOCKED";
                }
                return ApplySecurityCatalogItem(item, state);
            }
            catch (Exception ex)
            {
                Log($"BLOCKED: {item.Id}: {ClassifyWriteFailure(item, ex.Message)}");
                item.IsPending = false;
                item.IsBlocked = true;
                return "BLOCKED";
            }
        }


        // ── Exclusions (command-type item sec_exclusion) ──────────────────────────────
        // ── B-3 P7 R3: Dev Drive Protection (command-type sec_devdrive) ──────────────
        // Microsoft documents `fsutil devdrv` as the control surface for Dev Drive
        // AV/filter policy — there is no supported registry toggle. Implementation
        // reuses the EXISTING command path (ProcessHelper) and classifies every
        // failure truthfully via ClassifyWriteFailure (same pattern as sec_exclusion).
        /// <summary>Lists existing Dev Drive volumes via `fsutil devdrv query`
        /// (e.g. "D:\"). Returns an empty list when the command fails or none exist.</summary>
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


        // One-shot deep rescue for a broken Windows Update / Store environment.
        // Runs 4 independent steps, never aborting on a partial failure.
        private async void LazarusPitRescueAction(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "LAZARUS PIT: Deep WU & Store Rescue\n\n" +
                "1. WMI Repair\n2. ACL Reset\n3. Cache Purge\n4. Store Re-register\n\n" +
                "Reboot recommended after.\n\nContinue?",
                "LAZARUS PIT",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            // Run all 4 steps INDEPENDENTLY — never abort on failure.
            var results = new List<(string name, bool ok, string error)>();

            var (wmiOk, wmiErr) = await RunWmiRepairAsync();
            results.Add(("WMI Repair", wmiOk, wmiErr));

            var (aclOk, aclErr) = await AttemptAclResetAsync();
            results.Add(("ACL Reset", aclOk, aclErr));

            var (cacheOk, cacheErr) = await AttemptCachePurgeAsync();
            results.Add(("Cache Purge", cacheOk, cacheErr));

            var (storeOk, storeErr) = await AttemptStoreResetAsync();
            results.Add(("Store Reset", storeOk, storeErr));

            // Log each step.
            foreach (var r in results)
            {
                if (r.ok)
                    Log($"[LAZARUS] {r.name}: PASS");
                else
                    Log($"[LAZARUS] {r.name}: FAIL - {r.error}");
            }

            // Final summary.
            var allPassed = results.All(x => x.ok);
            Log(allPassed ? "LAZARUS PIT: All steps completed. Reboot recommended."
                          : "LAZARUS PIT: Some steps failed. Check log above.");
        }

        /// <summary>
        /// Applies one Phase-3 security item with truthful verification. Returns
        /// "OK" | "BLOCKED". Uses only existing write paths (ACL-bypass helper).
        /// </summary>
        private string ApplySecurityCatalogItem(CfgItemVm item, bool turnOn)
        {
            try
            {
                var desired = turnOn ? GetValueToApply(item, true) : GetValueToApply(item, false);
                Log($"[SECURITY] {item.Id}: {(turnOn ? "ON" : "OFF")} -> write {desired} ({item.Hive}\\{item.Key}\\{item.ValueName})");

                var (ok, msg) = RegistryHelper.WriteValueWithAclBypass(
                    item.Hive, item.Key, item.ValueName, desired, item.ValueType);
                var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                Log($"[VERIFY] {item.Id}: desired={desired}, actual={actual ?? "null"}");

                if (!ok || actual?.ToString() != desired?.ToString())
                {
                    var classified = ClassifyWriteFailure(item, ok ? "verify mismatch" : msg);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    MarkDefenderTpBlock(item, turnOn, classified);
                    item.IsOn = turnOn;
                    item.IsPending = false;
                    item.IsBlocked = true;
                    return "BLOCKED";
                }

                // RTP durability: registry says OFF but Defender may revert within seconds.
                if (item.Id == "sec_rtp" && !turnOn && !VerifyRtpDurability(item))
                {
                    Log("BLOCKED: Real-Time Protection: RTP self-defense reverted the change. Requires Tamper Protection OFF first.");
                    item.IsOn = turnOn;        // B-3 P6 Task 4: KEEP desired position — no silent snap-back
                    item.IsPending = false;
                    item.IsBlocked = true;     // red BLOCKED chip + reason logged above
                    return "BLOCKED";
                }

                // A2: win_defender — engine must actually be gone, not just the registry key.
                if (IsSecurityMaster(item) && !turnOn && !VerifyDefenderRuntimeDisabled(item.Id))
                {
                    Log("BLOCKED: Windows Defender: Defender engine still active (MsMpEng running). Registry disable ignored on this build. TP must be OFF; reboot may be required.");
                    item.IsOn = turnOn;        // B-3 P6 Task 4: KEEP desired position — no silent snap-back
                    item.IsPending = false;
                    item.IsBlocked = true;     // red BLOCKED chip + reason logged above
                    return "BLOCKED";
                }

                item.IsOn = turnOn;
                item.IsPending = false;
                item.IsBlocked = false;

                // B-3 P7 R2: the Defender master cascades + LOCKS at QUEUE time
                // (CascadeSecuritySubItemsOff). The lock intentionally PERSISTS after
                // APPLY while the master stays OFF; flipping the master ON unlocks
                // (UnlockSecuritySubItems) and restores pre-cascade sub states.
                return "OK";
            }
            catch (Exception ex)
            {
                var classified = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classified}");
                MarkDefenderTpBlock(item, turnOn, classified);
                item.IsPending = false;
                item.IsBlocked = true;
                return "BLOCKED";
            }
        }

        /// <summary>Helper — current ON/OFF state of a managed toggle by id.</summary>
        private bool IsToggleOn(string id)
            => _allItems?.FirstOrDefault(i => i.Id == id)?.IsOn == true;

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
        /// </summary>
        private Task<(bool ok, string error)> AttemptCachePurgeAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var errors = new List<string>();

                    // 1. Stop WU-related services (non-fatal if already stopped).
                    foreach (var svc in new[] { "wuauserv", "UsoSvc", "cryptSvc" })
                    {
                        var (ok, msg) = ProcessHelper.RunCommand($"net stop {svc} /y");
                        if (ok)
                            Log($"[LAZARUS] CachePurge: {svc} stopped.");
                        else
                            Log($"[LAZARUS] CachePurge: {svc} not stopped ({msg}).");
                    }

                    // 2. Rename the cache folders to .bak (drop old bak first).
                    var folders = new[]
                    {
                        (src: @"C:\Windows\SoftwareDistribution", bak: @"C:\Windows\SoftwareDistribution.bak"),
                        (src: @"C:\Windows\System32\catroot2",     bak: @"C:\Windows\System32\catroot2.bak")
                    };
                    foreach (var f in folders)
                    {
                        try
                        {
                            if (Directory.Exists(f.bak)) Directory.Delete(f.bak, recursive: true);
                            if (Directory.Exists(f.src)) Directory.Move(f.src, f.bak);
                            Log($"[LAZARUS] CachePurge: renamed {f.src} → {f.bak}");
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"rename {f.src}: {ex.Message}");
                        }
                    }

                    // 3. Restart services only where the matching toggles are ON.
                    if (IsToggleOn("wu_service"))
                    {
                        var (ok, msg) = ProcessHelper.RunCommand("net start wuauserv");
                        Log($"[LAZARUS] CachePurge: wuauserv restart {(ok ? "OK" : "FAIL")} - {msg}");
                        if (!ok) errors.Add($"restart wuauserv: {msg}");
                    }
                    else
                    {
                        Log("[LAZARUS] CachePurge: wu_service toggle OFF → skipping wuauserv restart.");
                    }

                    if (IsToggleOn("wu_uso"))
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
        private Task<(bool ok, string error)> AttemptStoreResetAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    const string script =
                        "Get-AppxPackage -AllUsers *WindowsStore* | ForEach { Add-AppxPackage -DisableDevelopmentMode -Register \"$($_.InstallLocation)\\AppXManifest.xml\" }";
                    return ProcessHelper.RunPowerShell(script);
                }
                catch (Exception ex)
                {
                    return (false, ex.Message);
                }
            });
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
            var ts = DateTime.Now.ToString("HH:mm:ss");
            LogText.Text += $"\n[{ts}] {text}";
            LogScroll.ScrollToBottom();
        }

    }

    // ── UX-1: modal 3-choice close-guard dialog (code-only Window, no XAML) ──
    internal class CloseGuardDialog : Window
    {
        public enum CloseGuardChoice { Cancel, ApplyNow, Discard }

        public CloseGuardChoice Choice { get; private set; } = CloseGuardChoice.Cancel;

        public CloseGuardDialog(int pendingCount)
        {
            Title = "Unapplied Changes";
            Width = 460;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = SystemColors.ControlBrush;

            var message = new TextBlock
            {
                Text = $"You have {pendingCount} pending changes not applied.",
                Margin = new Thickness(24, 24, 24, 16),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14,
                Foreground = SystemColors.ControlTextBrush
            };

            var applyBtn   = new Button { Content = "Apply now", MinWidth = 96, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 4, 8, 4) };
            var discardBtn = new Button { Content = "Discard",   MinWidth = 96, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 4, 8, 4) };
            var cancelBtn  = new Button { Content = "Cancel",    MinWidth = 96, Padding = new Thickness(8, 4, 8, 4) };

            applyBtn.Click   += (s, e) => { Choice = CloseGuardChoice.ApplyNow; Close(); };
            discardBtn.Click += (s, e) => { Choice = CloseGuardChoice.Discard;  Close(); };
            cancelBtn.Click  += (s, e) => { Choice = CloseGuardChoice.Cancel;   Close(); };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(24, 0, 24, 20)
            };
            buttons.Children.Add(applyBtn);
            buttons.Children.Add(discardBtn);
            buttons.Children.Add(cancelBtn);

            var root = new StackPanel();
            root.Children.Add(message);
            root.Children.Add(buttons);
            Content = root;

            // Chrome X / Esc keeps the default Choice = Cancel → aborts the close.
        }
    }

    // ── B-3 P5 Task 3: Tamper dependency popup (code-only Window, no XAML) ──
    internal class TamperDependencyDialog : Window
    {
        public bool OpenSecurityRequested { get; private set; } = false;

        public TamperDependencyDialog()
        {
            Title = "Tamper Protection";
            Width = 540;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = SystemColors.ControlBrush;

            var message = new TextBlock
            {
                Text = "Windows requires a HUMAN to turn Tamper Protection off in\n" +
                       "Windows Security (apps cannot). Open the page, switch it off,\n" +
                       "then return and press APPLY ALL.",
                Margin = new Thickness(24, 24, 24, 16),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14,
                Foreground = SystemColors.ControlTextBrush
            };

            var openBtn  = new Button { Content = "Open Windows Security", MinWidth = 170, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 4, 8, 4) };
            var laterBtn = new Button { Content = "Later", MinWidth = 96, Padding = new Thickness(8, 4, 8, 4) };

            openBtn.Click  += (s, e) => { OpenSecurityRequested = true;  Close(); };
            laterBtn.Click += (s, e) => { OpenSecurityRequested = false; Close(); };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(24, 0, 24, 20)
            };
            buttons.Children.Add(openBtn);
            buttons.Children.Add(laterBtn);

            var root = new StackPanel();
            root.Children.Add(message);
            root.Children.Add(buttons);
            Content = root;
        }
    }

    // ── B-4: TP self-defense auto-open popup (code-only Window, no XAML) ──
    internal class TamperActiveDialog : Window
    {
        public bool OpenSecurityRequested { get; private set; } = false;

        public TamperActiveDialog()
        {
            Title = "Tamper Protection Active";
            Width = 560;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = SystemColors.ControlBrush;

            var message = new TextBlock
            {
                Text = "Windows Defender cannot be disabled while Tamper Protection is ON.\n" +
                       "You must disable it manually in Windows Security.",
                Margin = new Thickness(24, 24, 24, 16),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14,
                Foreground = SystemColors.ControlTextBrush
            };

            var openBtn  = new Button { Content = "Open Windows Security", MinWidth = 170, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 4, 8, 4) };
            var laterBtn = new Button { Content = "Later", MinWidth = 96, Padding = new Thickness(8, 4, 8, 4) };

            openBtn.Click  += (s, e) => { OpenSecurityRequested = true;  Close(); };
            laterBtn.Click += (s, e) => { OpenSecurityRequested = false; Close(); };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(24, 0, 24, 20)
            };
            buttons.Children.Add(openBtn);
            buttons.Children.Add(laterBtn);

            var root = new StackPanel();
            root.Children.Add(message);
            root.Children.Add(buttons);
            Content = root;
        }
    }
}