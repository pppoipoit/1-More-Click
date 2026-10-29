using System;
using System.Diagnostics;
using System.IO;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Launches installers with elevated (Administrator) rights.
    /// Security policy (PM): every launch MUST use Verb = "runas".
    /// .msi cannot take Verb directly -> launched through msiexec.exe /i.
    /// </summary>
    public static class ProcessLauncher
    {
        public static Process LaunchElevated(string installerPath)
        {
            if (string.IsNullOrWhiteSpace(installerPath))
                throw new ArgumentNullException(nameof(installerPath));

            if (!File.Exists(installerPath))
                throw new FileNotFoundException("Installer not found", installerPath);

            ProcessStartInfo psi;
            var ext = Path.GetExtension(installerPath).ToLowerInvariant();

            if (ext == ".msi")
            {
                // .msi does not accept Verb="runas" on itself; wrap in msiexec.
                psi = new ProcessStartInfo("msiexec.exe", $"/i \"{installerPath}\"")
                {
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = false
                };
            }
            else
            {
                psi = new ProcessStartInfo(installerPath)
                {
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = false
                };
            }

            return Process.Start(psi);
        }
    }
}