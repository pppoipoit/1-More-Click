using System;
using System.Collections.Generic;

namespace OneMoreClick.Models
{
    /// <summary>
    /// Exact CheckSetting binary blobs from owner exports (checks_ON.reg / checks_OFF.reg).
    /// ON = #ACBlob plaintext (36 B normal, 163 B UAC) = checked state.
    /// OFF = DPAPI-encrypted blob (262 B normal, 390 B UAC) = unchecked state.
    ///
    /// Exactly 11 distinct subkeys per CHANGELOG b94 / verify_rev6.ps1:
    ///   actctr_off, sec_internet, sec_virus, sec_uac, maint_backup, maint_auto,
    ///   maint_drive, maint_trouble, maint_filehistory, maint_storage, maint_workfolders
    ///
    /// sec_firewall ({E8433B72...}.check.102) and maint_windowsupdate (GRAYED)
    /// are NOT part of the 11-subkey blob store.
    /// </summary>
    public static class SecurityMaintenanceBlobs
    {
        // The 11 distinct subkey IDs matching RegistryCatalog.SecurityMaintenance keys
        // and the verify_rev6.ps1 subkey list.
        private static readonly string[] _subkeyIds = new[]
        {
            "actctr_off",
            "sec_internet",
            "sec_virus",
            "sec_uac",
            "maint_backup",
            "maint_auto",
            "maint_drive",
            "maint_trouble",
            "maint_filehistory",
            "maint_storage",
            "maint_workfolders"
        };

        /// <summary>Checked (#ACBlob) blobs keyed by subkey ID.</summary>
        public static readonly Dictionary<string, byte[]> CheckedBlobs = new();

        /// <summary>Unchecked (DPAPI) blobs keyed by subkey ID.</summary>
        public static readonly Dictionary<string, byte[]> UncheckedBlobs = new();

        static SecurityMaintenanceBlobs()
        {
            // Populate from RegistryCatalog.SecurityMaintenance (exact owner-provided bytes).
            foreach (var id in _subkeyIds)
            {
                if (RegistryCatalog.SecurityMaintenance.TryGetValue(id, out var entry))
                {
                    CheckedBlobs[id] = (byte[])entry.CheckedBlob.Clone();
                    UncheckedBlobs[id] = (byte[])entry.UncheckedBlob.Clone();
                }
            }
        }

        /// <summary>
        /// Gets the checked (#ACBlob) blob for a subkey ID.
        /// </summary>
        public static byte[] GetCheckedBlob(string subkeyId)
        {
            if (CheckedBlobs.TryGetValue(subkeyId, out var blob))
                return (byte[])blob.Clone();
            return Array.Empty<byte>();
        }

        /// <summary>
        /// Gets the unchecked (DPAPI) blob for a subkey ID.
        /// </summary>
        public static byte[] GetUncheckedBlob(string subkeyId)
        {
            if (UncheckedBlobs.TryGetValue(subkeyId, out var blob))
                return (byte[])blob.Clone();
            return Array.Empty<byte>();
        }

        /// <summary>
        /// Determines if a CheckSetting blob indicates the ON (checked) state.
        /// </summary>
        /// <param name="blob">The blob bytes from the registry CheckSetting value</param>
        /// <returns>true if absent/#ACBlob (checked/ON), false if DPAPI/16-byte dummy (unchecked/OFF)</returns>
        public static bool IsCheckedState(byte[] blob)
        {
            if (blob == null || blob.Length == 0) return true; // absent = checked (factory = ON)

            // #ACBlob prefix: 23 00 41 00 43 00 42 00 6C ...
            if (blob.Length >= 8 &&
                blob[0] == 0x23 && blob[1] == 0x00 && blob[2] == 0x41 && blob[3] == 0x00 &&
                blob[4] == 0x43 && blob[5] == 0x00 && blob[6] == 0x42 && blob[7] == 0x00)
            {
                return true; // #ACBlob = checked/ON
            }

            // DPAPI prefix: 01 00 00 00 D0 8C 9D DF ...
            if (blob.Length >= 8 &&
                blob[0] == 0x01 && blob[1] == 0x00 && blob[2] == 0x00 && blob[3] == 0x00 &&
                blob[4] == 0xD0 && blob[5] == 0x8C && blob[6] == 0x9D && blob[7] == 0xDF)
            {
                return false; // DPAPI = unchecked/OFF
            }

            // Legacy dummy 16-byte = unchecked
            if (blob.Length == 16) return false;

            // Unknown = default to checked (ON / factory state)
            return true;
        }

        /// <summary>Gets all 11 distinct subkey IDs.</summary>
        public static IEnumerable<string> GetAllSubkeyIds() => _subkeyIds;

        /// <summary>Gets the registry key path for a subkey ID from RegistryCatalog.</summary>
        public static string GetRegistryKeyPath(string subkeyId)
        {
            if (RegistryCatalog.SecurityMaintenance.TryGetValue(subkeyId, out var entry))
                return entry.Key;
            return null;
        }

        /// <summary>Gets the value name for a subkey ID (always "CheckSetting").</summary>
        public static string GetValueName(string subkeyId) => "CheckSetting";
    }
}