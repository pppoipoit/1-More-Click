// InstallerDiscovery.cs — read-only folder scan + installer classification library.
// No install logic, no process launch, no file copy/move, no registry, no UI/dialog types.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Single silent-switch database entry.
    /// </summary>
    public class SilentSwitchEntry
    {
        public string FileName { get; set; }
        public string SilentSwitch { get; set; }
        public string Notes { get; set; }

        public SilentSwitchEntry()
        {
            FileName = string.Empty;
            SilentSwitch = string.Empty;
            Notes = string.Empty;
        }
    }

    /// <summary>
    /// Silent-switch database loaded from JSON: { "Entries": [ ... ] }.
    /// </summary>
    public class SilentSwitchDB
    {
        public List<SilentSwitchEntry> Entries { get; set; }

        public SilentSwitchDB()
        {
            Entries = new List<SilentSwitchEntry>();
        }
    }

    /// <summary>
    /// Single local-learned scan entry from LocalLearned.json.
    /// </summary>
    public class LocalLearnedEntry
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string Family { get; set; }
        public string ReadStatus { get; set; }
        public bool Verified { get; set; }
        public string CandidateSwitch { get; set; }
        public string Evidence { get; set; }
        public string Confidence { get; set; }
        public bool IsInstallerCandidate { get; set; }
        public string Source { get; set; }
        public string DbMatch { get; set; }
        public long SizeBytes { get; set; }
        public string VolumeLabel { get; set; }
        public string VolumeSerial { get; set; }

        public LocalLearnedEntry()
        {
            FileName = string.Empty;
            FullPath = string.Empty;
            Family = string.Empty;
            ReadStatus = string.Empty;
            Verified = false;
            CandidateSwitch = string.Empty;
            Evidence = string.Empty;
            Confidence = string.Empty;
            IsInstallerCandidate = false;
            Source = string.Empty;
            DbMatch = string.Empty;
            SizeBytes = 0;
            VolumeLabel = string.Empty;
            VolumeSerial = string.Empty;
        }
    }

    /// <summary>
    /// LocalLearned database loaded from JSON: { "SchemaVersion": N, "Entries": [ ... ] }.
    /// </summary>
    public class LocalLearnedDB
    {
        public int SchemaVersion { get; set; }
        public List<string> ExcludedRoots { get; set; }
        public List<LocalLearnedEntry> Entries { get; set; }

        public LocalLearnedDB()
        {
            SchemaVersion = 0;
            ExcludedRoots = new List<string>();
            Entries = new List<LocalLearnedEntry>();
        }
    }

    /// <summary>
    /// One installer discovered by InstallerDiscovery.ScanFolder.
    /// </summary>
    public class DiscoveredInstaller
    {
        public string FullPath { get; set; }
        public string FileName { get; set; }
        public string Status { get; set; }    // "known" / "no-switch" / "unknown"
        public string Source { get; set; }    // "local-learned" / "builtin-db" / "none"
        public string SilentSwitch { get; set; }
        public string Notes { get; set; }
        public bool TurboCompatible { get; set; }
        public string InstallerFamily { get; set; }
        public string FamilyCandidateArgs { get; set; }
        public string FamilyConfidence { get; set; }
        public string FamilyEvidence { get; set; }

        public DiscoveredInstaller()
        {
            FullPath = string.Empty;
            FileName = string.Empty;
            Status = "unknown";
            Source = "none";
            SilentSwitch = string.Empty;
            Notes = string.Empty;
            TurboCompatible = false;
            InstallerFamily = string.Empty;
            FamilyCandidateArgs = string.Empty;
            FamilyConfidence = string.Empty;
            FamilyEvidence = string.Empty;
        }
    }

    /// <summary>
    /// Summary of a ScanFolder operation.
    /// </summary>
    public class ScanSummary
    {
        public int TotalFiles { get; set; }
        public int KnownCount { get; set; }
        public int UnknownCount { get; set; }
        public int NoSwitchCount { get; set; }
        public int MsiMspCount { get; set; }
        public int FamilyCandidateCount { get; set; }
    }

    /// <summary>
    /// Result of a ScanFolder operation. Never throws on bad input; errors are reported.
    /// </summary>
    public class ScanResult
    {
        public bool Success { get; set; }
        public List<DiscoveredInstaller> Installers { get; set; }
        public List<string> Errors { get; set; }
        public ScanSummary Summary { get; set; }

        public ScanResult()
        {
            Installers = new List<DiscoveredInstaller>();
            Errors = new List<string>();
            Summary = new ScanSummary();
        }
    }

    /// <summary>
    /// Pure library: scans a folder for installer files (.exe/.msi/.msp) and classifies
    /// each against a builtin DB and a local-learned DB. Read-only: enumerates files and
    /// reads metadata only. No open for write, no install, no process launch, no registry,
    /// no UI/dialog types.
    /// </summary>
    public static class InstallerDiscovery
    {
        private const string StatusKnown = "known";
        private const string StatusNoSwitch = "no-switch";
        private const string StatusUnknown = "unknown";

        private const string SourceLocal = "local-learned";
        private const string SourceBuiltin = "builtin-db";
        private const string SourceChocolatey = "chocolatey";
        private const string SourceNone = "none";

        private static readonly string[] InstallerExtensions = new string[] { ".exe", ".msi", ".msp" };

        /// <summary>
        /// Scan folderPath recursively for installers and classify each against the DBs.
        /// localLearnedDB takes priority, then builtinDB, then chocolateyDB (fuzzy filename->id).
        /// Never throws; bad input -> error result.
        /// </summary>
        public static ScanResult ScanFolder(string folderPath, SilentSwitchDB builtinDB, SilentSwitchDB localLearnedDB)
        {
            return ScanFolder(folderPath, builtinDB, localLearnedDB, null);
        }

        /// <summary>
        /// Scan folderPath recursively for installers and classify each against the DBs.
        /// Lookup priority (first hit wins): local-learned > builtin-db > chocolatey.
        /// chocolatey matching uses a bounded filename->package-id normalizer.
        /// Never throws; bad input -> error result.
        /// </summary>
        public static ScanResult ScanFolder(string folderPath, SilentSwitchDB builtinDB, SilentSwitchDB localLearnedDB, ChocolateySwitchDB chocolateyDB)
        {
            var result = new ScanResult();
            try
            {
                if (string.IsNullOrEmpty(folderPath))
                {
                    result.Success = false;
                    result.Errors.Add("folder path is null or empty");
                    return result;
                }

                if (!Directory.Exists(folderPath))
                {
                    result.Success = false;
                    result.Errors.Add("folder not found: " + folderPath);
                    return result;
                }

                SilentSwitchDB builtin = builtinDB ?? new SilentSwitchDB();
                SilentSwitchDB local = localLearnedDB ?? new SilentSwitchDB();

                string[] files;
                try
                {
                    files = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories);
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.Errors.Add("scan failed: " + ex.Message);
                    return result;
                }

                foreach (string fullPath in files)
                {
                    string ext = Path.GetExtension(fullPath);
                    if (!IsInstallerExtension(ext)) continue;

                    string fileName = Path.GetFileName(fullPath);
                    bool isMsiOrMsp = IsMsiOrMsp(fileName);

                    // local-learned first (priority), then builtin-db, then chocolatey (fuzzy).
                    SilentSwitchEntry match = FindEntry(local, fileName);
                    string source = SourceNone;
                    if (match == null)
                    {
                        match = FindEntry(builtin, fileName);
                        if (match != null) source = SourceBuiltin;
                    }
                    else
                    {
                        source = SourceLocal;
                    }

                    // chocolatey: match discovered fileName against normalized package id.
                    if (match == null && chocolateyDB != null && chocolateyDB.Entries != null)
                    {
                        foreach (var centry in chocolateyDB.Entries)
                        {
                            if (centry == null) continue;
                            if (FilenameMatchesId(fileName, centry.PackageId))
                            {
                                match = new SilentSwitchEntry
                                {
                                    FileName = fileName,
                                    SilentSwitch = centry.CleanArgs ?? string.Empty,
                                    Notes = centry.Quality ?? string.Empty
                                };
                                source = SourceChocolatey;
                                break; // first hit wins
                            }
                        }
                    }

                    // .msi/.msp are never Turbo-compatible (PlistManager rule).
                    // .exe defaults to TurboCompatible=true.
                    var installer = new DiscoveredInstaller
                    {
                        FullPath = fullPath,
                        FileName = fileName,
                        SilentSwitch = (match != null && !string.IsNullOrEmpty(match.SilentSwitch)) ? match.SilentSwitch : string.Empty,
                        Notes = (match != null && !string.IsNullOrEmpty(match.Notes)) ? match.Notes : string.Empty,
                        TurboCompatible = isMsiOrMsp ? false : true
                    };

                    if (match == null)
                        installer.Status = StatusUnknown;
                    else if (string.IsNullOrEmpty(match.SilentSwitch))
                        installer.Status = StatusNoSwitch;
                    else
                        installer.Status = StatusKnown;

                    installer.Source = source;

                    // family detection when no KB match (additive, does not change Status/Source/TurboCompatible)
                    if (source == SourceNone)
                    {
                        var fam = InstallerFamilyDetector.Detect(fullPath);
                        if (fam.Success)
                        {
                            installer.InstallerFamily = fam.Family ?? string.Empty;
                            installer.FamilyCandidateArgs = fam.CandidateArgs ?? string.Empty;
                            installer.FamilyConfidence = fam.Confidence ?? string.Empty;
                            installer.FamilyEvidence = fam.Evidence ?? string.Empty;
                        }
                    }

                    result.Installers.Add(installer);
                }

                result.Summary = Summarize(result.Installers);
                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add("unexpected: " + ex.Message);
                return result;
            }
        }

        /// <summary>
        /// Load a SilentSwitchDB from JSON. Missing/invalid file -> empty DB, no exception.
        /// </summary>
        public static SilentSwitchDB LoadDB(string jsonPath)
        {
            var empty = new SilentSwitchDB();
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return empty;
                if (!File.Exists(jsonPath)) return empty;

                string json;
                try
                {
                    json = File.ReadAllText(jsonPath, Encoding.UTF8);
                }
                catch (Exception)
                {
                    return empty;
                }
                if (string.IsNullOrEmpty(json)) return empty;

                SilentSwitchDB parsed;
                try
                {
                    parsed = JsonConvert.DeserializeObject<SilentSwitchDB>(json);
                }
                catch (Exception)
                {
                    return empty;
                }
                if (parsed == null || parsed.Entries == null) return empty;
                return parsed;
            }
            catch (Exception)
            {
                return empty;
            }
        }

        /// <summary>
        /// Save a SilentSwitchDB to JSON with Formatting.Indented.
        /// </summary>
        public static void SaveDB(string jsonPath, SilentSwitchDB db)
        {
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return;
                if (db == null) db = new SilentSwitchDB();
                string json = JsonConvert.SerializeObject(db, Formatting.Indented);
                File.WriteAllText(jsonPath, json, Encoding.UTF8);
            }
            catch (Exception)
            {
                // Best-effort save; this library never throws.
            }
        }

        /// <summary>
        /// Load a LocalLearnedDB from JSON. Missing/invalid file -> empty DB, no exception.
        /// </summary>
        public static LocalLearnedDB LoadLocalLearnedDB(string jsonPath)
        {
            var empty = new LocalLearnedDB();
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return empty;
                if (!File.Exists(jsonPath)) return empty;

                string json;
                try
                {
                    json = File.ReadAllText(jsonPath, Encoding.UTF8);
                }
                catch (Exception)
                {
                    return empty;
                }
                if (string.IsNullOrEmpty(json)) return empty;

                LocalLearnedDB parsed;
                try
                {
                    parsed = JsonConvert.DeserializeObject<LocalLearnedDB>(json);
                }
                catch (Exception)
                {
                    return empty;
                }
                if (parsed == null || parsed.Entries == null) return empty;
                return parsed;
            }
            catch (Exception)
            {
                return empty;
            }
        }

        /// <summary>
        /// Load a ChocolateySwitchDB from JSON. Missing/invalid file -> empty DB, no exception.
        /// </summary>
        public static ChocolateySwitchDB LoadChocolateyDB(string jsonPath)
        {
            var empty = new ChocolateySwitchDB();
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return empty;
                if (!File.Exists(jsonPath)) return empty;

                string json;
                try
                {
                    json = File.ReadAllText(jsonPath, Encoding.UTF8);
                }
                catch (Exception)
                {
                    return empty;
                }
                if (string.IsNullOrEmpty(json)) return empty;

                ChocolateySwitchDB parsed;
                try
                {
                    parsed = JsonConvert.DeserializeObject<ChocolateySwitchDB>(json);
                }
                catch (Exception)
                {
                    return empty;
                }
                if (parsed == null || parsed.Entries == null) return empty;
                return parsed;
            }
            catch (Exception)
            {
                return empty;
            }
        }

        private static bool IsInstallerExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext)) return false;
            string lower = ext.ToLowerInvariant();
            return lower == ".exe" || lower == ".msi" || lower == ".msp";
        }

        private static bool IsMsiOrMsp(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            string lower = fileName.ToLowerInvariant();
            return lower.EndsWith(".msi") || lower.EndsWith(".msp");
        }

        private static SilentSwitchEntry FindEntry(SilentSwitchDB db, string fileName)
        {
            if (db == null || db.Entries == null || string.IsNullOrEmpty(fileName)) return null;
            foreach (var entry in db.Entries)
            {
                if (entry == null) continue;
                if (string.Equals(entry.FileName, fileName, StringComparison.OrdinalIgnoreCase))
                    return entry;
            }
            return null;
        }

        /// <summary>
        /// Normalize an installer file name for package-id matching.
        /// lowercase; strip extension; remove version tokens, arch tokens, and separators;
        /// drop trailing setup|installer|install. Deterministic and side-effect free.
        /// </summary>
        private static string NormalizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            string s = name.ToLowerInvariant();
            int dot = s.LastIndexOf('.');
            if (dot > 0) s = s.Substring(0, dot);
            s = Regex.Replace(s, @"\d+(\.\d+)+", "");
            string[] tokens = s.Split(new char[] { '-', '_', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var kept = new List<string>();
            foreach (string t in tokens)
            {
                if (t == "x64" || t == "x86" || t == "win32" || t == "win64" || t == "amd64" || t == "arm64") continue;
                kept.Add(t);
            }
            string joined = string.Join("", kept);
            if (joined.EndsWith("installer")) joined = joined.Substring(0, joined.Length - "installer".Length);
            else if (joined.EndsWith("install")) joined = joined.Substring(0, joined.Length - "install".Length);
            else if (joined.EndsWith("setup")) joined = joined.Substring(0, joined.Length - "setup".Length);
            return joined;
        }

        /// <summary>
        /// Normalize a Chocolatey package id for matching.
        /// lowercase; strip trailing .install/.portable/.commandline; remove separators.
        /// Deterministic and side-effect free.
        /// </summary>
        private static string NormalizePackageId(string id)
        {
            if (string.IsNullOrEmpty(id)) return string.Empty;
            string s = id.ToLowerInvariant();
            if (s.EndsWith(".install")) s = s.Substring(0, s.Length - ".install".Length);
            else if (s.EndsWith(".portable")) s = s.Substring(0, s.Length - ".portable".Length);
            else if (s.EndsWith(".commandline")) s = s.Substring(0, s.Length - ".commandline".Length);
            string[] tokens = s.Split(new char[] { '-', '_', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join("", tokens);
        }

        /// <summary>
        /// Match rule: normalized filename EQUALS normalized id, OR normalized filename STARTS
        /// WITH normalized id AND the next char is a digit (version/arch boundary).
        /// Guarded so '7zip' does not match '7zipfoo'.
        /// </summary>
        private static bool FilenameMatchesId(string fileName, string packageId)
        {
            if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(packageId)) return false;
            string nf = NormalizeFileName(fileName);
            string ni = NormalizePackageId(packageId);
            if (string.IsNullOrEmpty(nf) || string.IsNullOrEmpty(ni)) return false;
            if (nf == ni) return true;
            if (nf.Length > ni.Length && nf.StartsWith(ni))
            {
                char c = nf[ni.Length];
                if (c >= '0' && c <= '9') return true; // digit boundary: 'handbrake64' matches 'handbrake'
            }
            return false;
        }

        private static ScanSummary Summarize(List<DiscoveredInstaller> installers)
        {
            var summary = new ScanSummary();
            if (installers == null) return summary;
            summary.TotalFiles = installers.Count;
            foreach (var inv in installers)
            {
                if (inv == null) continue;
                if (inv.Status == StatusKnown) summary.KnownCount++;
                else if (inv.Status == StatusNoSwitch) summary.NoSwitchCount++;
                else if (inv.Status == StatusUnknown) summary.UnknownCount++;
                if (IsMsiOrMsp(inv.FileName)) summary.MsiMspCount++;
                if (!string.IsNullOrEmpty(inv.FamilyCandidateArgs)) summary.FamilyCandidateCount++;
            }
            return summary;
        }
    }
}