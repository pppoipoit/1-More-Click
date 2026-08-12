using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
            { "defender", "Windows Security" },
        };

        private static readonly Dictionary<string, string> MasterSwitchIds = new()
        {
            { "wu", "wu_master" }
        };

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

        private const string UacPolicyKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
        private const string SecurityMaintenanceChecksBase = @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks";

        private static readonly (string ValueName, int DisabledValue, int DefaultValue)[] UacPolicyValues = new[]
        {
            ("EnableLUA", 0, 1),
            ("ConsentPromptBehaviorAdmin", 0, 5),
            ("PromptOnSecureDesktop", 0, 1),
            ("EnableInstallerDetection", 0, 1),
        };

        public BackgroundCfgTab()
        {
            InitializeComponent();
            _allItems = CfgItemVm.All();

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
        }

        private void RenderList()
        {
            if (_allItems == null) return;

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
            else
            {
                displayItems = _allItems.Where(i => i.Category == _cat).ToList();
            }

            foreach (var item in displayItems)
            {
                if (item.IsMergedRow) continue; // IsCompatible already computed from children
                item.IsCompatible = item.SupportedOS?.Contains(_os) ?? true;
            }

            CfgList.ItemsSource = null;
            CfgList.ItemsSource = displayItems;

            CatHeader.Text = CatLabels.ContainsKey(_cat) ? CatLabels[_cat] : _cat;
            OsHint.Text = $"{_os.ToUpper()} — grayed items not supported on this OS";

            ApplyMasterSwitchLock();
        }

        private void Os_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb) { _os = rb.Tag?.ToString() ?? "win11"; RenderList(); }
        }

        private void Cat_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb) { _cat = rb.Tag?.ToString() ?? "explorer"; RenderList(); }
        }

        private void ApplyMasterSwitchLock()
        {
            if (!MasterSwitchIds.TryGetValue(_cat, out var masterId)) return;

            var master = _allItems.FirstOrDefault(i => i.Id == masterId);
            if (master == null) return;

            bool masterOn = master.IsOn;
            foreach (var item in _allItems.Where(i => i.Category == _cat && i.Id != masterId))
            {
                item.IsCompatible = masterOn && item.SupportedOS.Contains(_os);
            }

            CfgList.ItemsSource = null;
            CfgList.ItemsSource = _allItems.Where(i => i.Category == _cat).ToList();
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
            _systemPendingStates[item.Id] = turningOn;
            _hasSystemPending = true;
            Log($">> {item.Label} queued for {(turningOn ? "ON" : "OFF")}. Press APPLY to commit.");

            // Track uac/actctr in their dedicated pending fields too, so ApplyAll_Click
            // routes them through ApplyUacToggle / ApplyActctrToggle specifically
            // (they are skipped by the generic ApplyToggle loop).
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
                
                // Apply OFF items first, then ON items.
                // uac_off / actctr_off are excluded here — they were already applied
                // by ApplyUacToggle / ApplyActctrToggle above; the generic ApplyToggle
                // loop must not run them a second time.
                var pendingOff = _systemPendingStates
                    .Where(kv => !kv.Value)
                    .Select(kv => _allItems.FirstOrDefault(i => i.Id == kv.Key))
                    .Where(i => i != null && !IsUacItem(i) && !IsActctrItem(i))
                    .ToList();
                    
                var pendingOn = _systemPendingStates
                    .Where(kv => kv.Value)
                    .Select(kv => _allItems.FirstOrDefault(i => i.Id == kv.Key))
                    .Where(i => i != null && !IsUacItem(i) && !IsActctrItem(i))
                    .ToList();

                foreach (var item in pendingOff)
                {
                    Log($"[APPLY] Pending OFF: {item.Label}");
                    ApplyToggle(item, false);
                }

                foreach (var item in pendingOn)
                {
                    Log($"[APPLY] Pending ON: {item.Label}");
                    ApplyToggle(item, true);
                }

                // Clear all pending states
                _systemPendingStates.Clear();
                _hasSystemPending = false;
                foreach (var item in _allItems)
                {
                    item.IsPending = false;
                    item.PendingState = false;
                }
                
                Log(">> Pending changes applied.");
            }
            
            var toApply = _allItems
                .Where(i => i.IsCompatible && i.IsOn && !IsUacItem(i) && !IsActctrItem(i))
                .ToList();
                
            if (toApply.Count == 0)
            {
                Log(">> Nothing is toggled ON. Nothing to re-apply.");
                return;
            }
            Log($">> Re-applying {toApply.Count} ON items across ALL categories...");
            foreach (var item in toApply)
                ApplyToggle(item, true);
            Log(">> Batch done.");

            RenderList();  // Refresh UI to clear pending markers and reflect updated states
        }

        private static object GetValueToApply(CfgItemVm item, bool turnOn)
        {
            if (item.InvertToggleValue)
                return turnOn ? item.CfgValue : item.DefaultValue;
            return turnOn ? item.CfgValue : item.DefaultValue;
        }

        private static bool ComputeIsOn(CfgItemVm item, object currentValue)
        {
            if (currentValue == null) return false;
            var target = item.InvertToggleValue ? item.CfgValue : item.DefaultValue;
            return currentValue.ToString() == target?.ToString();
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

        private void UpdateSnapshotValue(string id, object value)
        {
            try
            {
                var snapshot = SnapshotManager.Restore() ?? new Dictionary<string, object>();
                snapshot[id] = value;
                SnapshotManager.Save(snapshot);
                Log($">> Snapshot updated: {id} = {value}");
            }
            catch (Exception ex)
            {
                Log($">> Warning: Could not update snapshot: {ex.Message}");
            }
        }

        private void ApplyToggle(CfgItemVm item, bool turnOn)
        {
            Log($"{(turnOn ? "[ON] " : "[OFF]")} {item.Label}");

            if (item.IsCmdType)
            {
                var cmd = turnOn ? item.Command : item.ReverseCmd;
                if (string.IsNullOrEmpty(cmd))
                {
                    Log("  (no reverse command defined — skipped)");
                    item.IsOn = !turnOn;
                    return;
                }
                var (ok, msg) = ProcessHelper.RunCommand(cmd);
                Log((ok ? ">> " : ">> ") + msg);

                if (!ok && IsDefenderCommand(item))
                {
                    ShowTamperProtectionDialog(item.Label);
                    item.IsOn = !turnOn;
                    return;
                }

                item.IsOn = ok ? turnOn : !turnOn;
            }
            else if (item.ValueType == "BINARY" && item.Key != null && item.Key.Contains("Security and Maintenance"))
            {
                ApplySecurityMaintenanceToggle(item, turnOn);
                return;
            }
            else
            {
                var valueToWrite = GetValueToApply(item, turnOn);
                var (ok, msg) = RegistryHelper.WriteValue(
                    item.Hive, item.Key, item.ValueName, valueToWrite, item.ValueType);

                if (ok)
                {
                    var verify = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                    if (verify?.ToString() != valueToWrite?.ToString())
                    {
                        ok = false;
                        msg = $"WARNING: Write reported success but registry still shows '{verify}' instead of '{valueToWrite}'.";
                    }
                }

                if (!ok)
                {
                    Log($"FAILED: {msg}");

                    if (msg.Contains("Access denied") || msg.Contains("UnauthorizedAccess"))
                    {
                        MessageBox.Show(
                            $"Cannot modify registry key:\n{item.Key}\n\n" +
                            "This setting requires Administrator privileges.\n\n" +
                            "Please close this app and restart it by right-clicking -> 'Run as Administrator'.",
                            "Access Denied - Administrator Rights Required",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                }
                else
                {
                    Log($">> {msg}");
                    UpdateSnapshotValue(item.Id, valueToWrite);
                }

                item.IsOn = ok ? turnOn : !turnOn;
            }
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
                    UpdateSnapshotValue(item.Id, turnOn ? 1 : 0);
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
                    UpdateSnapshotValue(item.Id, turnOn ? 1 : 0);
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
            Log(turnOn
                ? ">> UAC set to Never notify / disabled."
                : ">> UAC restored to Microsoft default notification level.");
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

            var snap = SnapshotManager.Restore();
            if (snap == null) { Log(">> No snapshot.json found."); return; }

            Log(">> System Default: restoring pre-app snapshot...");
            
            // Clear any pending system states since we're applying directly
            _systemPendingStates.Clear();
            _hasSystemPending = false;
            foreach (var item in _allItems)
            {
                item.IsPending = false;
                item.PendingState = false;
            }
            
            foreach (var kv in snap)
            {
                var item = _allItems.FirstOrDefault(i => i.Id == kv.Key);
                if (item == null || item.IsCmdType || kv.Value == null) continue;

                if (IsUacItem(item))
                {
                    RestoreUacFromSnapshot(item, snap);
                    continue;
                }

                if (IsActctrItem(item))
                {
                    bool notificationsOff = Convert.ToInt32(kv.Value) == 0;
                    ApplyActctrToggle(item, !notificationsOff);
                    continue;
                }

                RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, kv.Value, item.ValueType);
                item.IsOn = ComputeIsOn(item, kv.Value);
            }
            _hasUacPending = false;
            RenderList();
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

            Log(">> Original Default: restoring Microsoft defaults...");
            
            // Clear any pending system states since we're applying directly
            _systemPendingStates.Clear();
            _hasSystemPending = false;
            foreach (var item in _allItems)
            {
                item.IsPending = false;
                item.PendingState = false;
            }
            
            foreach (var item in _allItems.Where(i => !i.IsCmdType && i.DefaultValue != null))
            {
                if (IsUacItem(item))
                {
                    ApplyUacToggle(item, true, showRestartMessage: false);
                    continue;
                }

                if (IsActctrItem(item))
                {
                    bool notificationsEnabled = Convert.ToInt32(item.DefaultValue) == 1;
                    ApplyActctrToggle(item, notificationsEnabled);
                    continue;
                }

                RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, item.DefaultValue, item.ValueType);
                item.IsOn = false;
            }
            _hasUacPending = false;
            RenderList();
            Log(">> Original Default done. All settings reset to Microsoft defaults.");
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
                var data = _allItems
                    .Where(i => !i.IsCmdType)
                    .Select(i => new
                    {
                        i.Id,
                        i.Category,
                        IsOn = i.IsOn,
                        Value = i.IsOn ? i.CfgValue : i.DefaultValue
                    })
                    .ToList();

                var json = Newtonsoft.Json.JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.Indented);

                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = "1MoreClick_ToggleConfig.json",
                    Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                    Title = "Export Toggle Configuration"
                };

                if (dlg.ShowDialog() != true) return;

                File.WriteAllText(dlg.FileName, json);
                Log($">> Exported {data.Count} configurations to:\n    {dlg.FileName}");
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

                int count = 0;
                foreach (var dict in data)
                {
                    if (!dict.TryGetValue("Id", out var idObj)) continue;
                    var id = idObj.ToString();
                    var item = _allItems.FirstOrDefault(i => i.Id == id);
                    if (item == null || item.IsCmdType) continue;

                    bool isOn = dict.TryGetValue("IsOn", out var isOnObj) && isOnObj is bool b && b;
                    if (isOn && dict.TryGetValue("Value", out var valObj))
                    {
                        RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, valObj, item.ValueType);
                        item.IsOn = true;
                    }
                    else
                    {
                        if (item.DefaultValue != null)
                            RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, item.DefaultValue, item.ValueType);
                        item.IsOn = false;
                    }
                    count++;
                }

                _hasUacPending = false;
                RenderList();
                Log($">> Imported {count} configurations from:\n    {dlg.FileName}");
            }
            catch (Exception ex)
            {
                Log($">> Import failed: {ex.Message}");
            }
        }

        private void Log(string text)
        {
            var ts = DateTime.Now.ToString("HH:mm:ss");
            LogText.Text += $"\n[{ts}] {text}";
            LogScroll.ScrollToBottom();
        }

    }
}