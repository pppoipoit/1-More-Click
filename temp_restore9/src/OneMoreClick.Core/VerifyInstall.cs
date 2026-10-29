 
using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace OneMoreClick.Core
{
    public static class VerifyInstall
    {
        public static bool Verify(Models.UtilityItem item, DirectoryInfo[] beforeSnapshot)
        {
            if (!string.IsNullOrWhiteSpace(item.ExpectedName) && ExistsInUninstallRegistry(item.ExpectedName))
                return true;

            if (!string.IsNullOrWhiteSpace(item.ExpectedInstallPath) &&
                (Directory.Exists(item.ExpectedInstallPath) || File.Exists(item.ExpectedInstallPath)))
                return true;

            if (beforeSnapshot != null && DirExistsNow(beforeSnapshot))
                return true;

            return false;
        }

        private static bool DirExistsNow(DirectoryInfo[] before)
        {
            var roots = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                var after = new DirectoryInfo(root).GetDirectories();
                if (after.Any(d => !before.Any(b => b.Name == d.Name)))
                    return true;
            }
            return false;
        }

        private static bool ExistsInUninstallRegistry(string expectedName)
        {
            var needle = expectedName.ToLowerInvariant();
            foreach (var sub in new[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
                @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            })
            {
                using var key = Registry.LocalMachine.OpenSubKey(sub);
                if (key == null) continue;
                foreach (var name in key.GetSubKeyNames())
                {
                    using var sk = key.OpenSubKey(name);
                    var disp = sk?.GetValue("DisplayName")?.ToString();
                    if (disp != null && disp.ToLowerInvariant().Contains(needle))
                        return true;
                }
            }
            return false;
        }
    }
}
