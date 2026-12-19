// SwitchDbManager.cs — L3 database management for LocalLearned.json and SilentSwitchDB.json.
// Create / Clear / Import / Export. JSON (canonical, indented) and CSV (Excel-editable) formats.
// All writes are atomic: content is written to a .tmp file first, then moved over the target
// (a previous target is moved to .bak first, then the .bak is removed on success).
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;
using Newtonsoft.Json;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Result of an Import* operation.
    /// </summary>
    public class ImportReport
    {
        public int Added { get; set; }
        public int Overwritten { get; set; }
        public int Skipped { get; set; }
        public int Total { get; set; }
    }

    /// <summary>
    /// Library API for managing the silent-switch databases.
    /// </summary>
    public static class SwitchDbManager
    {
        private const int SchemaVersion = 6;
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        // Fixed CSV header for both LocalLearned and SilentSwitchDB exports/imports.
        // For SilentSwitchDB, FileName is carried in the AppKey column and SilentSwitch
        // in the Switch column; all other columns are empty (adapted to the fixed header).
        private const string CsvHeader = "Hash,AppKey,SfxKind,RiskTier,SourceCsv,VolumeLettersSeen,Bucket,Hits,Verified,Switch";

        // ------------------------------------------------------------------
        // Create
        // ------------------------------------------------------------------

        /// <summary>
        /// Create a new empty LocalLearned.json with the SchemaVersion=6 header.
        /// </summary>
        public static bool CreateEmptyLocalLearned(string targetPath)
        {
            var db = new LocalLearnedDB
            {
                SchemaVersion = SchemaVersion,
                ExcludedRoots = new List<string>(),
                Entries = new List<LocalLearnedEntry>()
            };
            return WriteJsonAtomic(targetPath, SerializeLocalLearnedDb(db, false));
        }

        /// <summary>
        /// Create a new empty SilentSwitchDB.json.
        /// </summary>
        public static bool CreateEmptySilentSwitchDB(string targetPath)
        {
            var db = new SilentSwitchDB { Entries = new List<SilentSwitchEntry>() };
            return WriteJsonAtomic(targetPath, SerializeSilentSwitchDb(db, false));
        }

        // ------------------------------------------------------------------
        // Clear
        // ------------------------------------------------------------------

        /// <summary>
        /// Truncate LocalLearned.json to just the SchemaVersion=6 header (entries removed).
        /// </summary>
        public static bool ClearLocalLearned(string targetPath)
        {
            return WriteJsonAtomic(targetPath, SerializeLocalLearnedDb(new LocalLearnedDB
            {
                SchemaVersion = SchemaVersion,
                ExcludedRoots = new List<string>(),
                Entries = new List<LocalLearnedEntry>()
            }, false));
        }

        /// <summary>
        /// Truncate SilentSwitchDB.json to an empty entry list.
        /// </summary>
        public static bool ClearSilentSwitchDB(string targetPath)
        {
            return WriteJsonAtomic(targetPath, SerializeSilentSwitchDb(new SilentSwitchDB { Entries = new List<SilentSwitchEntry>() }, false));
        }
        // ------------------------------------------------------------------
        // Import
        // ------------------------------------------------------------------

        /// <summary>
        /// Merge entries from source into target LocalLearned.json.
        /// Conflict resolution is per-hash: a source entry whose Hash already exists in the
        /// target OVERWRITES the target entry; otherwise it is ADDED.
        /// </summary>
        public static ImportReport ImportLocalLearned(string sourcePath, string targetPath)
        {
            var report = new ImportReport();
            List<LocalLearnedEntry> source = ReadLocalLearnedEntries(sourcePath);
            report.Total = source == null ? 0 : source.Count;
            if (source == null) return report;

            LocalLearnedDB target = LoadLocalLearnedDb(targetPath);
            if (target.Entries == null) target.Entries = new List<LocalLearnedEntry>();

            var byHash = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < target.Entries.Count; i++)
            {
                var e = target.Entries[i];
                if (e == null || string.IsNullOrEmpty(e.Hash)) continue;
                if (!byHash.ContainsKey(e.Hash)) byHash[e.Hash] = i;
            }

            foreach (var entry in source)
            {
                if (entry == null) { report.Skipped++; continue; }
                if (string.IsNullOrEmpty(entry.Hash)) { report.Skipped++; continue; }
                int idx;
                if (byHash.TryGetValue(entry.Hash, out idx))
                {
                    target.Entries[idx] = entry;
                    report.Overwritten++;
                }
                else
                {
                    target.Entries.Add(entry);
                    byHash[entry.Hash] = target.Entries.Count - 1;
                    report.Added++;
                }
            }

            bool ok = WriteJsonAtomic(targetPath, SerializeLocalLearnedDb(target, false));
            if (!ok) report.Skipped = report.Total;
            return report;
        }

        /// <summary>
        /// Merge entries from source into target SilentSwitchDB.json.
        /// SilentSwitchEntry has no Hash, so conflict resolution is per-FileName:
        /// a source entry whose FileName already exists in the target OVERWRITES it.
        /// </summary>
        public static ImportReport ImportSilentSwitchDB(string sourcePath, string targetPath)
        {
            var report = new ImportReport();
            List<SilentSwitchEntry> source = ReadSilentSwitchEntries(sourcePath);
            report.Total = source == null ? 0 : source.Count;
            if (source == null) return report;

            SilentSwitchDB target = LoadSilentSwitchDb(targetPath);
            if (target.Entries == null) target.Entries = new List<SilentSwitchEntry>();

            var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < target.Entries.Count; i++)
            {
                var e = target.Entries[i];
                if (e == null || string.IsNullOrEmpty(e.FileName)) continue;
                if (!byName.ContainsKey(e.FileName)) byName[e.FileName] = i;
            }

            foreach (var entry in source)
            {
                if (entry == null) { report.Skipped++; continue; }
                if (string.IsNullOrEmpty(entry.FileName)) { report.Skipped++; continue; }
                int idx;
                if (byName.TryGetValue(entry.FileName, out idx))
                {
                    target.Entries[idx] = entry;
                    report.Overwritten++;
                }
                else
                {
                    target.Entries.Add(entry);
                    byName[entry.FileName] = target.Entries.Count - 1;
                    report.Added++;
                }
            }

            bool ok = WriteJsonAtomic(targetPath, SerializeSilentSwitchDb(target, false));
            if (!ok) report.Skipped = report.Total;
            return report;
        }
        // ------------------------------------------------------------------
        // Export
        // ------------------------------------------------------------------

        /// <summary>
        /// Export LocalLearned.json to JSON (canonical, indented, with schema doc comment)
        /// or CSV.
        /// </summary>
        public static bool ExportLocalLearned(string sourcePath, string targetPath, string format)
        {
            LocalLearnedDB db = LoadLocalLearnedDb(sourcePath);
            if (db == null) db = new LocalLearnedDB { SchemaVersion = SchemaVersion };
            if (IsCsv(targetPath)) return WriteCsvAtomic(targetPath, LocalLearnedToCsvRows(db));
            return WriteJsonAtomic(targetPath, SerializeLocalLearnedDb(db, true));
        }

        /// <summary>
        /// Export SilentSwitchDB.json to JSON (canonical, indented) or CSV.
        /// </summary>
        public static bool ExportSilentSwitchDB(string sourcePath, string targetPath, string format)
        {
            SilentSwitchDB db = LoadSilentSwitchDb(sourcePath);
            if (db == null) db = new SilentSwitchDB();
            if (IsCsv(targetPath)) return WriteCsvAtomic(targetPath, SilentSwitchToCsvRows(db));
            return WriteJsonAtomic(targetPath, SerializeSilentSwitchDb(db, true));
        }

        private static bool IsCsv(string path)
        {
            string ext = Path.GetExtension(path);
            return !string.IsNullOrEmpty(ext) && string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase);
        }
        // ------------------------------------------------------------------
        // Atomic write helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Write text to targetPath atomically: write to .tmp, then move over target
        /// (previous target is moved to .bak first). No partial writes.
        /// </summary>
        private static bool WriteFileAtomic(string targetPath, string text)
        {
            if (string.IsNullOrEmpty(targetPath)) return false;
            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                try { Directory.CreateDirectory(dir); }
                catch { return false; }
            }

            string tmpPath = targetPath + ".tmp";
            string bakPath = targetPath + ".bak";
            try
            {
                File.WriteAllText(tmpPath, text, Utf8NoBom);
                if (File.Exists(targetPath))
                {
                    try { File.Move(targetPath, bakPath); }
                    catch { /* best effort */ }
                }
                File.Move(tmpPath, targetPath);
                try { if (File.Exists(bakPath)) File.Delete(bakPath); } catch { }
                return true;
            }
            catch (Exception)
            {
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                return false;
            }
        }

        private static bool WriteJsonAtomic(string targetPath, string json)
        {
            return WriteFileAtomic(targetPath, json);
        }

        private static bool WriteCsvAtomic(string targetPath, List<string[]> rows)
        {
            var sb = new StringBuilder();
            sb.Append(CsvHeader);
            sb.Append("\r\n");
            if (rows != null)
            {
                foreach (string[] row in rows)
                {
                    if (row == null) continue;
                    for (int i = 0; i < row.Length; i++)
                    {
                        if (i > 0) sb.Append(",");
                        sb.Append(EscapeCsvField(row[i]));
                    }
                    sb.Append("\r\n");
                }
            }
            return WriteFileAtomic(targetPath, sb.ToString());
        }
        // ------------------------------------------------------------------
        // JSON load / serialize
        // ------------------------------------------------------------------

        private static LocalLearnedDB LoadLocalLearnedDb(string jsonPath)
        {
            var empty = new LocalLearnedDB { SchemaVersion = SchemaVersion, ExcludedRoots = new List<string>(), Entries = new List<LocalLearnedEntry>() };
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return empty;
                if (!File.Exists(jsonPath)) return empty;
                string json = File.ReadAllText(jsonPath, Utf8NoBom);
                if (string.IsNullOrEmpty(json)) return empty;
                LocalLearnedDB parsed;
                try { parsed = JsonConvert.DeserializeObject<LocalLearnedDB>(json); }
                catch { return empty; }
                if (parsed == null) return empty;
                if (parsed.Entries == null) parsed.Entries = new List<LocalLearnedEntry>();
                if (parsed.ExcludedRoots == null) parsed.ExcludedRoots = new List<string>();
                if (parsed.SchemaVersion == 0) parsed.SchemaVersion = SchemaVersion;
                return parsed;
            }
            catch { return empty; }
        }

        private static SilentSwitchDB LoadSilentSwitchDb(string jsonPath)
        {
            var empty = new SilentSwitchDB { Entries = new List<SilentSwitchEntry>() };
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return empty;
                if (!File.Exists(jsonPath)) return empty;
                string json = File.ReadAllText(jsonPath, Utf8NoBom);
                if (string.IsNullOrEmpty(json)) return empty;
                SilentSwitchDB parsed;
                try { parsed = JsonConvert.DeserializeObject<SilentSwitchDB>(json); }
                catch { return empty; }
                if (parsed == null) return empty;
                if (parsed.Entries == null) parsed.Entries = new List<SilentSwitchEntry>();
                return parsed;
            }
            catch { return empty; }
        }

        private static string SerializeLocalLearnedDb(LocalLearnedDB db, bool withSchemaComment)
        {
            string json = JsonConvert.SerializeObject(db, Formatting.Indented);
            if (!withSchemaComment) return json;
            string comment = " 1MoreClick L3 LocalLearned.db — SchemaVersion=" + SchemaVersion +
                " — local-learned scan entries; SourceCsv is pipe-separated; managed by SwitchDbManager.";
            return "/*" + comment + "*/\r\n" + json;
        }

        private static string SerializeSilentSwitchDb(SilentSwitchDB db, bool withSchemaComment)
        {
            string json = JsonConvert.SerializeObject(db, Formatting.Indented);
            if (!withSchemaComment) return json;
            string comment = " 1MoreClick L3 SilentSwitchDB.db — curated silent-switch entries; managed by SwitchDbManager.";
            return "/*" + comment + "*/\r\n" + json;
        }
        // ------------------------------------------------------------------
        // CSV: LocalLearned
        // ------------------------------------------------------------------

        private static List<string[]> LocalLearnedToCsvRows(LocalLearnedDB db)
        {
            var rows = new List<string[]>();
            if (db.Entries == null) return rows;
            foreach (var e in db.Entries)
            {
                if (e == null) continue;
                rows.Add(new string[]
                {
                    e.Hash ?? string.Empty,
                    e.AppKey ?? string.Empty,
                    e.SfxKind ?? string.Empty,
                    e.RiskTier ?? string.Empty,
                    e.SourceCsv ?? string.Empty,
                    e.VolumeLettersSeen ?? string.Empty,
                    e.Bucket ?? string.Empty,
                    e.Hits ?? string.Empty,
                    e.Verified ? "true" : "false",
                    e.CandidateSwitch ?? string.Empty
                });
            }
            return rows;
        }

        private static List<LocalLearnedEntry> ReadLocalLearnedEntries(string sourcePath)
        {
            var entries = new List<LocalLearnedEntry>();
            if (string.IsNullOrEmpty(sourcePath)) return entries;
            if (!File.Exists(sourcePath)) return entries;
            string ext = Path.GetExtension(sourcePath);
            if (string.Equals(ext, ".json", StringComparison.OrdinalIgnoreCase))
            {
                LocalLearnedDB db = LoadLocalLearnedDb(sourcePath);
                if (db.Entries != null)
                    foreach (var e in db.Entries) { if (e != null) entries.Add(e); }
            }
            else if (string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
            {
                ReadCsvLocalLearned(sourcePath, entries);
            }
            return entries;
        }

        private static void ReadCsvLocalLearned(string path, List<LocalLearnedEntry> entries)
        {
            try
            {
                string[] lines = File.ReadAllLines(path, Utf8NoBom);
                if (lines == null || lines.Length == 0) return;
                string[] header = ParseCsvLine(lines[0]).ToArray();
                int[] idx = MapCsvColumns(header);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    string[] fields = ParseCsvLine(lines[i]).ToArray();
                    bool allEmpty = true;
                    foreach (string f in fields) { if (!string.IsNullOrEmpty(f)) { allEmpty = false; break; } }
                    if (allEmpty) continue;
                    var e = new LocalLearnedEntry();
                    e.Hash = Get(fields, idx, "Hash");
                    e.AppKey = Get(fields, idx, "AppKey");
                    e.SfxKind = Get(fields, idx, "SfxKind");
                    e.RiskTier = Get(fields, idx, "RiskTier");
                    e.SourceCsv = Get(fields, idx, "SourceCsv");
                    e.VolumeLettersSeen = Get(fields, idx, "VolumeLettersSeen");
                    e.Bucket = Get(fields, idx, "Bucket");
                    e.Hits = Get(fields, idx, "Hits");
                    e.Verified = string.Equals(Get(fields, idx, "Verified"), "true", StringComparison.OrdinalIgnoreCase);
                    e.CandidateSwitch = Get(fields, idx, "Switch");
                    entries.Add(e);
                }
            }
            catch { }
        }
        // ------------------------------------------------------------------
        // CSV: SilentSwitchDB
        // ------------------------------------------------------------------

        private static List<string[]> SilentSwitchToCsvRows(SilentSwitchDB db)
        {
            var rows = new List<string[]>();
            if (db.Entries == null) return rows;
            foreach (var e in db.Entries)
            {
                if (e == null) continue;
                rows.Add(new string[]
                {
                    string.Empty,                              // Hash
                    e.FileName ?? string.Empty,                // AppKey (carries FileName)
                    string.Empty,                              // SfxKind
                    string.Empty,                              // RiskTier
                    string.Empty,                              // SourceCsv
                    string.Empty,                              // VolumeLettersSeen
                    string.Empty,                              // Bucket
                    string.Empty,                              // Hits
                    string.Empty,                              // Verified
                    e.SilentSwitch ?? string.Empty             // Switch
                });
            }
            return rows;
        }

        private static List<SilentSwitchEntry> ReadSilentSwitchEntries(string sourcePath)
        {
            var entries = new List<SilentSwitchEntry>();
            if (string.IsNullOrEmpty(sourcePath)) return entries;
            if (!File.Exists(sourcePath)) return entries;
            string ext = Path.GetExtension(sourcePath);
            if (string.Equals(ext, ".json", StringComparison.OrdinalIgnoreCase))
            {
                SilentSwitchDB db = LoadSilentSwitchDb(sourcePath);
                if (db.Entries != null)
                    foreach (var e in db.Entries) { if (e != null) entries.Add(e); }
            }
            else if (string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
            {
                ReadCsvSilentSwitch(sourcePath, entries);
            }
            return entries;
        }

        private static void ReadCsvSilentSwitch(string path, List<SilentSwitchEntry> entries)
        {
            try
            {
                string[] lines = File.ReadAllLines(path, Utf8NoBom);
                if (lines == null || lines.Length == 0) return;
                string[] header = ParseCsvLine(lines[0]).ToArray();
                int[] idx = MapCsvColumns(header);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    string[] fields = ParseCsvLine(lines[i]).ToArray();
                    bool allEmpty = true;
                    foreach (string f in fields) { if (!string.IsNullOrEmpty(f)) { allEmpty = false; break; } }
                    if (allEmpty) continue;
                    var e = new SilentSwitchEntry();
                    e.FileName = Get(fields, idx, "AppKey");   // FileName carried in AppKey column
                    e.SilentSwitch = Get(fields, idx, "Switch");
                    e.Notes = string.Empty;
                    entries.Add(e);
                }
            }
            catch { }
        }
        // ------------------------------------------------------------------
        // CSV helpers
        // ------------------------------------------------------------------

        private static int[] MapCsvColumns(string[] header)
        {
            string[] columns = CsvHeader.Split(new char[] { ',' });
            int[] idx = new int[columns.Length];
            for (int i = 0; i < idx.Length; i++) idx[i] = -1;
            for (int h = 0; h < header.Length; h++)
            {
                for (int c = 0; c < columns.Length; c++)
                {
                    if (idx[c] < 0 && string.Equals(header[h], columns[c], StringComparison.OrdinalIgnoreCase))
                        idx[c] = h;
                }
            }
            return idx;
        }

        private static string Get(string[] fields, int[] idx, string column)
        {
            string[] columns = CsvHeader.Split(new char[] { ',' });
            int colIndex = -1;
            for (int c = 0; c < columns.Length; c++)
            {
                if (string.Equals(columns[c], column, StringComparison.Ordinal)) { colIndex = c; break; }
            }
            if (colIndex < 0 || idx[colIndex] < 0 || idx[colIndex] >= fields.Length) return string.Empty;
            return fields[idx[colIndex]] ?? string.Empty;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var fields = new List<string>();
            if (line == null) { fields.Add(string.Empty); return fields; }
            int n = line.Length;
            int i = 0;
            bool wantField = true;
            bool justComma = false;
            while (i < n)
            {
                if (!wantField) break;
                bool quoted = (line[i] == '"');
                if (quoted)
                {
                    i++;
                    var sb = new StringBuilder();
                    while (i < n)
                    {
                        char c = line[i];
                        if (c == '"')
                        {
                            if (i + 1 < n && line[i + 1] == '"') { sb.Append('"'); i += 2; continue; }
                            i++; // closing quote
                            break;
                        }
                        sb.Append(c);
                        i++;
                    }
                    fields.Add(sb.ToString());
                    while (i < n && line[i] != ',') i++;
                    justComma = (i < n && line[i] == ',');
                    if (justComma) { i++; wantField = true; }
                    else { wantField = false; }
                }
                else
                {
                    int start = i;
                    while (i < n && line[i] != ',') i++;
                    fields.Add(line.Substring(start, i - start));
                    justComma = (i < n && line[i] == ',');
                    if (justComma) { i++; wantField = true; }
                    else { wantField = false; }
                }
            }
            if (justComma) fields.Add(string.Empty);
            return fields;
        }

        private static string EscapeCsvField(string field)
        {
            if (field == null) return string.Empty;
            if (field.IndexOfAny(new char[] { ',', '"', '\n', '\r' }) < 0) return field;
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
    }
}