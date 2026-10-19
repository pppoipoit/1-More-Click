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
        private bool _hasGpeditPending = false;
        private bool _gpeditPendingState = false;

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
        // B36: enabling Tamper Protection (sec_tamper ON) is never scriptable - show the
        // guided "go enable in Windows Security" popup at most once per APPLY/OriDef session.
        private bool _tpEnableSessionPopupShown = false;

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
        // B1c (PM-verified): HideSCAHealth is the proven switch for the Security &
        // Maintenance (Action Center) notification. HKCU => a plain write is enough,
        // no take-ownership/ACL bypass needed (unlike the HKLM service keys).
        private const string ActctrPolicyKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        private const string ActctrValueName = "HideSCAHealth";
        // ── actctr_off: writes to 4 storage groups (all HKCU) ─────────────────
        // MASTER notification channel for Security & Maintenance.
        // NOTE: correct name is "SecurityAndMaintenance" (NOT "SecurityAndManagement"
        // which was the wrong name used in earlier builds and produced no effect).
        // 1 = enabled (notifications shown => ON), 0 = disabled (hidden => OFF).
        private const string ActctrNotifBaseKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance";
        private const string ActctrNotifValueName = "Enabled";

        // Maps each active SecurityMaintenance entry Id → sub-channel key path
        // (relative to ActctrNotifBaseKey). Grayed items are excluded.
        // These are the 11 active checkboxes in the Control Panel → Security and
        // Maintenance → "Change Security and Maintenance settings" dialog.
        private static readonly Dictionary<string, string> ActctrSubChannelKeys = new()
        {
            { "sec_internet",      @"Security\Internet Security" },
            { "sec_firewall",      @"Security\Network Firewall" },
            { "sec_uac",           @"Security\User Account Control" },
            { "sec_virus",         @"Security\Virus Protection" },
            { "maint_backup",      @"Maintenance\Windows Backup" },
            { "maint_auto",        @"Maintenance\Automatic Maintenance" },
            { "maint_drive",       @"Maintenance\Drive Status" },
            { "maint_trouble",     @"Maintenance\Windows Troubleshooting" },
            { "maint_filehistory", @"Maintenance\File History" },
            { "maint_storage",     @"Maintenance\Storage Spaces" },
            { "maint_workfolders", @"Maintenance\Work Folders" },
        };

        // Grayed/policy-managed items in the dialog that must NEVER be touched.
        private static readonly HashSet<string> ActctrGrayedIds = new()
        {
            "maint_windowsupdate", // Windows Update (grayed in dialog)
            // Spyware/MA, Microsoft account, Windows activation, Device software,
            // Startup apps, HomeGroup - not in SecurityMaintenance catalog.
        };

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
                // b30 palette: DeadEnd/Paradise7 ON indicator is NEUTRAL DARK GRAY
                // (owner request: black/gray like the OFF state - no teal/green, no ShockingPink).
                // Locked-row hint text uses the same gray so the whole locked board reads dead/
                // inactive. WPF Colors.DarkGray = #FFA9A9A9. (ShockingPink reverted b28,
                // AccentBrush teal replaced b30.) Styles.xaml keeps ShockingPink/NeonGreen defs.
                bool extremeActiveOnCard = (card.Tag == "deadEnd" && _deadEndExtreme)
                                        || (card.Tag == "paradise7" && _paradise7Extreme);
                var activeIndicator = new SolidColorBrush(Colors.DarkGray);
                activeIndicator.Freeze();
                labelPanel.Children.Add(new TextBlock
                {
                    Text = card.Label,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12.5,
                    Foreground = extremeActiveOnCard ? activeIndicator : (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                    VerticalAlignment = VerticalAlignment.Center
                });
                labelPanel.Children.Add(new TextBlock
                {
                    Text = card.Hint,
                    FontFamily = new FontFamily("Courier New"),
                    FontSize = 10,
                    Foreground = rowLocked ? activeIndicator : (Brush)Application.Current.FindResource("TextMutedBrush")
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
                var blockedText = new TextBlock { Text = "◉ BLOCKED", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.FindResource("ShockingPinkBrush"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) };
                blockedText.SetBinding(UIElement.VisibilityProperty, new Binding("IsBlockedVisible") { Source = item, Converter = new BooleanToVisibilityConverter() });
                labelPanel.Children.Add(blockedText);
                // PHASE2-P4-SUPERCOMBO-TOGGLE: these WU rows render outside the XAML
                // DataTemplate, so the real-OS gate is applied here - unsupported rows
                // are disabled with the same tsundere tooltip as the ItemsControl rows.
                bool osSupported = OSCapabilityService.Current.Supports(item.SupportedOS);
                var toggle = new ToggleButton
                {
                    Style = (Style)Application.Current.FindResource("ToggleSwitch"),
                    IsChecked = item.IsOn,
                    Tag = item.Id,
                    IsEnabled = !extremeLocked && osSupported
                };
                if (extremeLocked) toggle.Opacity = 0.3;
                if (!osSupported) toggle.ToolTip = OSCapabilityService.UnsupportedFeatureTooltip;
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


                // gpedit_home is command-type (DISM) but has a REAL load path
                // (Pro+ = native ON+greyed / Home = DISM-package detection).
                // It MUST be branched BEFORE the IsCmdType gate below — placing it
                // inside `if (!item.IsCmdType)` makes it dead code (fall-through to
                // the generic "command type, assumed off" else branch).

                if (IsGpeditHomeItem(item))

                {

                    LoadGpeditHomeState(item, snapshotSeed);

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

                    // B40: merged parent truth = ANY child live ON (was All()).
                    // ApplySystemStartupDelay writes only the bcdedit timeout and merely
                    // flips no_logevent's VM flag (LogEvent registry stays at Windows
                    // default) - All() rendered the visible row OFF on fresh machines
                    // even with timeout=30. Children are always queued together, so
                    // Any() is behavior-identical for the deferred-queue path.
                    bool allChildrenOn = children.Any(c => c.IsOn);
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

                if (IsGpeditHomeItem(item))
                {
                    // gpedit_home: REAL edition gate (not an OS-tag gate).
                    // Pro/Enterprise/Education/Server = gpedit.msc is NATIVE → the row
                    // must render ON + greyed (IsCompatible=false drives the XAML
                    // opacity + disabled bindings). Windows Home stays enabled so the
                    // DISM install/remove path is reachable. The generic line below
                    // would re-set IsCompatible=true (SupportedOS contains the tag)
                    // and un-grey the row, so this branch must come first.
                    item.IsCompatible = !OSCapabilityService.Current.IsWindowsProOrHigher;
                    continue;
                }

                item.IsCompatible = item.SupportedOS?.Contains(_os) ?? true;
            }

            CfgList.ItemsSource = null;
            CfgList.ItemsSource = displayItems;
            _currentDisplayItems = displayItems; // B40: lets RefreshMergedParentRows reach the displayed parent VMs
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
            else if (IsGpeditHomeItem(item))
            {
                _gpeditPendingState = turningOn;
                _hasGpeditPending = true;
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
                }
            }

            if (_hasGpeditPending)
            {
                // Windows Pro+: gpedit.msc is native, nothing to apply (toggle is greyed out)
                if (OSCapabilityService.Current.IsWindowsProOrHigher)
                {
                    Log(">> Applying pending gpedit_home change... Windows Pro+ - native, skipped");
                    _hasGpeditPending = false;
                }
                else
                {
                    var gpeditItem = _allItems.FirstOrDefault(i => IsGpeditHomeItem(i));
                    if (gpeditItem != null)
                    {
                        Log(">> Applying pending gpedit_home change...");
                        ApplyGpeditHomeToggle();
                        _hasGpeditPending = false;
                    }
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
                // PHASE2-P5-WU-APPLY-GUARD: the real-OS gate wins over any queued state -
                // a WU write for an unsupported OS is dropped, never attempted.
                if (!OSCapabilityService.Current.Supports(item.SupportedOS))
                {
                    item.IsPending = false;
                    item.PendingState = false;
                    Log("[APPLY] WU " + item.Id + " -> SKIPPED (real OS not supported per OSCapabilityService)");
                    continue;
                }
                bool desiredOn = _macroDesired.TryGetValue(item.Id, out var d) ? d : item.PendingState;
                Log($"[APPLY] WU {item.Id} -> {(desiredOn ? "ON" : "OFF")}");

                var (ok, msg) = ApplyToggle(item, desiredOn);

                // Refresh actual state; clear the PENDING chip only when the write truly
                // landed (desired == actual). A blocked/wrong write leaves the PENDING chip
                // so the user can retry after unlocking (turn the extreme off).
                // PHASE3-WIN7: wu_os on Win7 lives under Auto Update\AUOptions, so the
                // verify read must target the remapped key - not the Win10/11 policy key.
                string wuEffKey = item.Key;
                string wuEffVal = item.ValueName;
                if (OSCapabilityService.Current.IsWin7 && item.Id == "wu_os"
                    && Win7RegistryAdapter.TryGetWin7Equivalent(item.Id, out string wuW7Key, out string wuW7Val))
                {
                    wuEffKey = wuW7Key;
                    wuEffVal = wuW7Val;
                }
                var actual = RegistryHelper.ReadValue(item.Hive, wuEffKey, wuEffVal);
                bool actualOn;
                if (OSCapabilityService.Current.IsWin7 && item.Id == "wu_os")
                {
                    // Win7 AUOptions semantics: 4 = auto (ON), 1 = disabled (OFF).
                    // [OWNER-VERIFY] needs a real Win7 box to confirm the round-trip.
                    actualOn = desiredOn
                        ? (actual is int auOn7 && auOn7 == 4)
                        : (actual is int auOff7 && auOff7 == 1);
                }
                else
                {
                    actualOn = ComputeIsOn(item, actual);
                }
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
            RefreshMergedParentRows(); // B40: verify merged parents recomputed from post-apply children states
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
        /// B35 UI-SYNC: refreshes a toggle's UI after a live re-query (OriDef post-batch).
        /// Forces the IsOn PropertyChanged notification even when the value did not change
        /// (a plain same-value assignment raises no PropertyChanged, so WPF would not
        /// repaint), clears the PENDING chip, and re-syncs the merged-row child mapping
        /// so the next RenderList shows truthful toggles.
        /// </summary>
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

            // B35 fix (PM-verified Win11 bug): the Enable/Disable-ComputerRestore cmdlet
            // runs without error but the registry never changes. Replaced with a DIRECT
            // registry write of DisableSR (HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\
            // SystemRestore), system drive C: only:
            //   ON  = DisableSR 0 (factory, C: protected)
            //   OFF = DisableSR 1 (all drives stay disabled)
            int targetVal = isOn ? 0 : 1;
            Log("[SYSPROTECT] Executing direct registry write: HKLM\\" + SystemRestoreKey + "\\DisableSR = " + targetVal);

            // WriteValueWithAclBypass: plain write first; if the key denies access it
            // enables SeTakeOwnershipPrivilege, takes ownership, grants Admins
            // FullControl and retries (fallback strategy - rule 06).
            var (ok, msg) = RegistryHelper.WriteValueWithAclBypass("HKLM", SystemRestoreKey, "DisableSR", targetVal, "DWORD", broadcast: false);
            Log("[SYSPROTECT] C: DisableSR=" + targetVal + (isOn ? " (factory)" : "") + (ok ? "" : " -> WRITE FAILED: " + msg));

            // PM-required proof: verify with Get-ItemProperty after the write.
            bool verified = false;
            if (ok)
            {
                try
                {
                    var (vOk, vMsg) = ProcessHelper.RunPowerShell(
                        "$p = Get-ItemProperty 'HKLM:\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\SystemRestore' -Name DisableSR -ErrorAction SilentlyContinue; " +
                        "if ($p) { 'DisableSR=' + $p.DisableSR } else { 'DisableSR=MISSING' }");
                    var vText = (vMsg ?? "").Trim();
                    if (vOk && vText.Contains("DisableSR=" + targetVal))
                    {
                        verified = true;
                        Log(">> [SYSPROTECT] verified via Get-ItemProperty: " + vText);
                    }
                    else
                    {
                        Log(">> [SYSPROTECT] VERIFY MISMATCH (ok=" + vOk + "): " + (vText.Length == 0 ? "<no output>" : vText));
                    }
                }
                catch (Exception verifyEx)
                {
                    Log(">> [SYSPROTECT] verify exception: " + verifyEx.Message);
                }
            }

            if (ok && verified)
            {
                _sysRestoreFailedDrives.Clear();
                SetItemOnOff("sys_protect", isOn);
            }
            else
            {
                // Truthful reporting: write/verify failure -> chip BLOCKED.
                _sysRestoreFailedDrives.Clear();
                _sysRestoreFailedDrives.Add("C: DisableSR write/verify failed (target=" + targetVal + ")");
                var item = _allItems.FirstOrDefault(i => i.Id == "sys_protect");
                if (item != null) item.IsBlocked = true;
                Log(">> SystemRestore BLOCKED: DisableSR did not verify (target=" + targetVal + ")");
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

        /// <summary>Reads System Protection ON/OFF for the system drive (C:) - DisableSR registry value FIRST (B35: the app writes DisableSR directly, so it is authoritative), Win32_ShadowStorage check as fallback.</summary>
        private static bool IsSystemDriveProtected()
        {
            try
            {
                // B35 primary: DisableSR == 0 means System Protection is enabled (factory).
                // The app now WRITES DisableSR directly, so the registry is authoritative.
                var disableSR = RegistryHelper.ReadValue("HKLM", SystemRestoreKey, "DisableSR");
                if (disableSR != null) return Convert.ToInt32(disableSR) == 0;

                // Fallback (value absent): Win32_ShadowStorage check.
                var (ok, msg) = ProcessHelper.RunPowerShell(
                    "$ss = Get-CimInstance Win32_ShadowStorage -ErrorAction SilentlyContinue | Where-Object { $_.Volume -like 'C:*' }; " +
                    "if ($ss) { 'PROTECTION_ON' } else { 'PROTECTION_OFF' }");
                if (ok)
                {
                    if (msg.Contains("PROTECTION_ON")) return true;
                    if (msg.Contains("PROTECTION_OFF")) return false;
                }
                // Missing value + inconclusive query = factory assumption (ON).
                return true;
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
            ModernPopup.Info(Window.GetWindow(this),
                "Explorer ถูกแตะแล้วนะ",
                "การตั้งค่า File Explorer ที่แกเพิ่ง apply ต้อง Restart Explorer หรือ log off ก่อนถึงจะมีผลนะ!\n\n" +
                "...ไม่ใช่ฉันอยากบังคับหรอกนะ แต่มันเป็นกฎของ Windows ต่างหาก!");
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

        // READ: byte-array equality for CheckSetting blob verification.
        private static bool ValueEquals(object actual, byte[] expected)
        {
            if (actual == null || expected == null) return false;
            if (actual is byte[] actualBytes)
                return actualBytes.Length == expected.Length
                    && Enumerable.SequenceEqual(actualBytes, expected);
            return false;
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
                // ── Tier 1: MASTER notification channel ─────────────────────
                // Read Windows.SystemToast.SecurityAndMaintenance\Enabled.
                // 1 = enabled (notifications shown => ON), 0 = disabled (OFF).
                var masterRaw = RegistryHelper.ReadValue("HKCU", ActctrNotifBaseKey, ActctrNotifValueName);
                if (masterRaw != null)
                {
                    bool isOn = ValueEquals(masterRaw, 1);
                    Log($"[LOAD] actctr_off: master {ActctrNotifValueName}={masterRaw ?? "null"} -> IsOn={isOn}");
                    return isOn;
                }

                // ── Tier 2: any sub-channel present ───────────────────────
                // If the master key is absent, check the 11 sub-channel Enabled values.
                // If any sub-channel == 1 => ON; if all == 0 => OFF.
                bool anySubPresent = false;
                bool anySubOn = false;
                foreach (var kvp in ActctrSubChannelKeys)
                {
                    string subKey = ActctrNotifBaseKey + "\\" + kvp.Value;
                    var subRaw = RegistryHelper.ReadValue("HKCU", subKey, ActctrNotifValueName);
                    if (subRaw != null)
                    {
                        anySubPresent = true;
                        if (ValueEquals(subRaw, 1)) anySubOn = true;
                    }
                }
                if (anySubPresent)
                {
                    Log($"[LOAD] actctr_off: sub-channels present (anyOn={anySubOn}) -> IsOn={anySubOn}");
                    return anySubOn;
                }

                // ── Tier 3: LEGACY HideSCAHealth fallback ────────────────
                // 1 = notifications disabled (OFF), 0 = enabled (ON).
                // Missing value = Windows factory state = notifications enabled = ON.
                var legacyRaw = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
                bool fallbackOn = !ValueEquals(legacyRaw, 1);
                Log($"[LOAD] actctr_off: {ActctrValueName}={legacyRaw ?? "null"} -> IsOn={fallbackOn} (fallback HideSCAHealth)");
                return fallbackOn;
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

        private void LoadGpeditHomeState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            // Detect if gpedit.msc is already installed
            bool isInstalled = IsGpeditInstalled();

            // Windows Pro/Enterprise/Education: gpedit.msc is native, force ON and grey out toggle
            if (OSCapabilityService.Current.IsWindowsProOrHigher)
            {
                item.IsOn = true;
                item.IsCompatible = false; // Grey out the row via XAML opacity + disabled
                snapshotSeed[item.Id] = 1;
                Log($"[LOAD] {item.Id}: Windows Pro+ detected - gpedit.msc is native, IsOn=true (greyed out)");
            }
            else
            {
                // Windows Home: toggle state depends on whether packages are installed
                item.IsOn = isInstalled;
                item.IsCompatible = true;
                snapshotSeed[item.Id] = isInstalled ? 1 : 0;
                Log($"[LOAD] {item.Id}: Windows Home - gpedit.msc installed={isInstalled}, IsOn={item.IsOn}");
            }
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

        private static bool IsGpeditHomeItem(CfgItemVm item)
            => item?.Id == "gpedit_home";

        private bool IsGpeditInstalled()
        {
            try
            {
                // Check if the Group Policy packages are installed by looking for gpedit.msc
                // or by querying DISM for the packages
                string gpeditPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "gpedit.msc");
                if (File.Exists(gpeditPath))
                {
                    return true;
                }

                // Also check via DISM package list
                var (ok, output) = ProcessHelper.RunCommand("dism /online /get-packages /format:table");
                if (ok && output != null)
                {
                    // Check for GroupPolicy ClientTools and ClientExtensions packages
                    if (output.Contains("Microsoft-Windows-GroupPolicy-ClientTools-Package") &&
                        output.Contains("Microsoft-Windows-GroupPolicy-ClientExtensions-Package"))
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[GPEDIT] Detection failed: " + ex.Message);
            }
            return false;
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
            var dlg = new TamperBlockDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                // v1.6.4 b29: windowsdefender://threat still opened the MAIN
                // "Virus & threat protection" page. Owner needs the SETTINGS page
                // (where "Manage settings" lives) -> windowsdefender://threatsettings,
                // then ms-settings:windowsdefender, last resort windowsdefender:// root.
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings") { UseShellExecute = true });
                    Log("[POPUP] Opened Virus & threat protection settings page");
                    Log(">> [DEP] Switch Tamper Protection off, then press APPLY ALL.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log(">> [DEP] Opened Windows Defender Settings (fallback) — switch Tamper Protection off, then press APPLY ALL.");
                    }
                    catch
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("windowsdefender://") { UseShellExecute = true });
                            Log(">> [DEP] Opened Windows Security root (last resort) — navigate manually.");
                        }
                        catch (Exception ex)
                        {
                            Log($">> [DEP] Could not open Windows Security: {ex.Message}");
                        }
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
        private void MarkDefenderTpBlock(CfgItemVm item, bool turnOn, string classified, string rawError = null)
        {
            if (_tpSelfDefenseBlocked) return;
            if (turnOn) return;
            if (item == null) return;
            // v1.6.2 trigger fix: cover the whole Defender family (master switch +
            // dependents). ANY TP self-defense OFF block re-arms the guided popup,
            // so the trigger can no longer miss dependent-row failures.
            if (!IsSecurityMaster(item) && !TamperDependentIds.Contains(item.Id)) return;

            // v1.6.2-b26 trigger hardening: fire on ANY Defender OFF block reason,
            // not just the TP-registry-active message:
            //   * "Tamper Protection self-defense ACTIVE"  -> classified contains "Tamper"
            //   * "Defender engine still active" (MsMpEng) -> classified contains "engine still active"
            //   * "TP must be OFF" variants                -> classified contains "TP must be OFF"
            //   * ACL bypass failure                       -> rawError mentions "unauthorized"
            bool tpBlock = classified != null && (
                classified.Contains("Tamper") ||
                classified.Contains("engine still active") ||
                classified.Contains("TP must be OFF"));
            bool aclDenied = !string.IsNullOrEmpty(rawError) &&
                rawError.IndexOf("unauthorized", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!tpBlock && !aclDenied) return;

            _tpSelfDefenseBlocked = true;
        }

        /// <summary>B36 CASE B: sec_tamper ON is never writable - once per APPLY session
        /// show the "go enable in Windows Security" popup. Open goes straight to
        /// windowsdefender://threatsettings (the page where "Manage settings" lives),
        /// fallback ms-settings:windowsdefender, last resort windowsdefender:// root.</summary>
        private void ShowTamperEnablePopup()
        {
            if (_tpEnableSessionPopupShown) return;
            _tpEnableSessionPopupShown = true;

            var dlg = new TamperEnableDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings") { UseShellExecute = true });
                    Log("[POPUP] TP enable blocked - guided user to Windows Security.");
                    Log("[POPUP] Opened Windows Security threatsettings page.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log("[POPUP] TP enable blocked - guided user to Windows Security (fallback page).");
                    }
                    catch (Exception ex)
                    {
                        Log($"[POPUP] TP enable blocked - could not open Windows Security: {ex.Message}");
                    }
                }
            }
            else
            {
                Log("[POPUP] TP enable blocked - guided user to Windows Security. User chose to postpone.");
            }
        }

        /// <summary>B36: shared post-guide handling for a blocked sec_tamper enable or a
        /// blocked OriDef factory restore - snap the toggle to the registry truth (OFF in
        /// this scenario) and dequeue so no later APPLY ALL / OriDef retries it.</summary>
        private void FlagTamperEnableBlocked(CfgItemVm item)
        {
            ShowTamperEnablePopup(); // B36 CASE B: popup once-per-session before cleanup
            bool truth = IsTamperProtectionActive();
            string stateTxt = truth ? "ON" : "OFF";
            item.IsOn = truth;               // truthful registry position
            item.IsPending = false;
            _systemPendingStates.Remove(item.Id);
            Log($"[TP-ENABLE] {item.Id} enable blocked - toggle truthful {stateTxt}, dequeued, no retry.");
        }

        /// <summary>B-4: modal popup when Defender OFF is blocked by Tamper Protection.
        /// "Open Windows Security" → windowsdefender://threatsettings FIRST (the
        /// "Virus &amp; threat protection settings" page), then ms-settings:windowsdefender,
        /// last resort windowsdefender:// root; "Later" keeps the toggle
        /// PENDING (handled by the caller after this returns).</summary>
        private void ShowTamperActivePopup()
        {
            var dlg = new TamperBlockDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                // v1.6.4 b29: threatsettings opens the "Virus & threat protection
                // settings" page DIRECTLY (owner screenshot target), so Tamper
                // Protection "Manage settings" is one click away.
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings") { UseShellExecute = true });
                    Log("[POPUP] Opened Virus & threat protection settings page");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log("[POPUP] Opened Windows Defender Settings (fallback) — navigate to Virus & threat protection.");
                    }
                    catch
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("windowsdefender://") { UseShellExecute = true });
                            Log("[POPUP] Opened Windows Security root (last resort) — navigate manually.");
                        }
                        catch (Exception ex)
                        {
                            Log($"[POPUP] Could not open Windows Security: {ex.Message}");
                        }
                    }
                }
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
            var dlg = new TamperBlockDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                // v1.6.4 b29: same 3-tier chain as [DEP]/[POPUP] paths.
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings")
                    {
                        UseShellExecute = true
                    });
                    Log(">> [POPUP] Opened Virus & threat protection settings page");
                    Log(">> Please turn off Tamper Protection, then try again.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender")
                        {
                            UseShellExecute = true
                        });
                        Log(">> Opened Windows Defender Settings (fallback) — please turn off Tamper Protection, then try again.");
                    }
                    catch
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("windowsdefender://")
                            {
                                UseShellExecute = true
                            });
                            Log(">> Opened Windows Security root (last resort) — navigate manually.");
                        }
                        catch (Exception ex)
                        {
                            Log($">> Could not open Windows Security: {ex.Message}");
                        }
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

                    // PHASE3-WIN7: legacy registry fallback via Win7RegistryAdapter.
                    // Win10/11 path is 100% unchanged - this block only fires when
                    // OSCapabilityService reports the machine is Windows 7.
                    // No Win7 mapping (TryGetWin7Equivalent == false) -> keep the default
                    // path (same-key items still work on Win7; truly unsupported rows
                    // are already disabled by the Phase 2 gating).
                    string effKey = item.Key;
                    string effVal = item.ValueName;
                    if (OSCapabilityService.Current.IsWin7
                        && !item.IsCmdType
                        && Win7RegistryAdapter.TryGetWin7Equivalent(item.Id, out string w7Key, out string w7Val))
                    {
                        effKey = w7Key;
                        effVal = w7Val;
                        if (item.Id == "wu_os")
                        {
                            // Win7 AUOptions semantics: 4 = auto update (ON), 1 = disabled (OFF).
                            // The catalog NoAutoUpdate 0/1 does NOT translate 1:1 to AUOptions.
                            // [OWNER-VERIFY] needs a real Win7 box to confirm the round-trip.
                            valueToWrite = turnOn ? 4 : 1;
                        }
                        Log("[Win7] " + item.Id + " -> " + item.Hive + "\\" + effKey + "\\" + effVal);
                    }


                    bool ok;
                    string msg;
                    if (IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security")
                    {
                        // WU service keys (wu_service / wu_medic / wu_uso) + ALL
                        // Security-category keys (sec_defender/sec_tamper/sec_smartscreen)
                        // are ACL-locked on Win11 — write via take-ownership + FullControl
                        // bypass, then retry. Never a plain WriteValue for Defender keys.
                        (ok, msg) = RegistryHelper.WriteValueWithAclBypass(
                            item.Hive, effKey, effVal, valueToWrite, item.ValueType);
                        Log($"[APPLY] {item.Label} set to {valueToWrite} (ACL bypass).");
                    }
                    else
                    {
                        (ok, msg) = RegistryHelper.WriteValue(
                            item.Hive, effKey, effVal, valueToWrite, item.ValueType);
                    }

                    if (ok)
                    {
                        var verify = RegistryHelper.ReadValue(item.Hive, effKey, effVal);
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
                DebugActctrLog("--- ApplyActctrToggle START (rev3) ---");
                DebugActctrLog($"Requested state: {(turnOn ? "ON/enabled" : "OFF/disabled")}");

                // PHASE3-WIN7-GUARD: actctr_off (HideSCAHealth) has NO Win7 equivalent.
                // Phase 2 gating already disables this toggle on Win7 - this is the
                // apply-side safety net. Never write a Win10/11-only key on Win7.
                if (OSCapabilityService.Current.IsWin7)
                {
                    if (!Win7RegistryAdapter.TryGetWin7Equivalent(item.Id, out _, out _))
                    {
                        Log("[Win7] \u0e1b\u0e38\u0e48\u0e21 '" + item.Label + "' \u0e44\u0e21\u0e48\u0e21\u0e35\u0e1a\u0e19 Win7 \u0e2b\u0e23\u0e2d\u0e01\u0e19\u0e30 \u0e1a\u0e30... \u0e1a\u0e32\u0e01\u0e30!");
                        DebugActctrLog("Win7: actctr_off has no Win7 equivalent - write skipped.");
                        item.IsOn = !turnOn;
                        return;
                    }
                }

                // Values: 1 = enabled/ON, 0 = disabled/OFF
                //   master + sub-channels: 1=ON, 0=OFF
                //   HideSCAHealth:       1=OFF, 0=ON (inverted legacy semantics)
                int desiredNotif = turnOn ? 1 : 0;  // master + sub-channels
                int desiredHide  = turnOn ? 0 : 1;  // legacy HideSCAHealth

                bool allVerified = true;
                var failures = new List<string>();

                // ── GROUP 1: MASTER notification channel ──────────────────
                {
                    var (ok, msg) = RegistryHelper.WriteValue(
                        "HKCU", ActctrNotifBaseKey, ActctrNotifValueName, desiredNotif, "DWORD", broadcast: false);
                    var verify = RegistryHelper.ReadValue("HKCU", ActctrNotifBaseKey, ActctrNotifValueName);
                    bool verified = ok && ValueEquals(verify, desiredNotif);
                    DebugActctrLog($"GROUP1 master: {ActctrNotifBaseKey}\\{ActctrNotifValueName} desired={desiredNotif} ok={ok} verify={verify ?? "null"} verified={verified}");
                    if (verified)
                        Log($">> OK: master notification channel {ActctrNotifValueName}={desiredNotif} (verified)");
                    else
                    {
                        allVerified = false;
                        failures.Add($"master {ActctrNotifValueName}: {msg}");
                    }
                }

                // ── GROUP 2: 11 sub-channel Enabled values ─────────────────
                foreach (var kvp in ActctrSubChannelKeys)
                {
                    string subChannel = kvp.Value;
                    string subKey = ActctrNotifBaseKey + "\\" + subChannel;
                    var (ok, msg) = RegistryHelper.WriteValue(
                        "HKCU", subKey, ActctrNotifValueName, desiredNotif, "DWORD", broadcast: false);
                    var verify = RegistryHelper.ReadValue("HKCU", subKey, ActctrNotifValueName);
                    bool verified = ok && ValueEquals(verify, desiredNotif);
                    DebugActctrLog($"GROUP2 sub-channel {subChannel}: desired={desiredNotif} ok={ok} verify={verify ?? "null"} verified={verified}");
                    if (verified)
                        Log($">> OK: sub-channel '{subChannel}' {ActctrNotifValueName}={desiredNotif} (verified)");
                    else
                    {
                        allVerified = false;
                        failures.Add($"sub-channel '{subChannel}': {msg}");
                    }
                }

                // ── GROUP 3: 11 CheckSetting values ─────────────────
                // ON = DELETE all 11 CheckSetting values (absence = checked by default).
                // OFF = write UncheckedBlob (existing correct behavior).
                // Do NOT write any dummy/fabricated 16-byte blobs.
                if (turnOn)
                {
                    var checkSettingSubkeys = new[]
                    {
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.101",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.100",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.104",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100",
                        @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001",
                    };
                    foreach (var subkey in checkSettingSubkeys)
                    {
                        var (ok, msg) = RegistryHelper.DeleteValue("HKCU", subkey, "CheckSetting");
                        var verify = RegistryHelper.ReadValue("HKCU", subkey, "CheckSetting");
                        bool verified = verify == null;
                        DebugActctrLog($"GROUP3 delete CheckSetting '{subkey}': ok={ok} verified={verified}");
                        if (verified)
                            Log($">> OK: CheckSetting '{subkey}' deleted (verified absent)");
                        else
                        {
                            allVerified = false;
                            failures.Add($"CheckSetting '{subkey}': {msg}");
                        }
                    }
                }
                else
                {
                    foreach (var kvp in RegistryCatalog.SecurityMaintenance)
                    {
                        string entryId = kvp.Key;
                        if (entryId == "actctr_off") continue;
                        if (ActctrGrayedIds.Contains(entryId)) continue;
                        if (!ActctrSubChannelKeys.ContainsKey(entryId)) continue;

                        var entry = kvp.Value;
                        byte[] blob = entry.UncheckedBlob;
                        var (ok, msg) = RegistryHelper.WriteValue(
                            "HKCU", entry.Key, entry.ValueName, blob, "BINARY", broadcast: false);
                        var verify = RegistryHelper.ReadValue("HKCU", entry.Key, entry.ValueName);
                        bool verified = ok && ValueEquals(verify, blob);
                        DebugActctrLog($"GROUP3 blob {entryId} ({entry.Label}): unchecked ok={ok} verified={verified} blobLen={blob.Length}");
                        if (verified)
                            Log($">> OK: CheckSetting blob '{entry.Label}' = unchecked pattern (verified, {blob.Length} bytes)");
                        else
                        {
                            allVerified = false;
                            failures.Add($"blob {entryId} ({entry.Label}): {msg}");
                        }
                    }
                }

                // ── GROUP 4: LEGACY HideSCAHealth ──────────────────────────
                {
                    var (ok, msg) = RegistryHelper.WriteValue(
                        "HKCU", ActctrPolicyKey, ActctrValueName, desiredHide, "DWORD", broadcast: false);
                    var verify = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
                    bool verified = ok && ValueEquals(verify, desiredHide);
                    DebugActctrLog($"GROUP4 HideSCAHealth: desired={desiredHide} ok={ok} verify={verify ?? "null"} verified={verified}");
                    if (verified)
                        Log($">> OK: HideSCAHealth={desiredHide} (verified)");
                    else
                    {
                        allVerified = false;
                        failures.Add($"HideSCAHealth: {msg}");
                    }
                }

                // ── RESULT ──────────────────────────────────────────────────
                if (allVerified)
                {
                    item.IsOn = turnOn;
                    Log($">> OK: {item.Label} = {(turnOn ? "ON" : "OFF")} (master + 11 sub-channels + 11 blobs + HideSCAHealth all verified)");
                    DebugActctrLog($"Wrote + verified ALL 4 groups: master={desiredNotif}, 11subs={desiredNotif}, 11blobs={(turnOn ? "checked" : "unchecked")}, HideSCAHealth={desiredHide}");
                }
                else
                {
                    item.IsOn = !turnOn;
                    var reason = string.Join("; ", failures);
                    Log($"BLOCKED: {item.Label}: {ClassifyWriteFailure(item, reason)}");
                    DebugActctrLog($"FAILED: {failures.Count} group(s) failed verification");
                }

                DebugActctrLog("--- ApplyActctrToggle END (rev3) ---");
            }
            catch (Exception ex)
            {
                Log($"[APPLY] actctr_off: EXCEPTION: {ex.GetType().Name}: {ex.Message}");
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

        // ─────────────────────────────────────────────────────────────────────────
        // Dedicated gpedit.msc install/uninstall action (runs ONLY inside Apply pipeline).
        // The toggle click handler remains queue-only — this never runs on click.
        // ─────────────────────────────────────────────────────────────────────────
        private void ApplyGpeditHomeToggle()
        {
            var gpeditItem = _allItems.FirstOrDefault(i => IsGpeditHomeItem(i));
            if (gpeditItem == null)
            {
                Log("[GPEDIT] gpedit_home item not found in _allItems");
                return;
            }

            bool turnOn = _gpeditPendingState;
            Log($">> Applying gpedit_home toggle: turnOn={turnOn}");

            if (turnOn)
            {
                // Install gpedit.msc packages via DISM
                var (ok, output) = ProcessHelper.RunCommand(
                    "dism /online /add-package /packagepath:\"Microsoft-Windows-GroupPolicy-ClientTools-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8,Microsoft-Windows-GroupPolicy-ClientExtensions-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8\" /norestart");
                if (!ok)
                {
                    Log("[ERROR] gpedit_home: DISM install failed - " + output);
                }
                else
                {
                    Log("[GPEDIT] gpedit_home: installed successfully");
                }
            }
            else
            {
                // Remove gpedit.msc packages via DISM
                var (ok, output) = ProcessHelper.RunCommand(
                    "dism /online /remove-package /packagename:Microsoft-Windows-GroupPolicy-ClientTools-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8 /packagename:Microsoft-Windows-GroupPolicy-ClientExtensions-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8 /norestart");
                if (!ok)
                {
                    Log("[ERROR] gpedit_home: DISM remove failed - " + output);
                }
                else
                {
                    Log("[GPEDIT] gpedit_home: removed successfully");
                }
            }
        }

        private void ApplyUacToggle(CfgItemVm item, bool turnOn, bool showRestartMessage = true)
        {
            // PHASE3-WIN7-GUARD: UAC uses the SAME key on Win7 (EnableLUA under
            // HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System).
            // The adapter returns true with the identical path, so the existing
            // write below stays unchanged on Win7 too.
            if (OSCapabilityService.Current.IsWin7)
            {
                if (!Win7RegistryAdapter.TryGetWin7Equivalent(item.Id, out string uacW7Path, out string uacW7Val))
                {
                    Log("[Win7] \u0e1b\u0e38\u0e48\u0e21 '" + item.Label + "' \u0e44\u0e21\u0e48\u0e21\u0e35\u0e1a\u0e19 Win7 \u0e2b\u0e23\u0e2d\u0e01\u0e19\u0e30 \u0e1a\u0e30... \u0e1a\u0e32\u0e01\u0e30!");
                    item.IsOn = !turnOn;
                    return;
                }
                Log("[Win7] UAC: same key on Win7 (HKLM\\" + uacW7Path + "\\" + uacW7Val + ") - write proceeds unchanged.");
            }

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
                ModernPopup.Error(Window.GetWindow(this),
                    "เปลี่ยน UAC ไม่สำเร็จนะ!",
                    "เขียนค่า UAC ลง registry ไม่ครบทุก key อ่ะ!\n\n" +
                    string.Join("\n", failures.Take(4)) +
                    "\n\nตรวจสอบดีๆ ว่าแกรันแบบ Administrator อยู่นะ! บอกให้แล้วว่าอย่าให้มันพัง!");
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
                ModernPopup.Info(Window.GetWindow(this),
                    "ต้องรีสตาร์ทก่อนนะ!",
                    "UAC ถูกเขียนเรียบร้อยแล้ว แต่จะมีผลก็ต่อเมื่อรีสตาร์ท Windows แล้วเท่านั้นนะ!\n\n" +
                    "รีสตาร์ทเองแล้วกันล่ะ... ฉันไม่ได้ใจร้ายหรอก แต่ระบบเขาก็ทำงานแบบนี้มาตั้งแต่แรก!");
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
            if (actctrItem != null) ApplyActctrToggle(actctrItem, true);

            foreach (var item in _allItems.Where(i => !i.IsMergedRow && i.Id != "uac_off" && i.Id != "actctr_off"))
            {

                if (item.Id == "sys_protect")
                {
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
                    liveValue = RegistryHelper.ReadValue("HKCU", ShortcutArrowKey, "IsShortcut");
                    return liveValue != null; // ON ⇔ IsShortcut value exists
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
                    return liveValue != null && Convert.ToInt32(liveValue) == 2;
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
                // LAZ1 - danger-zone confirm dialog entry (modal, scrim overlay, no action on cancel).
        private void LazarusPitRescueAction(object sender, RoutedEventArgs e)
        {
            var dlg = new LazarusConfirmDialog(Window.GetWindow(this), RunLazarusRescueAsync);
            dlg.ShowDialog();
        }

        // LAZ1 - rescue sequence: (a) snapshot first, (b) run the existing rescue
        // logic, (c) result lines appended via the existing Log() writer.
        // The dialog stays open until this sequence finishes.
        // LAZ2 order: snapshot -> WMI -> ACL -> Hard-Disable Revive -> Cache Purge -> Store -> summary.
        // LAZ6: Store Reset now also runs the silent wsreset Store cache reset, and the
        // rescue optionally continues with the opt-in stage 2 "Deep Repair" (DISM + SFC).
        // LAZ2 thread fix: ALL state reads from _allItems (IsToggleOn / CfgItemVm fields)
        // happen HERE on the UI thread BEFORE any background work starts — background
        // threads receive plain immutable parameters only.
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
        private string ApplySecurityCatalogItem(CfgItemVm item, bool turnOn)
        {
            try
            {
                // B36 CASE B: enabling Tamper Protection (sec_tamper ON) is not scriptable -
                // the value is owned by the Windows Security platform and self-defense
                // reverts any external write. Guide the user to the Windows Security UI
                // (popup once per APPLY session) and dequeue so future APPLY ALL never
                // retries. `item.IsPending` gates the intercept so the re-apply pass
                // (already-ON items) never shows this popup for untouched toggles.
                if (item.Id == "sec_tamper" && turnOn && item.IsPending)
                {
                    FlagTamperEnableBlocked(item);
                    item.IsBlocked = true;
                    return "BLOCKED";
                }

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
                    MarkDefenderTpBlock(item, turnOn, classified, msg);
                    item.IsOn = turnOn;
                    item.IsPending = false;
                    item.IsBlocked = true;
                    return "BLOCKED";
                }

                // RTP durability: registry says OFF but Defender may revert within seconds.
                if (item.Id == "sec_rtp" && !turnOn && !VerifyRtpDurability(item))
                {
                    Log("BLOCKED: Real-Time Protection: RTP self-defense reverted the change. Requires Tamper Protection OFF first.");
                    MarkDefenderTpBlock(item, turnOn,
                        "BLOCKED: Real-Time Protection: RTP self-defense reverted the change. Requires Tamper Protection OFF first.");
                    item.IsOn = turnOn;        // B-3 P6 Task 4: KEEP desired position — no silent snap-back
                    item.IsPending = false;
                    item.IsBlocked = true;     // red BLOCKED chip + reason logged above
                    return "BLOCKED";
                }

                // A2: win_defender — engine must actually be gone, not just the registry key.
                if (IsSecurityMaster(item) && !turnOn && !VerifyDefenderRuntimeDisabled(item.Id))
                {
                    Log("BLOCKED: Windows Defender: Defender engine still active (MsMpEng running). Registry disable ignored on this build. TP must be OFF; reboot may be required.");
                    MarkDefenderTpBlock(item, turnOn,
                        "BLOCKED: Windows Defender: Defender engine still active (MsMpEng running). Registry disable ignored on this build. TP must be OFF; reboot may be required.");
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
                MarkDefenderTpBlock(item, turnOn, classified, ex.Message);
                item.IsPending = false;
                item.IsBlocked = true;
                return "BLOCKED";
            }
        }

        /// <summary>Helper — current ON/OFF state of a managed toggle by id.</summary>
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

    // ── v1.6.2 UI Polish: modern custom-chrome popup base (code-only, no XAML) ──
    // No default Windows chrome: WindowStyle=None + AllowsTransparency + rounded
    // 8px border + soft DropShadow (10/3/0.3) + custom title bar with close button.
    // Every popup in the app inherits from this.
    internal abstract class ModernDialogBase : Window
    {
        protected ModernDialogBase(string title, double width = 540)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;   // lets the rounded border show
            Width = width;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;

            // T3d: title bar follows theme tokens
            var titleBar = new Grid
            {
                Margin = new Thickness(24, 16, 16, 0),
                Background = (Brush)Application.Current.FindResource("BgBarBrush")
            };
            titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleText = new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 15,
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(titleText, 0);
            titleBar.Children.Add(titleText);

            var closeBtn = new Button
            {
                Content = "✕",
                Width = 30,
                Height = 26,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = (Brush)Application.Current.FindResource("TextSecondaryBrush"),
                FontWeight = FontWeights.Bold,
                FontSize = 13
            };
            closeBtn.Click += (s, e) => Close();
            Grid.SetColumn(closeBtn, 1);
            titleBar.Children.Add(closeBtn);

            // T3d: content panel follows theme tokens
            Body = new StackPanel
            {
                Margin = new Thickness(24, 12, 24, 20),
                Background = (Brush)Application.Current.FindResource("BgBarBrush")
            };

            var root = new StackPanel();
            root.Children.Add(titleBar);
            root.Children.Add(Body);

            var chrome = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = (Brush)Application.Current.FindResource("BgMainBrush"),   // T3d: dialog background follows theme
                BorderBrush = (Brush)Application.Current.FindResource("BorderBrush"),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    ShadowDepth = 3,
                    Opacity = 0.15,
                    Direction = 315
                }
            };
            chrome.Child = root;
            Content = chrome;

            // Whole surface is draggable (replaces the removed Windows title bar).
            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                { try { DragMove(); } catch { } }
            };
        }

        /// <summary>Content area below the custom title bar — add message + buttons here.</summary>
        protected StackPanel Body { get; }

        protected TextBlock MakeMessage(string text)
        {
            return new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13.5,
                LineHeight = 22,
                Background = (Brush)Application.Current.FindResource("BgLogBrush"),   // T3d: message body area follows theme
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                Margin = new Thickness(0, 4, 0, 18)
            };
        }

        protected Button MakeDialogButton(string label, bool isPrimary = false)
        {
            // T3d: primary (OK/confirm) button is ALWAYS accent-highlighted with
            // on-accent foreground; secondary/cancel stays plain + subordinate.
            var accentBrush = (Brush)Application.Current.FindResource("AccentBrush");
            var onAccentBrush = Application.Current.TryFindResource("OnAccentBrush") as Brush ?? Brushes.White;
            return new Button
            {
                Content = label,
                MinWidth = 110,
                Margin = new Thickness(8, 0, 0, 0),
                Padding = new Thickness(10, 6, 10, 6),
                Cursor = System.Windows.Input.Cursors.Hand,
                FontWeight = FontWeights.Bold,
                Background = isPrimary ? accentBrush : (Brush)Application.Current.FindResource("BgBarBrush"),
                BorderBrush = isPrimary ? accentBrush : (Brush)Application.Current.FindResource("BorderBrush"),
                BorderThickness = new Thickness(1),
                Foreground = isPrimary ? onAccentBrush : (Brush)Application.Current.FindResource("TextPrimaryBrush")
            };
        }

        protected StackPanel MakeButtonRow(params Button[] buttons)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            // B33 button-order fix (position/margin only): gap BETWEEN buttons; the
            // first (primary) button sits flush - clear its leading 8px margin.
            for (int btnIdx = 0; btnIdx < buttons.Length; btnIdx++)
            {
                buttons[btnIdx].Margin = btnIdx == 0 ? new Thickness(0) : new Thickness(8, 0, 0, 0);
                row.Children.Add(buttons[btnIdx]);
            }
            return row;
        }
    }

    // ── UX-1 close guard + TP block popup (tsundere Thai, modern chrome) ──
    internal class CloseGuardDialog : ModernDialogBase
    {
        public enum CloseGuardChoice { Cancel, ApplyNow, Discard }

        public CloseGuardChoice Choice { get; private set; } = CloseGuardChoice.Cancel;

        public CloseGuardDialog(int pendingCount)
            : base("เดี๋ยวก่อน! ยังไม่ได้บันทึกนะ", 560)
        {
            Body.Children.Add(MakeMessage(
                "แกยังมีการตั้งค่าที่ค้างอยู่ (Pending) เลยนะ จะปิดแอปทิ้งเฉยๆ เหรอ?\n" +
                "จะให้ฉันบันทึกให้ (Apply now), ทิ้งมันไปเลย (Discard),\n" +
                "หรือจะให้แกกลับไปคิดใหม่ (Cancel)?\n" +
                "เลือกเร็วๆ ฉันไม่รอแกนานหรอก!"));

            // v1.6.5: neon accent removed from popups - theme default button styling.
            var applyBtn   = MakeDialogButton("บันทึกเลย (Apply now)", true);
            var discardBtn = MakeDialogButton("ทิ้งไป (Discard)");
            var cancelBtn  = MakeDialogButton("คิดก่อน (Cancel)");

            applyBtn.Click   += (s, e) => { Choice = CloseGuardChoice.ApplyNow; Close(); };
            discardBtn.Click += (s, e) => { Choice = CloseGuardChoice.Discard;  Close(); };
            cancelBtn.Click  += (s, e) => { Choice = CloseGuardChoice.Cancel;   Close(); };

            Body.Children.Add(MakeButtonRow(applyBtn, discardBtn, cancelBtn));

            // Chrome X / Esc keeps the default Choice = Cancel → aborts the close.
        }
    }

    // ── B-3 P5 / B-4 merged: Tamper Protection block popup (code-only, no XAML) ──
    internal class TamperBlockDialog : ModernDialogBase
    {
        public bool OpenSecurityRequested { get; private set; } = false;

        public TamperBlockDialog()
            : base("Tamper Protection ยังเปิดอยู่นะ!", 600)
        {
            // Critical warning indicator — theme default per v1.6.5 palette.
            Body.Children.Add(new TextBlock
            {
                Text = "⚠",
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            Body.Children.Add(MakeMessage(
                "เฮ้ย! จะปิด Windows Defender ทั้งที่ Tamper Protection ยังเปิดอยู่เนี่ยนะ?\n" +
                "ระบบมันจะบล็อกแกทันที! ไปปิดมันที่ Windows Security เดี๋ยวนี้...\n" +
                "ไม่ใช่เพราะเป็นห่วงแกนะ แต่ระบบมันพังแล้วฉันลำบากต่างหาก!\n" +
                "กดปุ่มข้างล่างเพื่อไปปิดเดี๋ยวนี้!"));

            var openBtn  = MakeDialogButton("ไปปิดที่ Windows Security เดี๋ยวนี้", true);
            openBtn.MinWidth = 250;
            var laterBtn = MakeDialogButton("เอาไว้ก่อน (Later)");

            openBtn.Click  += (s, e) => { OpenSecurityRequested = true;  Close(); };
            laterBtn.Click += (s, e) => { OpenSecurityRequested = false; Close(); };

            Body.Children.Add(MakeButtonRow(openBtn, laterBtn));
        }
    }

    // ── v1.6.4 b27: generic modern message dialog (replaces every remaining
    // System.Windows.MessageBox in the app). Inherits ALL chrome rules from
    // ModernDialogBase: no default chrome, AllowsTransparency, rounded 8,
    // soft shadow, custom title bar with drag move + close.
    // ---- B36: Tamper Protection ENABLE popup (code-only, no XAML) ----
    // Appears when sec_tamper is queued ON / factory-restored: enabling Tamper
    // Protection is NOT scriptable - it must be done by a human in the Windows
    // Security UI. Mirror class of TamperBlockDialog with opposite guidance.
    internal class TamperEnableDialog : ModernDialogBase
    {
        public bool OpenSecurityRequested { get; private set; } = false;

        public TamperEnableDialog()
            : base("Tamper Protection ยังปิดอยู่นะ!", 600)
        {
            Body.Children.Add(new TextBlock
            {
                Text = "⚠",
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            Body.Children.Add(MakeMessage(
                "จะเปิด Tamper Protection เหรอ? ระบบมันไม่ยอมให้ฉันเขียนค่าเองหรอก\n" +
                "ต้องไปกดเปิดเองที่ Windows Security เท่านั้น! กดปุ่มข้างล่างแล้วไปเปิดซะ...\n" +
                "ไม่ใช่เพราะฉันอยากสั่งแกนะ แต่ Microsoft มันล็อกไว้แบบนี้ต่างหาก!"));

            var openBtn  = MakeDialogButton("ไปเปิดที่ Windows Security เดี๋ยวนี้", true);
            openBtn.MinWidth = 250;
            var laterBtn = MakeDialogButton("เอาไว้ก่อน");

            openBtn.Click  += (s, e) => { OpenSecurityRequested = true;  Close(); };
            laterBtn.Click += (s, e) => { OpenSecurityRequested = false; Close(); };

            Body.Children.Add(MakeButtonRow(openBtn, laterBtn));
        }
    }
    internal class ModernMessageDialog : ModernDialogBase
    {
        public bool Confirmed { get; private set; } = false;

        public ModernMessageDialog(string title, string message, string[] buttonLabels,
                                   Brush accentBrush = null, string glyph = null)
            : base(title)
        {
            if (!string.IsNullOrEmpty(glyph))
            {
                Body.Children.Add(new TextBlock
                {
                    Text = glyph,
                    FontSize = 30,
                    FontWeight = FontWeights.Bold,
                    Foreground = accentBrush ?? (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                    Margin = new Thickness(0, 2, 0, 6)
                });
            }

            Body.Children.Add(MakeMessage(message));

            // Primary action is buttonLabels[0]; it gets the accent background and
            // decides Confirmed=true. B33 button-order fix: primary = LEFT, secondary/cancel = RIGHT.
            var buttons = new Button[buttonLabels.Length];
            for (int i = 0; i < buttonLabels.Length; i++)
            {
                int idx = i;
                var b = MakeDialogButton(buttonLabels[i], idx == 0);
                b.Click += (s, e) => { Confirmed = (idx == 0); Close(); };
                buttons[i] = b;
            }
            // B33: Array.Reverse removed - primary (buttonLabels[0]) now renders LEFT.
            Body.Children.Add(MakeButtonRow(buttons));
        }
    }

    /// <summary>
    /// One-liner helpers so every call site goes through ModernDialogBase.
    /// Palette rule (v1.6.5): popups use theme defaults; ShockingPink/NeonGreen reserved for extreme locks.
    /// </summary>
    internal static class ModernPopup
    {
        private static void Show(Window owner, ModernMessageDialog dlg)
        {
            if (owner == null)
                owner = Application.Current?.MainWindow;
            if (owner != null)
                dlg.Owner = owner;
            else
                dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            dlg.ShowDialog();
        }

        /// <summary>Informational popup with a single OK-style button.</summary>
        public static void Info(Window owner, string title, string message, bool success = false)
        {
            Brush accent = null;
            string glyph = "ℹ";
            if (success)
            {
                accent = null;
                glyph = "✓";
            }
            Show(owner, new ModernMessageDialog(title, message,
                new[] { "โอเค เข้าใจแล้ว" }, accent, glyph));
        }

        /// <summary>Error/warning popup (theme default treatment).</summary>
        public static void Error(Window owner, string title, string message)
        {
            Show(owner, new ModernMessageDialog(title, message,
                new[] { "เข้าใจแล้ว" },
                null, "✖"));
        }

        /// <summary>Yes/No confirmation. Returns true only when the primary (yes) action was chosen.</summary>
        public static bool Confirm(Window owner, string title, string message,
                                   string yesLabel, string noLabel)
        {
            var dlg = new ModernMessageDialog(title, message, new[] { yesLabel, noLabel },
                null, "?");
            Show(owner, dlg);
            return dlg.Confirmed;
        }
    }
    // ================================================================
    // LAZ1 - LAZARUS PIT danger-zone confirm dialog.
    // Modal, centered in window; backdrop = semi-transparent scrim
    // (NO real blur). CANCEL / Esc / overlay click close with no action.
    // RUN RESCUE keeps the dialog open (buttons disabled) while the
    // injected sequence runs, then closes. All theme surfaces use
    // SetResourceReference so a live theme switch recolors the open
    // dialog. Red appears ONLY on the warning icon + RUN RESCUE button.
    // ================================================================
    internal sealed class LazarusConfirmDialog : Window
    {
        private readonly Func<bool, Action, Task> _onRunAsync;
        private System.Windows.Threading.DispatcherTimer _ticker;
        private TextBlock _caption;
        private DateTime _stage2At;

        public LazarusConfirmDialog(Window owner, Func<bool, Action, Task> onRunAsync)
        {
            _onRunAsync = onRunAsync;

            // LAZ6 - stage-2 elapsed-time caption: 1s DispatcherTimer (UI thread only).
            // Started when the runner reports stage 2 started, stopped when the run ends.
            _ticker = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _ticker.Tick += (s, e) =>
            {
                if (_caption == null) return;
                var secs = (int)Math.Max(0, (DateTime.Now - _stage2At).TotalSeconds);
                _caption.Text = "Deep Repair running - " + secs + "s elapsed (do not interrupt)";
            };

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Width = 460;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            if (owner != null) Owner = owner;

            // Card: BgMainBrush, radius 16, app shadow (same values as ModernDialogBase).
            var card = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    ShadowDepth = 3,
                    Opacity = 0.15,
                    Direction = 315
                }
            };
            card.SetResourceReference(Border.BackgroundProperty, "BgMainBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

            var stack = new StackPanel { Margin = new Thickness(28, 24, 28, 22) };

            // Warning triangle icon (DangerBrush).
            var triangle = new System.Windows.Shapes.Path
            {
                Width = 40,
                Height = 36,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Data = Geometry.Parse("F1 M13,14 L11,14 11,9 13,9 Z M13,18 L11,18 11,16 13,16 Z M1,21 L23,21 12,2 1,21 Z")
            };
            triangle.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "DangerBrush");
            stack.Children.Add(triangle);

            var title = new TextBlock
            {
                Text = "LAZARUS PIT Rescue",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 6)
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            stack.Children.Add(title);

            var desc = new TextBlock
            {
                Text = "Snapshot current settings, then restore rescue defaults.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                LineHeight = 20,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            desc.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(desc);

            var warn = new TextBlock
            {
                Text = "Warning: Windows Update cache will be moved to a backup folder. Pending updates may need to re-download.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                LineHeight = 16,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 6, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            warn.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(warn);
            stack.Children.Add(MakeBullet("Creates backup snapshot first"));
            stack.Children.Add(MakeBullet("Writes result to pipeline log"));
            // LAZ2 - new rescue step disclosed to the user.
            stack.Children.Add(MakeBullet("Re-enables hard-disabled Windows Update (services + policies)"));

            // LAZ6 - opt-in stage 2. Default UNCHECKED, muted small label; the value is
            // captured on the UI thread inside the RUN RESCUE click handler.
            var deepCheck = new CheckBox
            {
                Content = "Deep Repair (DISM + SFC, 30-60 min)",
                FontSize = 12,
                Cursor = Cursors.Hand,
                Margin = new Thickness(6, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            deepCheck.SetResourceReference(Control.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(deepCheck);

            // Buttons right: CANCEL = outline muted/transparent; RUN RESCUE = filled DangerBrush/white, radius full.
            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            var cancelBtn = MakePillButton("CANCEL", danger: false);
            var runBtn = MakePillButton("RUN RESCUE", danger: true);
            cancelBtn.Click += (s, e) => Close();
            runBtn.Click += async (s, e) =>
            {
                // LAZ6 - the checkbox + toggle states are read HERE, on the UI thread,
                // before any background work starts (LAZ2 thread rule).
                bool deepRepair = deepCheck.IsChecked == true;
                deepCheck.IsEnabled = false;
                cancelBtn.IsEnabled = false;
                runBtn.IsEnabled = false;
                try { if (_onRunAsync != null) await _onRunAsync(deepRepair, StartStage2Ticker); }
                finally { StopStage2Ticker(); Close(); }
            };
            buttons.Children.Add(cancelBtn);
            buttons.Children.Add(runBtn);
            stack.Children.Add(buttons);

            // LAZ6 - caption line: collapsed until stage 2 starts, then ticks every second.
            _caption = new TextBlock
            {
                Text = "",
                FontSize = 12,
                LineHeight = 16,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 10, 0, 0),
                Visibility = Visibility.Collapsed
            };
            _caption.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(_caption);

            card.Child = stack;

            // Backdrop: semi-transparent scrim overlay - NO real blur; click closes, nothing happens.
            var scrim = new Border { Child = card };
            scrim.Background = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0x00, 0x00));
            scrim.MouseLeftButtonDown += (s, e) => Close();

            Content = scrim;

            // Esc closes with no action.
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        /// <summary>LAZ6 - start the 1s elapsed caption (UI thread only, safe to call from anywhere).</summary>
        private void StartStage2Ticker()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(StartStage2Ticker); return; }
            _stage2At = DateTime.Now;
            if (_caption != null)
            {
                _caption.Visibility = Visibility.Visible;
                _caption.Text = "Deep Repair running - 0s elapsed (do not interrupt)";
            }
            try { if (_ticker != null) _ticker.Start(); } catch { }
        }

        /// <summary>LAZ6 - stop the caption ticker (called when the rescue run finishes).</summary>
        private void StopStage2Ticker()
        {
            try { if (_ticker != null) _ticker.Stop(); } catch { }
        }

        private TextBlock MakeBullet(string text)
        {
            var tb = new TextBlock
            {
                Text = "- " + text,
                FontSize = 12.5,
                Margin = new Thickness(6, 2, 0, 2)
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            return tb;
        }

        private Button MakePillButton(string label, bool danger)
        {
            var b = new Button
            {
                Content = label,
                Cursor = Cursors.Hand,
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                Margin = new Thickness(8, 0, 0, 0),
                Padding = new Thickness(18, 8, 18, 8)
            };

            var tpl = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border), "bd");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(999)); // radius full
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Border.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Border.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Border.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Border.PaddingProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;
            b.Template = tpl;

            if (danger)
            {
                b.SetResourceReference(Button.BackgroundProperty, "DangerBrush");
                b.BorderThickness = new Thickness(0);
                b.Foreground = Brushes.White;
            }
            else
            {
                b.Background = Brushes.Transparent;
                b.BorderThickness = new Thickness(1);
                b.SetResourceReference(Button.BorderBrushProperty, "TextMutedBrush");
                b.SetResourceReference(Button.ForegroundProperty, "TextMutedBrush");
            }
            return b;
        }
    }

    internal sealed class LazarusResultDialog : Window
    {
        public LazarusResultDialog(Window owner, bool allPassed, bool deepRepairIncluded)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Width = 420;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            if (owner != null) Owner = owner;
            var card = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    ShadowDepth = 3,
                    Opacity = 0.15,
                    Direction = 315
                }
            };
            card.SetResourceReference(Border.BackgroundProperty, "BgMainBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            var stack = new StackPanel { Margin = new Thickness(28, 24, 28, 22) };
            var info = new System.Windows.Shapes.Path
            {
                Width = 40,
                Height = 40,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Data = Geometry.Parse("F0 M12,12 m-10,0 a10,10 0 1 0 20,0 a10,10 0 1 0 -20,0 M10.5,7 L13.5,7 13.5,9 10.5,9 Z M10.75,10.75 L13.25,10.75 13.25,17 10.75,17 Z")
            };
            info.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "AccentBrush");
            stack.Children.Add(info);
            var title = new TextBlock
            {
                Text = "LAZARUS PIT",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 6)
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            stack.Children.Add(title);
            var body = new TextBlock
            {
                Text = (allPassed
                    ? "All steps completed. A reboot is recommended to apply changes."
                    : "Some steps failed. Check the pipeline log. A reboot may still help.")
                    + (deepRepairIncluded ? " Deep Repair included." : ""),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                LineHeight = 20,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            };
            body.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(body);
            var okBtn = MakeResultOkButton();
            okBtn.HorizontalAlignment = HorizontalAlignment.Center;
            okBtn.Click += (s, e) => Close();
            stack.Children.Add(okBtn);
            card.Child = stack;
            var scrim = new Border { Child = card };
            scrim.Background = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0x00, 0x00));
            Content = scrim;
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }
        private Button MakeResultOkButton()
        {
            var b = new Button
            {
                Content = "OK",
                Cursor = Cursors.Hand,
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                MinWidth = 120,
                Padding = new Thickness(18, 8, 18, 8)
            };
            var tpl = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border), "bd");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(999));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Border.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Border.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Border.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Border.PaddingProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;
            b.Template = tpl;
            b.SetResourceReference(Button.BackgroundProperty, "AccentBrush");
            var onAccent = Application.Current.TryFindResource("OnAccentBrush") as Brush ?? Brushes.White;
            b.Foreground = onAccent;
            return b;
        }
    }
}

