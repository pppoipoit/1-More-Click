using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Views
{
    public partial class BackgroundCfgTab : UserControl
    {
        private List<string> GetDevDriveVolumes()
        {
            var volumes = new List<string>();
            try
            {
                var (ok, output) = ProcessHelper.RunCommand("fsutil devdrv query");
                Log($"[DEVDRIVE] fsutil devdrv query -> {(ok ? "OK" : "FAILED")}");
                if (!ok || string.IsNullOrEmpty(output)) return volumes;

                foreach (var rawLine in output.Split('\n'))
                {
                    var line = rawLine.Trim();
                    // Volume lines look like "D:\" possibly followed by descriptive text.
                    var m = System.Text.RegularExpressions.Regex.Match(line, @"^([A-Za-z]):\\");
                    if (m.Success)
                    {
                        volumes.Add(m.Groups[1].Value.ToUpperInvariant() + ":");
                        Log($"[DEVDRIVE] found Dev Drive volume {m.Groups[1].Value.ToUpperInvariant()}:");
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"[DEVDRIVE] query threw: {ex.Message}");
            }
            return volumes;
        }

        /// <summary>Applies Dev Drive Protection per volume:
        /// ON  → `fsutil devdrv setFsFilterPolicy &lt;vol&gt; default`    (AV filters attached),
        /// OFF → `fsutil devdrv setFsFilterPolicy &lt;vol&gt; detachable` (performance mode).
        /// A denied/unsupported write is reported BLOCKED truthfully.</summary>
        private bool ApplyDevDriveProtection(bool protectOn)
        {
            string policyArg = protectOn ? "default" : "detachable";
            var drives = GetDevDriveVolumes();
            if (drives.Count == 0)
            {
                Log("BLOCKED: sec_devdrive: no Dev Drive volumes found on this system (fsutil devdrv query). Protection state unchanged.");
                return false;
            }

            bool anyOk = false;
            foreach (var vol in drives)
            {
                try
                {
                    Log($"[DEVDRIVE] setFsFilterPolicy {vol} {policyArg} ...");
                    var (ok, msg) = ProcessHelper.RunCommand($"fsutil devdrv setFsFilterPolicy {vol} {policyArg}");
                    Log((ok ? ">> [DEVDRIVE] OK: " : ">> [DEVDRIVE] FAILED: ") + msg.Trim());
                    if (ok)
                    {
                        anyOk = true;
                    }
                    else
                    {
                        Log($"BLOCKED: sec_devdrive ({vol}): {ClassifyWriteFailure(null, msg)}");
                    }
                }
                catch (Exception ex)
                {
                    Log($"BLOCKED: sec_devdrive ({vol}): {ClassifyWriteFailure(null, ex.Message)}");
                }
            }

            Log($">> [DEVDRIVE] summary — protection {(protectOn ? "ON (default filter policy)" : "OFF (detachable/performance mode)")}, " +
                $"volumes processed: {drives.Count}, ok={anyOk}");
            return anyOk;
        }

        private static readonly string ExclusionsFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "exclusions_added.json");

        /// <summary>Drives eligible for exclusion: ready Fixed/Removable volumes.</summary>
        private static List<string> GetExclusionCandidateDrives()
        {
            var result = new List<string>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                    result.Add(d.RootDirectory.FullName);
                }
            }
            catch { }
            return result;
        }

        /// <summary>Apply exclusions ON via Add-MpPreference per drive; persist our list.</summary>
        private bool ApplyExclusionsOn(List<string> addedOk, List<string> blocked)
        {
            bool anyOk = false;
            var drives = GetExclusionCandidateDrives();
            if (drives.Count == 0)
            {
                blocked.Add("sec_exclusion: no ready Fixed/Removable drives found");
                return false;
            }

            var ours = new List<string>();
            foreach (var drive in drives)
            {
                try
                {
                    // -ErrorAction Stop so a Defender refusal becomes a catchable failure.
                    var script = $"Add-MpPreference -ExclusionPath '{drive}' -ErrorAction Stop;";
                    Log($"[EXCLUSION] adding '{drive}' via Add-MpPreference...");
                    var (ok, msg) = ProcessHelper.RunPowerShell(script);
                    if (ok)
                    {
                        ours.Add(drive);
                        addedOk.Add(drive);
                        anyOk = true;
                        Log($">> [EXCLUSION] OK: '{drive}' added to Defender exclusions.");
                    }
                    else
                    {
                        blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, msg)}");
                    }
                }
                catch (Exception ex)
                {
                    blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, ex.Message)}");
                }
            }

            try
            {
                File.WriteAllText(ExclusionsFilePath,
                    Newtonsoft.Json.JsonConvert.SerializeObject(ours, Newtonsoft.Json.Formatting.Indented));
            }
            catch (Exception ex)
            {
                Log($">> [EXCLUSION] failed to save exclusions_added.json: {ex.Message}");
            }
            Log($">> [EXCLUSION] ON summary — added ({addedOk.Count}): {string.Join(", ", addedOk)}" +
                (blocked.Count > 0 ? $" | BLOCKED ({blocked.Count}): {string.Join(" | ", blocked)}" : ""));
            return anyOk;
        }

        /// <summary>Remove ONLY the drives this app previously added; never touch manual ones.</summary>
        private bool ApplyExclusionsOff(List<string> removedOk, List<string> blocked)
        {
            var ours = new List<string>();
            try
            {
                if (File.Exists(ExclusionsFilePath))
                    ours = Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(
                               File.ReadAllText(ExclusionsFilePath)) ?? new List<string>();
            }
            catch (Exception ex)
            {
                Log($">> [EXCLUSION] could not read exclusions_added.json ({ex.Message}) — nothing will be removed.");
                return false;
            }

            if (ours.Count == 0)
            {
                Log(">> [EXCLUSION] no app-managed exclusions saved — user-manual exclusions untouched.");
                return true;
            }

            bool anyOk = false;
            foreach (var drive in ours)
            {
                try
                {
                    var script = $"Remove-MpPreference -ExclusionPath '{drive}' -ErrorAction Stop;";
                    Log($"[EXCLUSION] removing app-added '{drive}' via Remove-MpPreference...");
                    var (ok, msg) = ProcessHelper.RunPowerShell(script);
                    if (ok) { removedOk.Add(drive); anyOk = true; }
                    else blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, msg)}");
                }
                catch (Exception ex)
                {
                    blocked.Add($"sec_exclusion ({drive}): {ClassifyWriteFailure(null, ex.Message)}");
                }
            }

            try { File.Delete(ExclusionsFilePath); } catch { }
            Log($">> [EXCLUSION] OFF summary — removed ({removedOk.Count}): {string.Join(", ", removedOk)}" +
                (blocked.Count > 0 ? $" | BLOCKED ({blocked.Count}): {string.Join(" | ", blocked)}" : ""));
            return anyOk;
        }
    }
}
