using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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

        private const string UacPolicyKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";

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
                if (!item.IsCmdType)
                {
                    if (IsUacItem(item))
                    {
                        LoadUacState(item, snapshotSeed);
                        continue;
                    }

                    var current = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                    item.IsOn = ComputeIsOn(item, current);
                    snapshotSeed[item.Id] = current;

                    Log($"[LOAD] {item.Id}: registry={current ?? "null"}, IsOn={item.IsOn}, Invert={item.InvertToggleValue}");
                }
            }
            SnapshotManager.TakeIfNotExists(snapshotSeed);
            Log("[LOAD] Registry states read. Snapshot ensured.");
        }

        private void RenderList()
        {
            if (_allItems == null) return;
            var filtered = _allItems.Where(i => i.Category == _cat).ToList();
            foreach (var item in filtered)
                item.IsCompatible = item.SupportedOS.Contains(_os);

            CfgList.ItemsSource = null;
            CfgList.ItemsSource = filtered;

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
            var item = _allItems?.FirstOrDefault(i => i.Id == id);
            if (item == null) return;

            bool turningOn = tb.IsChecked == true;
            
            if (IsUacItem(item))
            {
                _uacPendingState = turningOn;
                _hasUacPending = true;
                Log($">> UAC queued for {(_uacPendingState ? "OFF" : "ON")}. Press APPLY to commit.");
                return;
            }
            
            if (IsActctrItem(item))
            {
                _actctrPendingState = turningOn;
                _hasActctrPending = true;
                Log($">> Security & Maintenance Notification queued for {(_actctrPendingState ? "ON" : "OFF")}. Press APPLY to commit.");
                return;
            }
            
            ApplyToggle(item, turningOn);

            if (MasterSwitchIds.ContainsValue(id))
                ApplyMasterSwitchLock();
        }

        private void ApplyAll_Click(object sender, RoutedEventArgs e)
        {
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

        private static bool ComputeActctrIsOn()
        {
            foreach (var entry in RegistryCatalog.SecurityMaintenance)
            {
                if (entry.Key == "actctr_off") continue;
                var value = RegistryHelper.ReadValue("HKCU", entry.Value.Key, entry.Value.ValueName);
                var written = value as byte[];
                if (written == null) return false;
                if (!written.SequenceEqual(entry.Value.CheckedBlob)) return false;
            }
            return true;
        }

        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var entry = RegistryCatalog.SecurityMaintenance["actctr_off"];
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
            var targets = RegistryCatalog.SecurityMaintenance
                .Where(kv => kv.Key != "actctr_off")
                .Select(kv => kv.Value)
                .ToList();

            var writeOk = true;
            foreach (var target in targets)
            {
                var blob = turnOn ? target.CheckedBlob : target.UncheckedBlob;
                var (ok, msg) = RegistryHelper.WriteValue("HKCU", target.Key, target.ValueName, blob, "BINARY");
                if (!ok)
                {
                    writeOk = false;
                    Log($"FAILED: {target.Id}: {msg}");
                    continue;
                }
                Log($">> OK: {target.Id} = {(turnOn ? "ON" : "OFF")}");
            }

            if (writeOk)
            {
                var notifyKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
                var notifyValue = "DisableNotificationCenter";
                var desiredNotify = turnOn ? 0 : 1;

                if (turnOn)
                {
                    var deleteResult = DeleteRegistryValue("HKCU", notifyKey, notifyValue);
                    if (!deleteResult.Item1)
                    {
                        var writeResult = RegistryHelper.WriteValue("HKCU", notifyKey, notifyValue, desiredNotify, "DWORD");
                        if (writeResult.Item1)
                            Log($">> OK: DisableNotificationCenter removed");
                        else
                            Log($">> WARNING: could not remove DisableNotificationCenter: {writeResult.Item2}");
                    }
                    else
                    {
                        Log($">> OK: DisableNotificationCenter removed");
                    }
                }
                else
                {
                    var (ok, msg) = RegistryHelper.WriteValue("HKCU", notifyKey, notifyValue, desiredNotify, "DWORD");
                    if (ok)
                        Log($">> OK: DisableNotificationCenter = {desiredNotify}");
                    else
                        Log($">> WARNING: could not set DisableNotificationCenter: {msg}");
                }

                UpdateSnapshotValue(item.Id, turnOn ? 1 : 0);
                item.IsOn = turnOn;
            }
            else
            {
                item.IsOn = !turnOn;
            }
        }

        private static System.Tuple<bool, string> DeleteRegistryValue(string hive, string key, string valueName)
        {
            try
            {
                using var baseKey = Microsoft.Win32.Registry.CurrentUser;
                using var subKey = baseKey.OpenSubKey(key, writable: true);
                if (subKey == null)
                    return System.Tuple.Create(true, string.Empty);
                subKey.DeleteValue(valueName, throwOnMissingValue: false);
                return System.Tuple.Create(true, string.Empty);
            }
            catch (Exception ex)
            {
                return System.Tuple.Create(false, ex.Message);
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
            var snap = SnapshotManager.Restore();
            if (snap == null) { Log(">> No snapshot.json found."); return; }

            Log(">> System Default: restoring pre-app snapshot...");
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
                    ApplyActctrToggle(item, notificationsOff);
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
            Log(">> Original Default: restoring Microsoft defaults...");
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
                    ApplyActctrToggle(item, !notificationsEnabled);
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