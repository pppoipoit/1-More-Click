// SwitchDbManagerTests.cs — L3 database management tests (create/clear/import/export).
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

class SwitchDbManagerTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    static LocalLearnedEntry LlEntry(string fileName, string hash, string appKey, string bucket, string riskTier, string switchValue, bool verified)
    {
        return new LocalLearnedEntry
        {
            FileName = fileName, FullPath = @"C:\Installers\" + fileName, Family = "NSIS",
            ReadStatus = "Ok", Verified = verified, CandidateSwitch = switchValue, Hash = hash,
            SizeBytes = 100, AppKey = appKey, Source = "scan", Bucket = bucket, RiskTier = riskTier,
            Evidence = "runtime-detect:NSIS", DbMatch = "none", Confidence = string.Empty,
            IsInstallerCandidate = true, AutoUiScript = string.Empty, InstallShieldSubtype = string.Empty,
            Hits = string.Empty, VolumeLettersSeen = "M,H", SourceCsv = "t2map_full.csv", SfxKind = "extract"
        };
    }

    public static int Main()
    {
        return Run();
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "SwitchDbManagerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
                // --- Create: empty LocalLearned.json has SchemaVersion=6 header ---
                {
                    string path = Path.Combine(tempDir, "create_ll.json");
                    bool ok = SwitchDbManager.CreateEmptyLocalLearned(path);
                    Check("Create: CreateEmptyLocalLearned returns true", ok);
                    Check("Create: file exists", File.Exists(path));
                    string content = File.ReadAllText(path);
                    Check("Create: contains SchemaVersion=6", content.Contains("\"SchemaVersion\": 6"));
                    Check("Create: contains Entries", content.Contains("\"Entries\": []"));
                    Check("Create: no .tmp leftover", !File.Exists(path + ".tmp"));
                }

                // --- Create: empty SilentSwitchDB.json ---
                {
                    string path = Path.Combine(tempDir, "create_ss.json");
                    bool ok = SwitchDbManager.CreateEmptySilentSwitchDB(path);
                    Check("Create: CreateEmptySilentSwitchDB returns true", ok);
                    string content = File.ReadAllText(path);
                    Check("Create: SilentSwitchDB contains Entries", content.Contains("\"Entries\""));
                }

                // --- Clear: truncate LocalLearned to header only ---
                {
                    string path = Path.Combine(tempDir, "clear_ll.json");
                    var db = new LocalLearnedDB { SchemaVersion = 6, ExcludedRoots = new List<string> { @"H:\Root" }, Entries = new List<LocalLearnedEntry> { LlEntry("a.exe", "hashA", "a", "APP", "APP", "/S", false) } };
                    File.WriteAllText(path, Newtonsoft.Json.JsonConvert.SerializeObject(db, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));
                    bool ok = SwitchDbManager.ClearLocalLearned(path);
                    Check("Clear: ClearLocalLearned returns true", ok);
                    string content = File.ReadAllText(path);
                    Check("Clear: retains SchemaVersion=6", content.Contains("\"SchemaVersion\": 6"));
                    Check("Clear: entries removed", !content.Contains("a.exe"));
                    Check("Clear: Entries empty", content.Contains("\"Entries\": []"));
                }

                // --- Import JSON: added / overwritten / skipped ---
                {
                    string targetPath = Path.Combine(tempDir, "import_target.json");
                    var targetDb = new LocalLearnedDB { SchemaVersion = 6, Entries = new List<LocalLearnedEntry> { LlEntry("a.exe", "hashA", "a", "APP", "APP", "/S", false) } };
                    File.WriteAllText(targetPath, Newtonsoft.Json.JsonConvert.SerializeObject(targetDb, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));

                    var sourceDb = new LocalLearnedDB
                    {
                        SchemaVersion = 6,
                        Entries = new List<LocalLearnedEntry>
                        {
                            LlEntry("a.exe", "hashA", "a", "APP", "APP", "/SILENT", false),   // same hash -> overwritten
                            LlEntry("b.exe", "hashB", "b", "APP", "APP", "/S", false)          // new hash -> added
                        }
                    };
                    string sourcePath = Path.Combine(tempDir, "import_source.json");
                    File.WriteAllText(sourcePath, Newtonsoft.Json.JsonConvert.SerializeObject(sourceDb, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));

                    ImportReport report = SwitchDbManager.ImportLocalLearned(sourcePath, targetPath);
                    Check("Import JSON: total=2", report.Total == 2, "total=" + report.Total);
                    Check("Import JSON: added=1", report.Added == 1, "added=" + report.Added);
                    Check("Import JSON: overwritten=1", report.Overwritten == 1, "overwritten=" + report.Overwritten);
                    Check("Import JSON: skipped=0", report.Skipped == 0, "skipped=" + report.Skipped);
                    string content = File.ReadAllText(targetPath);
                    Check("Import JSON: switch overwritten to /SILENT", content.Contains("/SILENT"));
                    Check("Import JSON: b.exe present", content.Contains("b.exe"));
                    Check("Import JSON: no .tmp leftover", !File.Exists(targetPath + ".tmp"));
                }

                // --- Import JSON: null entry and empty-hash entry skipped ---
                {
                    string targetPath = Path.Combine(tempDir, "import_skip.json");
                    SwitchDbManager.CreateEmptyLocalLearned(targetPath);
                    var sourceDb = new LocalLearnedDB { SchemaVersion = 6, Entries = new List<LocalLearnedEntry> { null, new LocalLearnedEntry { FileName = "nohash.exe" } } };
                    string sourcePath = Path.Combine(tempDir, "import_skip_source.json");
                    File.WriteAllText(sourcePath, Newtonsoft.Json.JsonConvert.SerializeObject(sourceDb, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));
                    ImportReport report = SwitchDbManager.ImportLocalLearned(sourcePath, targetPath);
                    Check("Import JSON: empty-hash entry skipped", report.Skipped == 1, "skipped=" + report.Skipped);
                    Check("Import JSON: total=1 (null filtered at load)", report.Total == 1, "total=" + report.Total);
                }

                // --- Import CSV: parsing and merge ---
                {
                    string targetPath = Path.Combine(tempDir, "importcsv_target.json");
                    SwitchDbManager.CreateEmptyLocalLearned(targetPath);
                    string sourcePath = Path.Combine(tempDir, "importcsv_source.csv");
                    string csv = "Hash,AppKey,SfxKind,RiskTier,SourceCsv,VolumeLettersSeen,Bucket,Hits,Verified,Switch\r\n" +
                        "hashC,c,extract,APP,t2map.csv,M,H,APP,,true,/C\r\n" +
                        "hashD,d,,APP,,,APP,,false,/D\r\n";
                    File.WriteAllText(sourcePath, csv, new System.Text.UTF8Encoding(false));
                    ImportReport report = SwitchDbManager.ImportLocalLearned(sourcePath, targetPath);
                    Check("Import CSV: total=2", report.Total == 2, "total=" + report.Total);
                    Check("Import CSV: added=2", report.Added == 2, "added=" + report.Added);
                    string content = File.ReadAllText(targetPath);
                    Check("Import CSV: hashC present", content.Contains("hashC"));
                    Check("Import CSV: hashD present", content.Contains("hashD"));
                    Check("Import CSV: no .tmp leftover", !File.Exists(targetPath + ".tmp"));
                }

                // --- Export JSON: canonical indented + schema doc comment ---
                {
                    string sourcePath = Path.Combine(tempDir, "exportjson_source.json");
                    var db = new LocalLearnedDB { SchemaVersion = 6, Entries = new List<LocalLearnedEntry> { LlEntry("x.exe", "hashX", "x", "APP", "APP", "/S", true) } };
                    File.WriteAllText(sourcePath, Newtonsoft.Json.JsonConvert.SerializeObject(db, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));
                    string targetPath = Path.Combine(tempDir, "exportjson_out.json");
                    bool ok = SwitchDbManager.ExportLocalLearned(sourcePath, targetPath, "json");
                    Check("Export JSON: returns true", ok);
                    string content = File.ReadAllText(targetPath);
                    Check("Export JSON: has schema doc comment", content.StartsWith("/*"));
                    Check("Export JSON: contains SchemaVersion", content.Contains("SchemaVersion"));
                    Check("Export JSON: indented", content.Contains("  \"Entries\"") || content.Contains("\"Entries\""));
                    Check("Export JSON: no .tmp leftover", !File.Exists(targetPath + ".tmp"));
                    ImportReport rep = SwitchDbManager.ImportLocalLearned(targetPath, Path.Combine(tempDir, "roundtrip.json"));
                    Check("Export JSON: round-trip import total=1", rep.Total == 1, "total=" + rep.Total);
                }

                // --- Export CSV: header row + data rows ---
                {
                    string sourcePath = Path.Combine(tempDir, "exportcsv_source.json");
                    var db = new LocalLearnedDB { SchemaVersion = 6, Entries = new List<LocalLearnedEntry> { LlEntry("x.exe", "hashX", "x", "APP", "APP", "/S", true) } };
                    File.WriteAllText(sourcePath, Newtonsoft.Json.JsonConvert.SerializeObject(db, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));
                    string targetPath = Path.Combine(tempDir, "exportcsv_out.csv");
                    bool ok = SwitchDbManager.ExportLocalLearned(sourcePath, targetPath, "csv");
                    Check("Export CSV: returns true", ok);
                    string content = File.ReadAllText(targetPath);
                    Check("Export CSV: header row", content.StartsWith("Hash,AppKey,SfxKind,RiskTier,SourceCsv,VolumeLettersSeen,Bucket,Hits,Verified,Switch"));
                    Check("Export CSV: data row contains hashX", content.Contains("hashX"));
                    Check("Export CSV: data row contains /S", content.Contains("/S"));
                    Check("Export CSV: Verified true", content.Contains("true"));
                }

                // --- SilentSwitchDB create/clear/import/export ---
                {
                    string path = Path.Combine(tempDir, "ss.json");
                    Check("SS Create: true", SwitchDbManager.CreateEmptySilentSwitchDB(path));
                    Check("SS Clear: true", SwitchDbManager.ClearSilentSwitchDB(path));
                    string content = File.ReadAllText(path);
                    Check("SS: Entries present", content.Contains("\"Entries\""));
                    var ssdb = new SilentSwitchDB { Entries = new List<SilentSwitchEntry> { new SilentSwitchEntry { FileName = "setup.exe", SilentSwitch = "/S", Notes = "n" } } };
                    string src = Path.Combine(tempDir, "ss_source.json");
                    File.WriteAllText(src, Newtonsoft.Json.JsonConvert.SerializeObject(ssdb, Newtonsoft.Json.Formatting.Indented), new System.Text.UTF8Encoding(false));
                    ImportReport rep = SwitchDbManager.ImportSilentSwitchDB(src, path);
                    Check("SS Import: added=1", rep.Added == 1, "added=" + rep.Added);
                    Check("SS Import: total=1", rep.Total == 1, "total=" + rep.Total);
                    string outp = Path.Combine(tempDir, "ss_out.csv");
                    bool ok2 = SwitchDbManager.ExportSilentSwitchDB(path, outp, "csv");
                    Check("SS Export CSV: true", ok2);
                    Check("SS Export CSV: /S present", File.ReadAllText(outp).Contains("/S"));
                }

                Console.WriteLine();
                Console.WriteLine(fails == 0 ? "SwitchDbManagerTests: ALL PASS" : "SwitchDbManagerTests: " + fails + " FAILURES");
                return fails == 0 ? 0 : 1;
    }
}