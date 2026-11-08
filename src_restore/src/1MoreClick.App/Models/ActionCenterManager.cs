using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace OneMoreClick.Models
{
    public static class ActionCenterManager
    {
        private struct RegistryPathInfo
        {
            public string SubKeyPath;
            public bool IsSpecialLogic; // true = inverted logic (ON=0, OFF=1)

            public RegistryPathInfo(string path, bool isSpecial)
            {
                SubKeyPath = path;
                IsSpecialLogic = isSpecial;
            }
        }

        // 11 items for Windows 10/11
        private static readonly RegistryPathInfo[] ActionCenterPaths = new RegistryPathInfo[]
        {
            new RegistryPathInfo(@"{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}\.check.101", true),  // Windows Troubleshooting (inverted)
            new RegistryPathInfo(@"{E8433B72-5842-4d43-8645-BC2C35960837}\.check.101", false), // Network Firewall
            new RegistryPathInfo(@"{E8433B72-5842-4d43-8645-BC2C35960837}\.check.100", false), // Virus Protection
            new RegistryPathInfo(@"{E8433B72-5842-4d43-8645-BC2C35960837}\.check.104", false), // Internet Security Settings
            new RegistryPathInfo(@"{01979c6a-42fa-414c-b8aa-eee2c8202018}\.check.100", false), // Windows Backup
            new RegistryPathInfo(@"{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}\.check.0",   false), // User Account Control (UAC)
            new RegistryPathInfo(@"{B447B4DB-7780-11E0-ADA3-18A90531A85A}\.check.100", false), // File History
            new RegistryPathInfo(@"{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}\.check.100", false), // Drive Status
            new RegistryPathInfo(@"{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}\.check.800", true),  // Automatic Maintenance (inverted)
            new RegistryPathInfo(@"{AA4C798D-D91B-4B07-A013-787F5803D6FC}\.check.100", false), // Storage Spaces
            new RegistryPathInfo(@"{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}\.check.9001", false) // Work Folders
        };

        public static void ExecuteToggleAction(bool isCheckedAll)
        {
            string basePath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Action Center\Checks";
            bool isWindows7 = (Environment.OSVersion.Version.Major == 6 && Environment.OSVersion.Version.Minor == 1);

            try
            {
                using (RegistryKey baseKey = Registry.LocalMachine.OpenSubKey(basePath, true))
                {
                    if (baseKey == null) return;

                    foreach (var item in ActionCenterPaths)
                    {
                        using (RegistryKey subKey = baseKey.OpenSubKey(item.SubKeyPath, true))
                        {
                            if (subKey != null)
                            {
                                int targetValue;
                                if (item.IsSpecialLogic && !isWindows7)
                                {
                                    targetValue = isCheckedAll ? 0 : 1; // Inverted for Win10/11
                                }
                                else
                                {
                                    targetValue = isCheckedAll ? 1 : 0; // Normal logic
                                }

                                subKey.SetValue("CheckFiles", targetValue, RegistryValueKind.DWord);
                                subKey.SetValue("Enabled", targetValue, RegistryValueKind.DWord);
                            }
                        }
                    }
                }

                RefreshWindowsUI();
            }
            catch (Exception ex)
            {
                throw new Exception($"Action Center error: {ex.Message}");
            }
        }

        public static bool ComputeActctrIsOn()
        {
            // Read from one of the subkeys (e.g., Network Firewall) to determine state
            string basePath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Action Center\Checks";
            bool isWindows7 = (Environment.OSVersion.Version.Major == 6 && Environment.OSVersion.Version.Minor == 1);

            try
            {
                using (RegistryKey baseKey = Registry.LocalMachine.OpenSubKey(basePath, false))
                {
                    if (baseKey == null) return true; // Factory default = ON

                    // Use Network Firewall (index 1) as the reference - normal logic
                    using (RegistryKey subKey = baseKey.OpenSubKey(ActionCenterPaths[1].SubKeyPath, false))
                    {
                        if (subKey != null)
                        {
                            object value = subKey.GetValue("CheckFiles");
                            if (value != null)
                            {
                                int checkFiles = Convert.ToInt32(value);
                                // For normal logic items: 1 = ON, 0 = OFF
                                return checkFiles == 1;
                            }
                        }
                    }
                }
            }
            catch
            {
                // On error, assume ON (factory default)
            }

            return true; // Factory default = ON
        }

        private static void RefreshWindowsUI()
        {
            foreach (var process in Process.GetProcessesByName("explorer"))
            {
                try
                {
                    process.Kill();
                    process.WaitForExit();
                }
                catch { }
            }
        }
    }
}