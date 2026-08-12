using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace OneMoreClick.Core
{
    public static class RegistryHelper
    {
        private static RegistryKey GetHive(string hive) =>
            hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;

        /// <summary>
        /// Determines the appropriate RegistryView.
        /// On 64-bit Windows, use Registry64 to avoid WOW6432 redirection.
        /// </summary>
        private static RegistryView GetPreferredView()
        {
            return Environment.Is64BitOperatingSystem
                ? RegistryView.Registry64
                : RegistryView.Default;
        }

        public static RegistryView PreferredView => GetPreferredView();

        /// <summary>Read registry value - returns null if key/value not found.</summary>
        public static object ReadValue(string hive, string key, string valueName)
        {
            try
            {
                // Use RegistryKey.OpenBaseKey to explicitly specify RegistryView.
                // This prevents WOW6432 redirection issues on 64-bit Windows,
                // which was causing EnableLUA (UAC) to be read incorrectly.
                var baseKey = RegistryKey.OpenBaseKey(
                    hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
                    GetPreferredView());
                using var k = baseKey.OpenSubKey(key);
                var val = k?.GetValue(valueName);
                Debug.WriteLine($"[RegistryHelper.ReadValue] {hive}\\{key}\\{valueName} = {val ?? "null"} (view={GetPreferredView()})");
                return val;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[RegistryHelper.ReadValue] ERROR reading {hive}\\{key}\\{valueName}: {ex.Message}");
                return null;
            }
        }

        /// <summary>Write registry value - returns true on success with optional shell broadcast.</summary>
        public static (bool ok, string msg) WriteValue(
            string hive, string key, string valueName, object data, string valueType, bool broadcast = true)
        {
            try
            {
                // Use OpenBaseKey with explicit RegistryView for consistency
                var baseKey = RegistryKey.OpenBaseKey(
                    hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
                    GetPreferredView());
                using var k = baseKey.CreateSubKey(key, writable: true);
                if (k == null) return (false, "Cannot open/create key");

                switch (valueType)
                {
                    case "DWORD":
                        k.SetValue(valueName, Convert.ToInt32(data), RegistryValueKind.DWord);
                        break;
                    case "STRING":
                        k.SetValue(valueName, data?.ToString() ?? "", RegistryValueKind.String);
                        break;
                    case "BINARY":
                        if (data is byte[] bytes)
                        {
                            k.SetValue(valueName, bytes, RegistryValueKind.Binary);
                        }
                        else if (data is string hex)
                        {
                            bytes = HexStringToByteArray(hex);
                            k.SetValue(valueName, bytes, RegistryValueKind.Binary);
                        }
                        else
                        {
                            return (false, $"Invalid data type for BINARY: {data?.GetType().FullName ?? "null"}");
                        }
                        break;
                    default:
                        return (false, $"Unknown type: {valueType}");
                }

                // Refresh Windows shell if this is a HKCU Explorer setting
                if (broadcast && valueName is "Hidden" or "HideFileExt" or "ShowSuperHidden" or "PreviewPane")
                {
                    SHChangeNotify(0x8000000, 0x1000, IntPtr.Zero, IntPtr.Zero);
                }

                return (true, $"OK: {hive}\\...\\{valueName} = {data}");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "ERROR: Access denied — run as Administrator.");
            }
            catch (Exception ex)
            {
                return (false, $"ERROR: {ex.Message}");
            }
        }

        /// <summary>Delete registry value.</summary>
        public static (bool ok, string msg) DeleteValue(string hive, string key, string valueName)
        {
            try
            {
                var baseKey = RegistryKey.OpenBaseKey(
                    hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
                    GetPreferredView());
                using var k = baseKey.OpenSubKey(key, writable: true);
                if (k == null) return (true, "Key not found (skip)");
                k.DeleteValue(valueName, throwOnMissingValue: false);
                return (true, $"OK: Deleted {valueName}");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        // Win32: broadcast shell refresh
        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private const uint SHCNE_ASSOCCHANGED = 0x8000000;
        private const uint SHCNF_IDLIST = 0x1000;

        public static byte[] HexStringToByteArray(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
                return Array.Empty<byte>();

            hex = hex.Replace(" ", "").Replace("-", "");
            if (hex.Length % 2 != 0)
                throw new ArgumentException("Invalid hex length", nameof(hex));

            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }
    }
}
