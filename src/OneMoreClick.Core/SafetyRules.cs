using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Single editable data source for installer safety classification.
    ///
    /// All detection is encoded here as data (regex / keyword lists). The
    /// classifier in <see cref="InstallerSafetyClassifier"/> only decides the
    /// priority order; it never contains scattered category logic.
    ///
    /// Matching rules:
    ///   * Case-insensitive.
    ///   * Single-word tokens are WORD-BOUNDED: a boundary is the start/end of
    ///     the string or any char that is NOT [A-Za-z0-9]. This makes '_', '.',
    ///     '-', '\', '/', ' ' all boundaries, so:
    ///       - "vcredist_arm.exe"   -> contains word "arm"
    ///       - "Sound Downloader.exe" -> does NOT contain word "loader"
    ///   * Multi-word / dotted tokens (e.g. "hp format", "loader.installer")
    ///     are matched literally with boundaries at the ends only.
    /// </summary>
    public static class SafetyRules
    {
        private const string Left = @"(?<![A-Za-z0-9])";
        private const string Right = @"(?![A-Za-z0-9])";

        private static Regex Rx(string pattern) => new Regex(
            Left + pattern + Right,
            RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static Regex Word(string token) => Rx(Regex.Escape(token));

        // ═══════════════════════════════════════════════════════════════════════
        // Danger — disk/USB format, imaging, MBR, BIOS/password, uninstallers.
        // These must NEVER be auto-executed.
        // ════════════════════════════════════════════════════════════════════════
        private static readonly Regex[] Danger =
        {
            // single-word / single-token blacklist (word-bounded)
            Word("format_flashdrive"), Word("usb_format"), Word("hpusb"),
            Word("hpusbdisk"), Word("petousb"), Word("bootsect"), Word("bootice"),
            Word("grubinst"), Word("mbrfix"), Word("mbrwizd"), Word("diskpart"),
            Word("cmospwd"), Word("ioperm"), Word("lilopwd"), Word("ntpwedit"),
            Word("combofix"), Word("innounp"), Word("autofmt"),
            Word("imagex"), Word("gimagex"), Word("wimlib"), Word("oscdimg"),
            // multi-word tokens
            Word("hp format"), Word("remove_password"),
            // regex tokens
            Rx(@"ghost(32|64|exp|srv)?"),
            Rx("(uninst|uninstal|unins000|spuninst)")
        };

        public static bool IsDanger(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            foreach (var r in Danger)
                if (r.IsMatch(fileName)) return true;
            return false;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // RiskTool -fix.exe$ virus removers + activator/crack-adjacent tools.
        // ════════════════════════════════════════════════════════════════════════
        private static readonly Regex[] RiskTool =
        {
            Word("regcure"), Word("killgodzilla"), Word("trjscan"), Word("rmvtrj"),
            Word("cloneloader"), Word("loader.installer"),
            // *-fix.exe$ virus removers (NOD32_*-fix.exe, Flashy-fix.exe, ...)
            Rx(@".*-fix\.exe$"),
            Word("activator")
        };

        public static bool IsRiskTool(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            foreach (var r in RiskTool)
                if (r.IsMatch(fileName)) return true;
            return false;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // SkipSuspect - word-bounded so "Downloader" does NOT match "loader".
        // ════════════════════════════════════════════════════════════════════════
        private static readonly Regex[] SkipSuspect =
        {
            Rx("(crack|keygen|keymaker|patch|activator|loader|unipatch)"),
            Rx("pre-?activated")
        };

        public static bool IsSkipSuspect(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            foreach (var r in SkipSuspect)
                if (r.IsMatch(fileName)) return true;
            return false;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Component - path-based sub-components (redist, SDK, language packs,
        // Autodesk sub-folders). Never an executable installer on its own.
        // ═════════════════════════════════════════════════════════════════════════
        private static readonly HashSet<string> ComponentSegments = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
        {
            "packages", "payloads", "redist", "3rdparty", "setupres",
            "localvslayout", "windows_sdk", "wpt", "ucrt", "vcredist",
            "dotnetframework", "content", "additional content",
            "en-us", "th-th", "ww", "proof",
            // Autodesk sub-folders
            "max", "maya", "revit", "clic", "nlm", "esm", "pdata",
            "inventorserver", "directconnect", "cp"
        };

        public static bool IsComponent(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            foreach (var seg in fileName.Split(new[] { '\\', '/' },
                         StringSplitOptions.RemoveEmptyEntries))
            {
                if (ComponentSegments.Contains(seg)) return true;
                if (seg.StartsWith("proof.", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // ArchIncompatible - arm64/ia64/arm installer when target arch is x64/x86.
        // ════════════════════════════════════════════════════════════════════════
        public static bool IsArchIncompatible(string fileName, OsArchContext os)
        {
            if (os == null) return false;
            var arch = (os.TargetArch ?? string.Empty).ToLowerInvariant();
            if (arch != "x64" && arch != "x86") return false;
            if (string.IsNullOrEmpty(fileName)) return false;

            var lower = fileName.ToLowerInvariant();
            return ContainsWord(lower, "arm64")
                || ContainsWord(lower, "ia64")
                || ContainsWord(lower, "arm");
        }

        // ═══════════════════════════════════════════════════════════════════════
        // OsIncompatible - msu targeting older Windows on a newer OS (Win11).
        // ════════════════════════════════════════════════════════════════════════
        public static bool IsOsIncompatible(string fileName, string family, OsArchContext os)
        {
            if (os == null || !os.IsWin11OrNewer) return false;
            if (!string.Equals(family, "msu", StringComparison.OrdinalIgnoreCase)) return false;
            if (string.IsNullOrEmpty(fileName)) return false;

            var lower = fileName.ToLowerInvariant();
            return ContainsWord(lower, "windows6.0")
                || ContainsWord(lower, "windows6.1")
                || ContainsWord(lower, "windows8")
                || ContainsWord(lower, "windowsxp")
                || ContainsWord(lower, "windowsserver2003")
                || ContainsWord(lower, "kb958559")
                || ContainsWord(lower, "kmdf-1.11");
        }

        // ═══════════════════════════════════════════════════════════════════════
        // SfxExtract / TooSmall / NoMarker - family driven.
        // ════════════════════════════════════════════════════════════════════════
        public static bool IsSfxExtract(string family) =>
            string.Equals(family, "winrarsfx", StringComparison.OrdinalIgnoreCase)
            || string.Equals(family, "7zsfx", StringComparison.OrdinalIgnoreCase);

        public static bool IsTooSmall(string family) =>
            string.Equals(family, "too-small", StringComparison.OrdinalIgnoreCase);

        public static bool IsNoMarker(string family) =>
            string.Equals(family, "no-marker", StringComparison.OrdinalIgnoreCase);

        // ══════════════════════════════════════════════════════════════════════
        // Installer extension whitelist - the FINAL extension decides installer vs
        // non-installer. Green "App" requires a whitelisted final extension.
        // ══════════════════════════════════════════════════════════════════════
        private static readonly HashSet<string> InstallerExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".msi", ".msp", ".msu",
            ".appx", ".msix", ".appxbundle", ".msixbundle"
        };

        private static readonly HashSet<string> ScriptExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".bat", ".cmd", ".com"
        };

        /// <summary>True when the final extension (case-insensitive, with leading dot)
        /// is an installer extension (may reach green "App").</summary>
        public static bool IsInstallerExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return false;
            return InstallerExtensions.Contains(extension);
        }

        /// <summary>True when the final extension is a script extension
        /// (.bat .cmd .com) → ScriptUnverified bucket, never green.</summary>
        public static bool IsScriptExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return false;
            return ScriptExtensions.Contains(extension);
        }

        /// <summary>Classify a file path for UI badge binding.</summary>
        public static InstallerSafetyClassifier.SafetyClassification ClassifyForUi(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath))
                return new InstallerSafetyClassifier.SafetyClassification(SafetyBucket.Unknown, "G0-null-path", "null or empty path");

            string family = string.Empty;
            try
            {
                var fr = InstallerFamilyDetector.Detect(fullPath);
                if (fr != null && fr.Success && !string.IsNullOrEmpty(fr.Family))
                    family = fr.Family;
            }
            catch { }

            var os = OsArchContext.Current;
            return new InstallerSafetyClassifier(os).ClassifyDetailed(new InstallerEntry
            {
                FileName = fullPath,
                Family = family
            });
        }

        // ══════════════════════════════════════════════════════════════════════
        // Double-extension disguise: an executable extension appears BEFORE the final
        // extension (e.g. "mrt.exe._p", "setup.exe.txt", "a.exe.exe") -> Suspicious.
        // ══════════════════════════════════════════════════════════════════════
        public static bool IsDoubleExtensionDisguise(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            var lower = fileName.ToLowerInvariant();
            var parts = lower.Split('.');
            if (parts.Length < 2) return false;
            for (int i = 0; i < parts.Length - 1; i++)
                if (InstallerExtensions.Contains("." + parts[i])) return true;
            return false;
        }

        // ══════════════════════════════════════════════════════════════════════
        // env/t2_map known-safe list. The map can only VETO green ("App"): if the map
        // defines an entry for the file and its bucket is not "APP", the file must not
        // be green. Map entries never promote a file to green, and a missing/unreadable
        // map never blocks anything (fail-open).
        // ══════════════════════════════════════════════════════════════════════
        private static string _t2MapRoot;
        private static Dictionary<string, string> _t2MapByPath;   // lowercased full path -> bucket
        private static readonly object _t2MapLock = new object();

        /// <summary>Optional diagnostics hook for file I/O in this class.</summary>
        public static Action<string> Log { get; set; }

        /// <summary>
        /// Folder containing t2_map_*.csv known-safe entries. Null = auto-resolve by
        /// walking up from AppDomain.CurrentDomain.BaseDirectory looking for env\t2_map.
        /// Tests may override with a temp folder before the first classification.
        /// </summary>
        public static string T2MapRoot
        {
            get { return _t2MapRoot; }
            set { _t2MapRoot = value; lock (_t2MapLock) { _t2MapByPath = null; } }
        }

        /// <summary>True if the map does not disagree with green for this file.</summary>
        public static bool T2MapAgrees(string fileName)
        {
            try
            {
                var map = EnsureT2MapLoaded();
                if (map == null || map.Count == 0) return true;
                if (string.IsNullOrEmpty(fileName)) return true;
                string key = fileName.ToLowerInvariant();
                if (map.TryGetValue(key, out string bucket))
                    return string.Equals(bucket, "APP", StringComparison.OrdinalIgnoreCase);
                return true; // no entry for this file -> map does not disagree
            }
            catch (Exception ex)
            {
                Log?.Invoke("[T2MAP] " + ex.Message);
                return true; // fail-open: map trouble never blocks classification
            }
        }

        private static Dictionary<string, string> EnsureT2MapLoaded()
        {
            lock (_t2MapLock)
            {
                if (_t2MapByPath != null) return _t2MapByPath;
                _t2MapByPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string root = _t2MapRoot ?? ResolveT2MapRoot();
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return _t2MapByPath;
                foreach (var csv in Directory.GetFiles(root, "*.csv"))
                {
                    try { LoadT2MapCsv(_t2MapByPath, File.ReadAllText(csv)); }
                    catch (Exception ex) { Log?.Invoke("[T2MAP] load failed " + csv + ": " + ex.Message); }
                }
                return _t2MapByPath;
            }
        }

        private static string ResolveT2MapRoot()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var dir = new DirectoryInfo(baseDir);
                for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    var cand = Path.Combine(dir.FullName, "env", "t2_map");
                    if (Directory.Exists(cand)) return cand;
                }
            }
            catch { }
            return null;
        }

        private static void LoadT2MapCsv(Dictionary<string, string> map, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int i = 0, n = text.Length;
            if (n >= 3 && text[0] == '\uFEFF') i = 1; // skip UTF-8 BOM if present
            while (i < n)
            {
                var fields = new List<string>();
                while (true)
                {
                    fields.Add(ReadCsvField(text, ref i, n));
                    if (i >= n || text[i] == '\r' || text[i] == '\n') break;
                    if (text[i] == ',') { i++; continue; }
                    break;
                }
                while (i < n && (text[i] == '\r' || text[i] == '\n')) i++;
                if (fields.Count < 2) continue;
                string bucket = fields[0];
                string path = fields[fields.Count - 1];
                if (string.IsNullOrEmpty(bucket) || string.Equals(bucket, "Bucket", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrEmpty(path)) continue;
                string key = path.ToLowerInvariant();
                if (!map.ContainsKey(key)) map[key] = bucket;
            }
        }

        private static string ReadCsvField(string text, ref int i, int n)
        {
            var sb = new StringBuilder();
            if (i < n && text[i] == '"')
            {
                i++; // opening quote
                while (i < n)
                {
                    char c = text[i++];
                    if (c == '"')
                    {
                        if (i < n && text[i] == '"') { sb.Append('"'); i++; } // escaped quote
                        else break; // closing quote
                    }
                    else sb.Append(c);
                }
            }
            else
            {
                while (i < n && text[i] != ',' && text[i] != '\r' && text[i] != '\n')
                    sb.Append(text[i++]);
            }
            return sb.ToString();
        }

        // ════════════════════════════════════════════════════════════════════════
        // Helpers
        // ════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Ordinal, case-insensitive (text already lowercased) whole-word search.
        /// Boundary = start/end or any char outside [a-z0-9], so '_' and '.' count
        /// as boundaries.
        /// </summary>
        private static bool ContainsWord(string text, string word)
        {
            int start = 0;
            while ((start = text.IndexOf(word, start, StringComparison.Ordinal)) >= 0)
            {
                int end = start + word.Length;
                bool leftOk = start == 0 || !IsAsciiLetterOrDigit(text[start - 1]);
                bool rightOk = end == text.Length || !IsAsciiLetterOrDigit(text[end]);
                if (leftOk && rightOk) return true;
                start = end;
            }
            return false;
        }

        private static bool IsAsciiLetterOrDigit(char c) =>
            (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
    }
}