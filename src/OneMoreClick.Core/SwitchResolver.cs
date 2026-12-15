// SwitchResolver.cs — pure silent-switch lookup logic for the PLIST ADD flow.
// Loads SilentSwitchDB, LocalLearnedDB, and ChocolateySwitchDB from the app's Data folder.
// Lookup precedence (P3): SilentSwitchDB (curated) > LocalLearned Verified=true > LocalLearned CandidateSwitch.
// Exact filename match only (P1), case-insensitive, after trimming. No fuzzy matching.
// ChocolateySwitchDB is reference data only (P2) — never auto-assigns a switch.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Result of a silent-switch lookup.
    /// </summary>
    public class SwitchLookupResult
    {
        /// <summary> "ss" = SilentSwitchDB, "learned" = LocalLearned, "none" = no match. </summary>
        public string MatchSource { get; set; }
        /// <summary> The resolved silent switch, or null if no match. </summary>
        public string Switch { get; set; }
        /// <summary> Installer family from LocalLearned, or null. </summary>
        public string Family { get; set; }

        public SwitchLookupResult()
        {
            MatchSource = "none";
            Switch = null;
            Family = null;
        }
    }

    /// <summary>
    /// Container for all loaded switch databases.
    /// </summary>
    public class SwitchDbContext
    {
        public SilentSwitchDB SilentSwitchDb { get; set; }
        public LocalLearnedDB LocalLearnedDb { get; set; }
        public ChocolateySwitchDB ChocolateyDb { get; set; }
        public string DataFolder { get; set; }

        public SwitchDbContext()
        {
            SilentSwitchDb = new SilentSwitchDB();
            LocalLearnedDb = new LocalLearnedDB();
            ChocolateyDb = new ChocolateySwitchDB();
            DataFolder = string.Empty;
        }
    }

    /// <summary>
    /// Pure silent-switch lookup resolver. No UI, no file I/O beyond Load.
    /// </summary>
    public static class SwitchResolver
    {
        /// <summary>
        /// Load all three switch databases from the given data folder.
        /// Missing/unreadable files produce empty DBs — never throws.
        /// </summary>
        public static SwitchDbContext Load(string dataFolder)
        {
            var ctx = new SwitchDbContext { DataFolder = dataFolder ?? string.Empty };

            if (string.IsNullOrEmpty(dataFolder) || !Directory.Exists(dataFolder))
            {
                return ctx;
            }

            // SilentSwitchDB (curated)
            string ssPath = Path.Combine(dataFolder, "SilentSwitchDB.json");
            ctx.SilentSwitchDb = InstallerDiscovery.LoadDB(ssPath);

            // LocalLearned (scan candidates)
            string llPath = Path.Combine(dataFolder, "LocalLearned.json");
            ctx.LocalLearnedDb = InstallerDiscovery.LoadLocalLearnedDB(llPath);

            // ChocolateySwitchDB (reference data only — not used for auto-assignment)
            string chocoPath = Path.Combine(dataFolder, "ChocolateySwitchDB.json");
            ctx.ChocolateyDb = InstallerDiscovery.LoadChocolateyDB(chocoPath);

            return ctx;
        }

        /// <summary>
        /// Resolve the silent switch for a file name using P1/P3 precedence.
        /// P1: Exact filename match only, case-insensitive, after trimming.
        /// P3: SilentSwitchDB (curated) > LocalLearned Verified=true > LocalLearned CandidateSwitch.
        /// An entry with ReadStatus != "Ok", Family = Unknown, or null/empty switch contributes NOTHING.
        /// </summary>
        public static SwitchLookupResult Lookup(string fileName, SwitchDbContext ctx)
        {
            var result = new SwitchLookupResult();
            if (string.IsNullOrEmpty(fileName) || ctx == null) return result;

            string trimmed = fileName.Trim();
            if (string.IsNullOrEmpty(trimmed)) return result;

            // ---- P3 tier 1: SilentSwitchDB (curated) ----
            // P1: exact filename match, case-insensitive, after trimming both sides.
            if (ctx.SilentSwitchDb != null && ctx.SilentSwitchDb.Entries != null)
            {
                foreach (var entry in ctx.SilentSwitchDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(entry.SilentSwitch))
                        {
                            result.MatchSource = "ss";
                            result.Switch = entry.SilentSwitch;
                            result.Family = null; // SilentSwitchDB has no family
                            return result;
                        }
                    }
                }
            }

            // ---- P3 tier 2: LocalLearned with Verified=true ----
            // Filter: ReadStatus == "Ok", Family != "Unknown", CandidateSwitch non-empty, Verified == true
            if (ctx.LocalLearnedDb != null && ctx.LocalLearnedDb.Entries != null)
            {
                foreach (var entry in ctx.LocalLearnedDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (!string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!entry.Verified) continue;
                    if (!string.Equals(entry.ReadStatus, "Ok", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(entry.Family, "Unknown", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.IsNullOrEmpty(entry.CandidateSwitch)) continue;

                    result.MatchSource = "learned";
                    result.Switch = entry.CandidateSwitch;
                    result.Family = entry.Family;
                    return result;
                }
            }

            // ---- P3 tier 3: LocalLearned CandidateSwitch (any Verified) ----
            // Filter: ReadStatus == "Ok", Family != "Unknown", CandidateSwitch non-empty
            if (ctx.LocalLearnedDb != null && ctx.LocalLearnedDb.Entries != null)
            {
                foreach (var entry in ctx.LocalLearnedDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (!string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(entry.ReadStatus, "Ok", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(entry.Family, "Unknown", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.IsNullOrEmpty(entry.CandidateSwitch)) continue;

                    result.MatchSource = "learned";
                    result.Switch = entry.CandidateSwitch;
                    result.Family = entry.Family;
                    return result;
                }
            }

            // No match
            result.MatchSource = "none";
            result.Switch = null;
            result.Family = null;
            return result;
        }
    }
}