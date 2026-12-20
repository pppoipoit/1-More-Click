// InstallerLaunchRouter.cs — extension-based host routing for installer launches.
// Pure command construction: NO process launching, NO file I/O, no registry access.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.IO;
using System.Text;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Describes the exact command to launch. This type only holds a command;
    /// it never starts a process and performs no I/O.
    /// </summary>
    public sealed class LaunchSpec
    {
        public string FileName;
        public string Arguments;
        public bool UseShellExecute;
    }

    /// <summary>
    /// Routes installer file extensions to their host executables
    /// (msiexec.exe for .msi/.msp, wusa.exe for .msu, powershell.exe for
    /// .msix/.msixbundle/.appx) and passes .exe/unknown extensions through unchanged.
    /// <para>Build only constructs a command and never launches a process.</para>
    /// </summary>
    public static class InstallerLaunchRouter
    {
        private const string MsiHost = "msiexec.exe";
        private const string MsuHost = "wusa.exe";
        private const string AppxHost = "powershell.exe";
        private const string AppxCmdlet = "Add-AppxPackage";

        /// <summary>
        /// Builds a launch spec for fullPath and silentSwitch.
        /// Only constructs a command; never launches a process or performs I/O.
        /// </summary>
        public static LaunchSpec Build(string fullPath, string silentSwitch)
        {
            var spec = new LaunchSpec { UseShellExecute = false };
            string sw = (silentSwitch ?? string.Empty).Trim();
            string ext = string.IsNullOrEmpty(fullPath)
                ? string.Empty
                : Path.GetExtension(fullPath);

            if (string.Equals(ext, ".msi", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".msp", StringComparison.OrdinalIgnoreCase))
            {
                spec.FileName = MsiHost;
                var args = new StringBuilder();
                bool hasI = sw.IndexOf("/i", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hasI) args.Append("/i ");
                args.Append("\"");
                args.Append(fullPath);
                args.Append("\"");
                if (sw.Length > 0)
                {
                    args.Append(" ");
                    args.Append(sw);
                }
                spec.Arguments = args.ToString();
                return spec;
            }

            if (string.Equals(ext, ".msu", StringComparison.OrdinalIgnoreCase))
            {
                spec.FileName = MsuHost;
                var args = new StringBuilder("\"");
                args.Append(fullPath);
                args.Append("\"");
                string msuSw = sw;
                if (msuSw.StartsWith("(wusa)", StringComparison.OrdinalIgnoreCase))
                    msuSw = msuSw.Substring(6).Trim();
                if (msuSw.Length > 0)
                {
                    args.Append(" ");
                    args.Append(msuSw);
                }
                spec.Arguments = args.ToString();
                return spec;
            }

            if (string.Equals(ext, ".msix", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".msixbundle", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".appx", StringComparison.OrdinalIgnoreCase))
            {
                spec.FileName = AppxHost;
                var cmd = new StringBuilder();
                cmd.Append("-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"");
                cmd.Append(AppxCmdlet);
                cmd.Append(" -Path '");
                cmd.Append(fullPath.Replace("'", "''"));
                cmd.Append("'");
                if (sw.Length > 0
                    && !string.Equals(sw, AppxCmdlet, StringComparison.OrdinalIgnoreCase))
                {
                    cmd.Append(" ");
                    cmd.Append(sw);
                }
                cmd.Append("'\"");
                spec.Arguments = cmd.ToString();
                return spec;
            }

            // .exe and everything else: pass-through, no host substitution.
            spec.FileName = fullPath ?? string.Empty;
            spec.Arguments = sw;
            return spec;
        }
    }
}
