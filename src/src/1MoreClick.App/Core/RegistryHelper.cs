using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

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
                    case "ExpandString":
                        k.SetValue(valueName, data?.ToString() ?? "", RegistryValueKind.ExpandString);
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

        /// <summary>
        /// Returns true when the given key path exists (B-5 classic-context-menu READ).
        /// Never throws.
        /// </summary>
        public static bool KeyExists(string hive, string key)
        {
            try
            {
                var baseKey = RegistryKey.OpenBaseKey(
                    hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
                    GetPreferredView());
                using var k = baseKey.OpenSubKey(key);
                return k != null;
            }
            catch { return false; }
        }

        /// <summary>
        /// B-5: delete a whole registry key subtree (classic context menu OFF must remove
        /// the entire {86ca1aa0-...}\InprocServer32 key — deleting only its default value
        /// is NOT enough to restore the Win11 menu). Same style as DeleteValue: missing
        /// target = success (idempotent), never throws.
        /// </summary>
        public static (bool ok, string msg) DeleteKeyTree(string hive, string parentKey, string childName)
        {
            try
            {
                var baseKey = RegistryKey.OpenBaseKey(
                    hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
                    GetPreferredView());
                using var parent = baseKey.OpenSubKey(parentKey, writable: true);
                if (parent == null) return (true, "Parent key not found (skip)");
                parent.DeleteSubKeyTree(childName, throwOnMissingSubKey: false);
                return (true, $"OK: Deleted key {parentKey}\\{childName}");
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

        // ── ACL bypass: privilege elevation P/Invoke ─────────────────────────────
        private const int TOKEN_ADJUST_PRIVILEGES = 0x0020;
        private const int TOKEN_QUERY            = 0x0008;
        private const int SE_PRIVILEGE_ENABLED   = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        private struct LuidStruct
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LuidAndAttributes
        {
            public LuidStruct Luid;
            public uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TokenPrivileges
        {
            public int PrivilegeCount;
            public LuidAndAttributes Privileges;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, int DesiredAccess, out IntPtr TokenHandle);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool LookupPrivilegeValue(string lpSystemName, string lpName, out LuidStruct lpLuid);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(
            IntPtr hTokenHandle, bool DisableAllPrivileges, ref TokenPrivileges NewState,
            int BufferLength, IntPtr PreviousState, IntPtr ReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        /// <summary>Enable a Windows privilege (e.g. SeTakeOwnershipPrivilege) for the current process token.</summary>
        private static bool EnablePrivilege(string privilegeName, out string error)
        {
            error = string.Empty;
            IntPtr hToken;
            if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out hToken))
            {
                error = "OpenProcessToken failed (Win32 error " + Marshal.GetLastWin32Error() + ")";
                return false;
            }

            try
            {
                LuidStruct luid;
                if (!LookupPrivilegeValue(null, privilegeName, out luid))
                {
                    error = "LookupPrivilegeValue failed (Win32 error " + Marshal.GetLastWin32Error() + ")";
                    return false;
                }

                var tp = new TokenPrivileges
                {
                    PrivilegeCount = 1,
                    Privileges = new LuidAndAttributes
                    {
                        Luid = luid,
                        Attributes = SE_PRIVILEGE_ENABLED
                    }
                };

                if (!AdjustTokenPrivileges(hToken, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero))
                {
                    error = "AdjustTokenPrivileges failed (Win32 error " + Marshal.GetLastWin32Error() + ")";
                    return false;
                }
                return true;
            }
            finally
            {
                CloseHandle(hToken);
            }
        }

        /// <summary>Writes a value onto an already-opened RegistryKey using the type string.</summary>
        private static void SetValueOnKey(RegistryKey k, string valueName, object data, string valueType)
        {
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
                        k.SetValue(valueName, HexStringToByteArray(hex), RegistryValueKind.Binary);
                    }
                    else
                    {
                        throw new ArgumentException($"Invalid data type for BINARY: {data?.GetType().FullName ?? "null"}");
                    }
                    break;
                default:
                    throw new ArgumentException($"Unknown type: {valueType}");
            }
        }

        /// <summary>
        /// Writes a registry value. If the key is ACL-protected (WaaSMedicSvc / UsoSvc on
        /// Win11 throw UnauthorizedAccessException), enables SeTakeOwnershipPrivilege,
        /// takes ownership of the key, grants Administrators FullControl, then retries.
        /// Never throws — returns (success, message) so the Apply pipeline can continue.
        /// </summary>
        public static (bool ok, string msg) WriteValueWithAclBypass(
            string hive, string key, string valueName, object data, string valueType, bool broadcast = true)
        {
            // 1) Normal write (includes the shell broadcast for explorer settings).
            var (okFirst, msgFirst) = WriteValue(hive, key, valueName, data, valueType, broadcast);
            if (okFirst) return (true, msgFirst);

            try
            {
                // a) Enable SeTakeOwnershipPrivilege for the current process.
                if (!EnablePrivilege("SeTakeOwnershipPrivilege", out var privError))
                {
                    return (false, "ERROR: ACL bypass failed for " + valueName + ": " + privError);
                }

                var hiveValue = hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                var baseKey = RegistryKey.OpenBaseKey(hiveValue, GetPreferredView());

                // b) Open with TakeOwnership right (allowed because the privilege is now enabled).
                using (var takeKey = baseKey.OpenSubKey(key,
                           RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.TakeOwnership))
                {
                    if (takeKey == null)
                    {
                        return (false, "ERROR: ACL bypass failed for " + valueName + ": key not found (" + key + ")");
                    }

                    // c) Get the current security, d) set owner to the current user.
                    var rs = takeKey.GetAccessControl();
                    rs.SetOwner(new NTAccount(WindowsIdentity.GetCurrent().Name));
                    takeKey.SetAccessControl(rs); // e) apply the new owner.
                }

                // f) Reopen with FullControl, add Administrators FullControl ACE, g) apply ACL.
                using (var fullKey = baseKey.OpenSubKey(key,
                           RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.FullControl))
                {
                    if (fullKey == null)
                    {
                        return (false, "ERROR: ACL bypass failed for " + valueName + ": key not reopenable (" + key + ")");
                    }

                    var adminsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
                    var rsFull = fullKey.GetAccessControl();
                    rsFull.AddAccessRule(new RegistryAccessRule(
                        adminsSid,
                        RegistryRights.FullControl,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                        PropagationFlags.None,
                        AccessControlType.Allow));
                    fullKey.SetAccessControl(rsFull); // g) apply the updated DACL.

                    // h) Retry the value write.
                    SetValueOnKey(fullKey, valueName, data, valueType);
                }

                return (true, "OK: " + hive + "\\...\\" + valueName + " = " + data + " (ACL bypass applied)");
            }
            catch (Exception ex)
            {
                return (false, "ERROR: ACL bypass failed for " + valueName + ": " + ex.Message);
            }
        }
    }
}
