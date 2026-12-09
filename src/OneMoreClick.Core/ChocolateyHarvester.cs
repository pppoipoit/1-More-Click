// ChocolateyHarvester.cs — harvests silent-install switches from Chocolatey package recipes as TEXT.
// Pure text parsing; no process launch; no network; no registry; never executes .ps1 content.
// Net48-safe C# (no nullable annotations, no C#8+, no string?). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace OneMoreClick.Core
{
    public class ChocolateyEntry
    {
        public string PackageId { get; set; }
        public string NormalizedId { get; set; }
        public string FileType { get; set; }
        public string RawArgs { get; set; }
        public string CleanArgs { get; set; }
        public string Quality { get; set; }
        public string SourcePathRelative { get; set; }
        public string Note { get; set; }

        public ChocolateyEntry()
        {
            PackageId = string.Empty;
            NormalizedId = string.Empty;
            FileType = string.Empty;
            RawArgs = string.Empty;
            CleanArgs = string.Empty;
            Quality = string.Empty;
            SourcePathRelative = string.Empty;
            Note = string.Empty;
        }
    }

    public class ChocolateySwitchDB
    {
        public List<ChocolateyEntry> Entries { get; set; }
        public string HarvestRootName { get; set; }
        public string HarvestedAtUtc { get; set; }

        public ChocolateySwitchDB()
        {
            Entries = new List<ChocolateyEntry>();
            HarvestRootName = string.Empty;
            HarvestedAtUtc = string.Empty;
        }
    }

    public class HarvestSummary
    {
        public int FilesScanned { get; set; }
        public int Kept { get; set; }
        public int Sanitized { get; set; }
        public int SkippedDynamic { get; set; }
        public int SkippedRequiresFile { get; set; }
        public int SkippedNoSwitch { get; set; }
        public int SkippedExcluded { get; set; }
        public int MsiCount { get; set; }
        public int ExeCount { get; set; }
        public int UnknownFileType { get; set; }
    }

    public class HarvestResult
    {
        public bool Success { get; set; }
        public ChocolateySwitchDB DB { get; set; }
        public HarvestSummary Summary { get; set; }
        public List<string> Notes { get; set; }

        public HarvestResult()
        {
            Success = false;
            DB = null;
            Summary = null;
            Notes = new List<string>();
        }
    }

    public static class ChocolateyHarvester
    {
        private static readonly string[] ExcludedDirs = new string[]
        {
            "choco-2.7.4",
            "chocolatey-templates-main",
            "badpackage",
            "nuspec"
        };

        private static readonly string[] CompanionFileExts = new string[]
        {
            ".xml", ".json", ".txt", ".ini", ".config", ".ps1", ".bat", ".cmd", ".inf"
        };

        private static readonly string[] SilentArgsPatterns = new string[]
        {
            @"(?:^|\s)silentArgs\s*=\s*'(?<args>.*?)'",
            @"(?:^|\s)silentArgs\s*=\s*""(?<args>.*?)""",
            @"(?:^|\s)\$silentArgs\s*=\s*'(?<args>.*?)'",
            @"(?:^|\s)\$silentArgs\s*=\s*""(?<args>.*?)""",
            @"(?:\s|^)-SilentArgs\s+'(?<args>.*?)'",
            @"(?:\s|^)-SilentArgs\s+""(?<args>.*?)"""
        };

        private static readonly string[] FileTypePatterns = new string[]
        {
            @"(?:^|\s)fileType\s*=\s*'(?<val>.*?)'",
            @"(?:^|\s)fileType\s*=\s*""(?<val>.*?)""",
            @"(?:^|\s)\$fileType\s*=\s*'(?<val>.*?)'",
            @"(?:^|\s)\$fileType\s*=\s*""(?<val>.*?)""",
            @"(?:\s|^)-FileType\s+'(?<val>.*?)'",
            @"(?:\s|^)-FileType\s+""(?<val>.*?)"""
        };

        public static void SaveDB(string jsonPath, ChocolateySwitchDB db)
        {
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return;
                if (db == null) db = new ChocolateySwitchDB();
                string json = JsonConvert.SerializeObject(db, Formatting.Indented);
                File.WriteAllText(jsonPath, json, Encoding.UTF8);
            }
            catch (Exception)
            {
            }
        }

        public static ChocolateySwitchDB LoadDB(string jsonPath)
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

        public static string NormalizePackageId(string packageId)
        {
            if (string.IsNullOrEmpty(packageId)) return string.Empty;
            string id = packageId.ToLowerInvariant();
            if (id.EndsWith(".install", StringComparison.OrdinalIgnoreCase))
                id = id.Substring(0, id.Length - ".install".Length);
            else if (id.EndsWith(".portable", StringComparison.OrdinalIgnoreCase))
                id = id.Substring(0, id.Length - ".portable".Length);
            else if (id.EndsWith(".commandline", StringComparison.OrdinalIgnoreCase))
                id = id.Substring(0, id.Length - ".commandline".Length);
            return id;
        }

        public static HarvestResult Harvest(string root)
        {
            var result = new HarvestResult();
            var db = new ChocolateySwitchDB();
            var summary = new HarvestSummary();
            var notes = new List<string>();

            try
            {
                if (string.IsNullOrEmpty(root))
                {
                    result.Success = false;
                    result.Notes.Add("root is null or empty");
                    return result;
                }
                if (!Directory.Exists(root))
                {
                    result.Success = false;
                    result.Notes.Add("root not found: " + root);
                    return result;
                }
                db.HarvestRootName = new DirectoryInfo(root).Name;
                db.HarvestedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                string[] allFiles;
                try
                {
                    allFiles = Directory.GetFiles(root, "*.ps1", SearchOption.AllDirectories);
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.Notes.Add("scan failed: " + ex.Message);
                    return result;
                }
                List<string> ps1Files = new List<string>();
                foreach (string f in allFiles)
                {
                    if (string.Equals(Path.GetFileName(f), "chocolateyInstall.ps1", StringComparison.OrdinalIgnoreCase))
                        ps1Files.Add(f);
                }
                summary.FilesScanned = ps1Files.Count;
                List<ChocolateyEntry> allEntries = new List<ChocolateyEntry>();

                foreach (string filePath in ps1Files)
                {
                    string relPath = MakeRelativePath(root, filePath);
                    if (IsExcluded(relPath))
                    {
                        summary.SkippedExcluded++;
                        notes.Add("EXCLUDED: " + relPath);
                        continue;
                    }
                    string content;
                    try
                    {
                        content = File.ReadAllText(filePath, Encoding.UTF8);
                    }
                    catch (Exception ex)
                    {
                        notes.Add("READ-ERROR: " + relPath + " -> " + ex.Message);
                        continue;
                    }
                    if (string.IsNullOrEmpty(content))
                    {
                        summary.SkippedNoSwitch++;
                        notes.Add("EMPTY: " + relPath);
                        continue;
                    }
                    string packageId = GetPackageId(filePath);
                    if (string.IsNullOrEmpty(packageId))
                    {
                        notes.Add("NO-PACKAGEID: " + relPath);
                        continue;
                    }
                    List<SilentArgsMatch> matches = FindAllSilentArgs(content);
                    if (matches.Count == 0)
                    {
                        summary.SkippedNoSwitch++;
                        notes.Add("NO-SWITCH: " + packageId);
                        continue;
                    }
                    string silentArgs = matches[0].Args;
                    bool multiple = matches.Count > 1;
                    string fileType = ExtractFirstMatch(content, FileTypePatterns);
                    if (!string.IsNullOrEmpty(fileType)) fileType = fileType.ToLowerInvariant();
                    bool unknownFileType = string.IsNullOrEmpty(fileType);
                    if (unknownFileType)
                    {
                        summary.UnknownFileType++;
                    }
                    else
                    {
                        string ftLower = fileType.ToLowerInvariant();
                        if (ftLower == "msi") summary.MsiCount++;
                        else if (ftLower == "exe") summary.ExeCount++;
                    }
                    string cleanArgs;
                    string quality = ClassifyQuality(silentArgs, out cleanArgs);
                    if (quality == "NO_SWITCH")
                    {
                        summary.SkippedNoSwitch++;
                        notes.Add("NO-SWITCH: " + packageId);
                        continue;
                    }
                    else if (quality == "DYNAMIC")
                    {
                        summary.SkippedDynamic++;
                        notes.Add("DYNAMIC: " + packageId);
                        continue;
                    }
                    else if (quality == "REQUIRES_FILE")
                    {
                        summary.SkippedRequiresFile++;
                        notes.Add("REQUIRES_FILE: " + packageId);
                        continue;
                    }
                    var entry = new ChocolateyEntry
                    {
                        PackageId = packageId,
                        NormalizedId = NormalizePackageId(packageId),
                        FileType = fileType,
                        RawArgs = silentArgs,
                        CleanArgs = cleanArgs,
                        Quality = quality,
                        SourcePathRelative = relPath,
                        Note = string.Empty
                    };
                    if (multiple)
                        entry.Note = "multiple silentArgs; first used";
                    if (quality == "NEEDS_SANITIZE")
                        summary.Sanitized++;
                    allEntries.Add(entry);
                }

                var deduped = new Dictionary<string, ChocolateyEntry>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in allEntries)
                {
                    ChocolateyEntry existing;
                    if (!deduped.TryGetValue(entry.NormalizedId, out existing))
                    {
                        deduped[entry.NormalizedId] = entry;
                    }
                    else
                    {
                        bool replace = false;
                        if (entry.Quality == "CLEAN" && existing.Quality != "CLEAN")
                            replace = true;
                        else if (entry.Quality == existing.Quality && entry.RawArgs.Length < existing.RawArgs.Length)
                            replace = true;
                        if (replace)
                            deduped[entry.NormalizedId] = entry;
                    }
                }
                foreach (var kvp in deduped)
                    db.Entries.Add(kvp.Value);
                summary.Kept = db.Entries.Count;
                result.Success = true;
                result.DB = db;
                result.Summary = summary;
                result.Notes = notes;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Notes.Add("unexpected: " + ex.Message);
                return result;
            }
        }

        private static string MakeRelativePath(string root, string filePath)
        {
            string rootNorm = root.TrimEnd('\\', '/');
            string prefix1 = rootNorm + "\\";
            string prefix2 = rootNorm + "/";
            if (filePath.StartsWith(prefix1, StringComparison.OrdinalIgnoreCase))
                return filePath.Substring(prefix1.Length);
            if (filePath.StartsWith(prefix2, StringComparison.OrdinalIgnoreCase))
                return filePath.Substring(prefix2.Length);
            return filePath;
        }

        private static bool IsExcluded(string relativePath)
        {
            string[] segments = relativePath.Split(new char[] { '\\', '/' });
            foreach (string seg in segments)
            {
                string lower = seg.ToLowerInvariant();
                foreach (string excl in ExcludedDirs)
                {
                    if (lower == excl)
                        return true;
                }
            }
            return false;
        }

        private static string GetPackageId(string filePath)
        {
            try
            {
                DirectoryInfo toolsDir = Directory.GetParent(filePath);
                if (toolsDir == null) return string.Empty;
                DirectoryInfo packageDir = Directory.GetParent(toolsDir.FullName);
                if (packageDir == null) return string.Empty;
                return packageDir.Name;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private struct SilentArgsMatch
        {
            public int Index;
            public string Args;
            public SilentArgsMatch(int index, string args)
            {
                Index = index;
                Args = args ?? string.Empty;
            }
        }

        /// <summary>
        /// Find all silentArgs assignments in content. Returns matches sorted by position.
        /// Supports both hashtable assignment (silentArgs = '...') and inline parameter (-SilentArgs '...').
        /// Single-quoted and double-quoted values. Case-insensitive.
        /// Processes line-by-line to avoid cross-line quote matching issues.
        /// </summary>
        private static List<SilentArgsMatch> FindAllSilentArgs(string content)
        {
            var results = new List<SilentArgsMatch>();
            try
            {
                string[] lines = content.Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                int lineOffset = 0;
                foreach (string line in lines)
                {
                        int lineLen = line.Length;
                    // Search for both "silentArgs" and "$silentArgs"
                    string[] searchTerms = new string[] { "$silentArgs", "silentArgs" };
                    int searchPos = 0;
                    while (searchPos < lineLen)
                    {
                        int bestIdx = -1;
                        string bestTerm = null;
                        foreach (string term in searchTerms)
                        {
                            int tIdx = IndexOfIgnoreCase(line, searchPos, term);
                            if (tIdx >= 0 && (bestIdx < 0 || tIdx < bestIdx))
                            {
                                bestIdx = tIdx;
                                bestTerm = term;
                            }
                        }
                        if (bestIdx < 0) break;
                        int idx = bestIdx;
                        string matchedTerm = bestTerm;

                        // Check preceding char: must be start-of-line, whitespace, or '-'
                        if (idx > 0)
                        {
                            char prev = line[idx - 1];
                            if (prev != ' ' && prev != '\t' && prev != '-')
                            {
                                searchPos = idx + matchedTerm.Length;
                                continue;
                            }
                        }

                        int matchStart = lineOffset + idx;

                        // Move past the matched term ($silentArgs or silentArgs)
                        int pos = idx + matchedTerm.Length;

                        // Skip whitespace
                        while (pos < lineLen && (line[pos] == ' ' || line[pos] == '\t')) pos++;

                        // Check for '=' (hashtable assignment) or inline parameter
                        bool hasEquals = (pos < lineLen && line[pos] == '=');
                        if (hasEquals)
                        {
                            pos++; // skip '='
                            while (pos < lineLen && (line[pos] == ' ' || line[pos] == '\t')) pos++;
                        }

                        // Find opening quote
                        if (pos >= lineLen) { searchPos = idx + 1; continue; }
                        char openingQuote = line[pos];
                        if (openingQuote != '\'' && openingQuote != '"') { searchPos = idx + 1; continue; }
                        pos++; // skip opening quote

                        // Find matching closing quote (within this line)
                        int closePos = line.IndexOf(openingQuote, pos);
                        string argsValue;
                        if (closePos < 0)
                        {
                            // No closing quote on this line — use rest of line
                            argsValue = line.Substring(pos);
                            searchPos = lineLen;
                        }
                        else
                        {
                            argsValue = line.Substring(pos, closePos - pos);
                            searchPos = closePos + 1;
                        }
                        results.Add(new SilentArgsMatch(matchStart, argsValue));
                    }
                    lineOffset += lineLen + 1; // +1 for the newline character
                }
            }
            catch (Exception)
            {
            }
            results.Sort(delegate (SilentArgsMatch a, SilentArgsMatch b) { return a.Index.CompareTo(b.Index); });
            return results;
        }

        private static int IndexOfIgnoreCase(string haystack, int startIndex, string needle)
        {
            int maxStart = haystack.Length - needle.Length;
            for (int i = startIndex; i <= maxStart; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    char c1 = haystack[i + j];
                    char c2 = needle[j];
                    if (c1 != c2)
                    {
                        char c1Lower = (c1 >= 'A' && c1 <= 'Z') ? (char)(c1 + 32) : c1;
                        char c2Lower = (c2 >= 'A' && c2 <= 'Z') ? (char)(c2 + 32) : c2;
                        if (c1Lower != c2Lower) { match = false; break; }
                    }
                }
                if (match) return i;
            }
            return -1;
        }

        private static string ExtractFirstMatch(string content, string[] patterns)
        {
            int bestIndex = int.MaxValue;
            string bestVal = string.Empty;
            foreach (string pattern in patterns)
            {
                try
                {
                    Match m = Regex.Match(content, pattern, RegexOptions.IgnoreCase);
                    if (m.Success && m.Index < bestIndex)
                    {
                        bestIndex = m.Index;
                        bestVal = m.Groups["val"].Value;
                    }
                }
                catch (Exception)
                {
                }
            }
            return bestVal;
        }

        private static string ClassifyQuality(string rawArgs, out string cleanArgs)
        {
            cleanArgs = string.Empty;
            if (string.IsNullOrEmpty(rawArgs))
                return "NO_SWITCH";
            if (HasBarePsVariable(rawArgs))
                return "DYNAMIC";
            if (NeedsSanitize(rawArgs))
            {
                cleanArgs = SanitizeArgs(rawArgs);
                return "NEEDS_SANITIZE";
            }
            if (ReferencesCompanionFile(rawArgs))
                return "REQUIRES_FILE";
            cleanArgs = rawArgs;
            return "CLEAN";
        }

        private static bool HasBarePsVariable(string rawArgs)
        {
            try
            {
                Match m = Regex.Match(rawArgs, @"\$[a-zA-Z_]\w*(?![\w:(])");
                return m.Success;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool NeedsSanitize(string rawArgs)
        {
            if (rawArgs.IndexOf("$env:") >= 0) return true;
            if (rawArgs.IndexOf("$(") >= 0) return true;
            if (HasDotNetFormatPlaceholder(rawArgs)) return true;
            try
            {
                if (Regex.IsMatch(rawArgs, @"/l\*v")) return true;
            }
            catch (Exception)
            {
            }
            return false;
        }

        /// <summary>
        /// Detect .NET format placeholders like {0}, {1}, ... {N} inside switch args.
        /// These are treated as dynamic tokens because firing '{0}' literally breaks the install.
        /// </summary>
        private static bool HasDotNetFormatPlaceholder(string rawArgs)
        {
            try
            {
                return Regex.IsMatch(rawArgs, @"\{\d+\}");
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string SanitizeArgs(string rawArgs)
        {
            string result = rawArgs;
            result = Regex.Replace(result, @"/l\*v\s+""[^""]*""", "");
            result = Regex.Replace(result, @"/l\*v\s+'[^']*'", "");
            result = Regex.Replace(result, @"/l\*v\s+\S+", "");
            result = Regex.Replace(result, @"/l\*v", "");
            string[] tokens = result.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var kept = new List<string>();
            foreach (string t in tokens)
            {
                string tt = t.Trim();
                if (tt.Length == 0) continue;
                if (tt.IndexOf("$env:") >= 0) continue;
                if (tt.IndexOf("$(") >= 0) continue;
                if (tt.IndexOf("{") >= 0 || tt.IndexOf("}") >= 0) continue;
                kept.Add(tt);
            }
            return string.Join(" ", kept).Trim();
        }

        private static bool ReferencesCompanionFile(string rawArgs)
        {
            string[] tokens = rawArgs.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                string t = token.Trim('"', '\'', ' ');
                if (t.Length == 0) continue;
                foreach (string ext in CompanionFileExts)
                {
                    if (t.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }
    }
}