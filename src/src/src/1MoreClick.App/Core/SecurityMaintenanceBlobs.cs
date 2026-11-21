using System;
using System.Collections.Generic;
using System.Linq;
using OneMoreClick.Models;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Helper to write Security &amp; Maintenance CheckSetting binary blobs
    /// to HKCU without killing Explorer processes.
    /// <para>All writes go through <see cref="RegistryHelper.WriteValue"/> with
    /// <c>broadcast: false</c> so no Explorer restart/notification is triggered.</para>
    /// <para>Every write is verified by read-back; mismatches are reported as failures.</para>
    /// </summary>
    public static class SecurityMaintenanceBlobs
    {
        /// <summary>
        /// Writes all 11 Security &amp; Maintenance CheckSetting blobs for the given state.
        /// Skips the master "actctr_off" entry (not a sub-item) and grayed entries
        /// (<c>maint_windowsupdate</c>).
        /// </summary>
        /// <param name="turnOn">true = write CheckedBlob (ON/checked),
        /// false = write UncheckedBlob (OFF/unchecked).</param>
        /// <param name="broadcast">Whether to send shell change notification.
        /// Keep <c>false</c> to avoid killing/restarting Explorer.</param>
        /// <returns>(ok, failures) — ok is true only if all blobs written and verified.</returns>
        public static (bool ok, List<string> failures) WriteAllBlobs(bool turnOn, bool broadcast = false)
        {
            var failures = new List<string>();
            bool allOk = true;

            foreach (var kvp in RegistryCatalog.SecurityMaintenance)
            {
                string entryId = kvp.Key;
                if (entryId == "actctr_off")
                    continue; // master toggle, not a sub-item
                if (entryId == "maint_windowsupdate")
                    continue; // grayed in dialog, skip

                var entry = kvp.Value;
                byte[] blob = turnOn ? entry.CheckedBlob : entry.UncheckedBlob;

                var (ok, msg, verified) = WriteBlob(entry.Key, entry.ValueName, blob, broadcast);
                if (!ok || !verified)
                {
                    allOk = false;
                    failures.Add($"GRP3 blob {entryId} ({entry.Label}): {msg}");
                }
            }

            return (allOk, failures);
        }

        /// <summary>
        /// Writes a single CheckSetting binary blob and verifies by read-back.
        /// </summary>
        /// <param name="key">Registry key path under HKCU (e.g.
        /// <c>Software\...\Security and Maintenance\Checks\{GUID}.check.N</c>).</param>
        /// <param name="valueName">Value name (typically "CheckSetting").</param>
        /// <param name="blob">Exact binary bytes to write.</param>
        /// <param name="broadcast">Whether to send shell change notification.
        /// Keep <c>false</c> to avoid killing/restarting Explorer.</param>
        /// <returns>(ok, msg, verified) — verified is true only if read-back matches.</returns>
        public static (bool ok, string msg, bool verified) WriteBlob(
            string key, string valueName, byte[] blob, bool broadcast = false)
        {
            if (blob == null)
                return (false, "blob is null", false);

            var (ok, msg) = RegistryHelper.WriteValue("HKCU", key, valueName, blob, "BINARY", broadcast);
            if (!ok)
                return (false, msg, false);

            var verify = RegistryHelper.ReadValue("HKCU", key, valueName);
            byte[] vbytes = verify as byte[];
            bool verified = vbytes != null && vbytes.SequenceEqual(blob);

            if (!verified)
                return (false, $"verify mismatch (got {vbytes?.Length ?? 0} bytes, expected {blob.Length})", false);

            return (true, msg, true);
        }

        /// <summary>
        /// Computes whether all 11 Security &amp; Maintenance check items are ON (checked).
        /// Reads CheckSetting blobs from HKCU and classifies each as ON or OFF.
        /// <para>Missing value = factory default = ON (checked).</para>
        /// <para>If current bytes match <see cref="SecurityMaintenanceEntry.CheckedBlob"/>,
        /// the item is ON; otherwise it is treated as OFF.</para>
        /// </summary>
        /// <returns>true if all 11 items are ON; false if any is OFF or unknown.</returns>
        public static bool ComputeIsOn()
        {
            try
            {
                foreach (var kvp in RegistryCatalog.SecurityMaintenance)
                {
                    string entryId = kvp.Key;
                    if (entryId == "actctr_off")
                        continue;
                    if (entryId == "maint_windowsupdate")
                        continue;

                    var entry = kvp.Value;
                    var raw = RegistryHelper.ReadValue("HKCU", entry.Key, entry.ValueName);
                    byte[] current = raw as byte[];

                    // Missing value = factory default = ON (checked)
                    if (current == null)
                        continue;

                    // Current matches CheckedBlob → ON; anything else → OFF
                    if (!current.SequenceEqual(entry.CheckedBlob))
                        return false;
                }

                return true; // All 11 are ON
            }
            catch
            {
                return true; // Fail-safe: factory default = ON
            }
        }
    }
}