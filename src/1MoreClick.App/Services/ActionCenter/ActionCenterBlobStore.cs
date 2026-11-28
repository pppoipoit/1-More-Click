using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using Newtonsoft.Json;
using OneMoreClick.Core;

namespace OneMoreClick.Services.ActionCenter
{
    /// <summary>
    /// Handles per-check binary blobs under Action Center / Security and Maintenance Checks.
    /// Manages backup, restore, and safe registry writes for individual notification items.
    /// </summary>
    public static class ActionCenterBlobStore
    {
        public static void WriteBlobs(bool turnOn, Action<string> log, List<string> failures)
        {
            string root = ActionCenterOsRouter.ChecksRoot;
            var subkeys = GetTargetSubkeys(root);

            if (!turnOn)
            {
                // OFF = Silence notifications: Backup current blobs first, then write DPAPI/unchecked DisableBlob
                BackupCurrentBlobs(root, subkeys, log);
                byte[] disableBlob = ActionCenterConstants.GetDisableBlob();

                foreach (var sub in subkeys)
                {
                    string fullKey = root + @"\" + sub;
                    var (ok, msg) = RegistryHelper.WriteValue(
                        "HKCU", fullKey, ActionCenterConstants.CheckSettingValueName,
                        disableBlob, "BINARY", broadcast: false);

                    if (!ok)
                    {
                        failures.Add($"Checks\\{sub}: {msg}");
                        log?.Invoke($"[ACTCTR-BLOB] FAILED to write {sub}: {msg}");
                    }
                }
                log?.Invoke($"[ACTCTR-BLOB] Wrote disable blob ({disableBlob.Length} bytes) to {subkeys.Count} checks in {root}");
            }
            else
            {
                // ON = Enable notifications: Restore backed up blobs or restore default
                var backup = LoadBackup();

                foreach (var sub in subkeys)
                {
                    string fullKey = root + @"\" + sub;
                    if (backup != null && backup.TryGetValue(sub, out string hex))
                    {
                        byte[] restoredBlob = RegistryHelper.HexStringToByteArray(hex);
                        var (ok, msg) = RegistryHelper.WriteValue(
                            "HKCU", fullKey, ActionCenterConstants.CheckSettingValueName,
                            restoredBlob, "BINARY", broadcast: false);

                        if (!ok) failures.Add($"Checks\\{sub} (restore): {msg}");
                    }
                    else
                    {
                        // No backup for this subkey: write default checked blob or delete CheckSetting
                        var (ok, msg) = RegistryHelper.WriteValue(
                            "HKCU", fullKey, ActionCenterConstants.CheckSettingValueName,
                            ActionCenterConstants.DefaultCheckedBlob, "BINARY", broadcast: false);

                        if (!ok) failures.Add($"Checks\\{sub} (default): {msg}");
                    }
                }
                log?.Invoke($"[ACTCTR-BLOB] Restored {subkeys.Count} checks in {root} (backup entries: {backup?.Count ?? 0})");
            }
        }

        private static List<string> GetTargetSubkeys(string root)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Include standard known GUIDs from spec
            foreach (var standard in ActionCenterConstants.StandardCheckSubkeys)
            {
                result.Add(standard);
            }

            // 2. Discover any existing machine-specific subkeys
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView);
                using var rootKey = baseKey.OpenSubKey(root, writable: false);
                if (rootKey != null)
                {
                    foreach (var name in rootKey.GetSubKeyNames())
                    {
                        result.Add(name);
                    }
                }
            }
            catch { }

            return result.ToList();
        }

        private static void BackupCurrentBlobs(string root, List<string> subkeys, Action<string> log)
        {
            try
            {
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (var sub in subkeys)
                {
                    string fullKey = root + @"\" + sub;
                    var raw = RegistryHelper.ReadValue("HKCU", fullKey, ActionCenterConstants.CheckSettingValueName);
                    if (raw is byte[] bytes && bytes.Length > 0)
                    {
                        // Only backup if currently checked (not already disabled/DPAPI-unchecked)
                        if (!bytes.SequenceEqual(ActionCenterConstants.DisableBlob) && DpapiHelper.IsCheckedState(bytes))
                        {
                            dict[sub] = BitConverter.ToString(bytes).Replace("-", " ");
                        }
                    }
                }

                if (dict.Count > 0)
                {
                    Directory.CreateDirectory(ActionCenterConstants.BackupDir);
                    string json = JsonConvert.SerializeObject(dict, Formatting.Indented);
                    File.WriteAllText(ActionCenterConstants.BackupFile, json);
                    log?.Invoke($"[ACTCTR-BLOB] Backed up {dict.Count} original check blobs to {ActionCenterConstants.BackupFile}");
                }
            }
            catch (Exception ex)
            {
                log?.Invoke($"[ACTCTR-BLOB] Backup warning: {ex.Message}");
            }
        }

        private static Dictionary<string, string> LoadBackup()
        {
            try
            {
                if (File.Exists(ActionCenterConstants.BackupFile))
                {
                    string json = File.ReadAllText(ActionCenterConstants.BackupFile);
                    return JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                }
            }
            catch { }
            return null;
        }
    }
}
