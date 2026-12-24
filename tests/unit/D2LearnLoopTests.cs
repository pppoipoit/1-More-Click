// D2LearnLoopTests.cs — L7-fix-c: ADD-path learn-loop wiring tests.
// T1 tier gate: blocked bucket -> no hash, no resolver call, no write-back (file bytes unchanged).
// T2 write-back serialization: 4 concurrent ResolveWithHashAsync calls vs ONE temp learned-DB JSON
//     -> valid JSON, SchemaVersion still 6, exactly 4 entries (no lost writes, no corruption).
// T3 hash cache: same temp file hashed twice -> identical SHA256. SwitchHashCache exposes no hit
//     counter; hit-counting is not observable through public API and no public API is added for it.
// T4: SwitchHashCache.Clear() then re-hash the same temp file -> identical SHA256.
// All temp files live under %TEMP% only; the real Data\LocalLearned.json is never touched.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

// ========================================================================================
// T1 — tier gate (blocked bucket) precedes all I/O
// ========================================================================================
class LearnLoopTierGateTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    static bool ArraysEqual(byte[] a, byte[] b)
    {
        if (a == null || b == null) return a == b;
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "LearnLoopTierGateTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            SwitchHashCache.Clear();
            string jsonPath = Path.Combine(tempDir, "LocalLearned.json");
            var seed = new LocalLearnedEntry
            {
                FileName = "seed.exe",
                FullPath = @"C:\Installers\seed.exe",
                Family = "NSIS",
                ReadStatus = "Ok",
                Verified = false,
                CandidateSwitch = "/S",
                Hash = "seedhash",
                SizeBytes = 100,
                AppKey = string.Empty,
                Source = "learn",
                Bucket = "APP",
                RiskTier = "APP",
                Evidence = "runtime-detect:NSIS",
                DbMatch = "none",
                Confidence = string.Empty,
                IsInstallerCandidate = true,
                AutoUiScript = string.Empty,
                InstallShieldSubtype = string.Empty,
                Hits = string.Empty,
                VolumeLettersSeen = string.Empty,
                SourceCsv = string.Empty,
                SfxKind = string.Empty
            };
            Check("T1: seed write-back ok", SwitchResolver.LearnedDbWriter.AppendEntry(jsonPath, seed).Result);
            byte[] before = File.ReadAllBytes(jsonPath);

            string tempFile = Path.Combine(tempDir, "blocked_app.exe");
            File.WriteAllBytes(tempFile, new byte[] { 0x01, 0x02, 0x03 });

            var ctx = new SwitchDbContext
            {
                SilentSwitchDb = new SilentSwitchDB(),
                LocalLearnedDb = new LocalLearnedDB(),
                ChocolateyDb = new ChocolateySwitchDB(),
                DataFolder = tempDir
            };
            var rules = new SwitchRules();
            rules.TierRules["DANGER"] = "blocked";

            var result = SwitchResolver.ResolveWithHashAsync(
                "blocked_app.exe", tempFile, "appkey", "DANGER", ctx, rules, jsonPath, null).Result;

            Check("T1: tier-gate blocked -> MatchSource none", result.MatchSource == "none", "src=" + result.MatchSource);
            Check("T1: tier-gate blocked -> Switch null", result.Switch == null);
            Check("T1: tier-gate blocked -> reason risk-blocked tier=DANGER",
                !string.IsNullOrEmpty(result.Reason) && result.Reason.Contains("risk-blocked tier=DANGER"),
                "reason=" + (result.Reason ?? string.Empty));
            Check("T1: learned-DB bytes unchanged", ArraysEqual(before, File.ReadAllBytes(jsonPath)));
            Check("T1: no .tmp leftover", !File.Exists(jsonPath + ".tmp"));
            Check("T1: hash cache untouched (no hashing happened)", SwitchHashCache.Count == 0, "count=" + SwitchHashCache.Count);

            Console.WriteLine();
            Console.WriteLine(fails == 0 ? "LearnLoopTierGateTests: ALL PASS" : "LearnLoopTierGateTests: " + fails + " FAILURES");
            return fails == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }
}

// ========================================================================================
// T2 — write-back serialization: 4 concurrent calls vs ONE temp learned-DB JSON
// ========================================================================================
class LearnLoopWritebackSerializationTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "LearnLoopWritebackSerializationTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            SwitchHashCache.Clear();
            string jsonPath = Path.Combine(tempDir, "LocalLearned_concurrent.json");
            File.WriteAllText(jsonPath, "{ \"SchemaVersion\": 6, \"Entries\": [] }", Encoding.UTF8);

            string[] files = new string[4];
            for (int i = 0; i < 4; i++)
            {
                files[i] = Path.Combine(tempDir, "learn_serial_" + i + ".exe");
                // non-PE bytes: detector yields no family; write-back still runs with Family=Unknown
                File.WriteAllBytes(files[i], new byte[] { 0x01, 0x02, 0x03, 0x04 });
            }

            var rules = new SwitchRules();
            rules.TierRules["APP"] = "conditional";

            Task<SwitchLookupResult>[] tasks = new Task<SwitchLookupResult>[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var ctx = new SwitchDbContext
                {
                    SilentSwitchDb = new SilentSwitchDB(),
                    LocalLearnedDb = new LocalLearnedDB(),
                    ChocolateyDb = new ChocolateySwitchDB(),
                    DataFolder = tempDir
                };
                tasks[idx] = SwitchResolver.ResolveWithHashAsync(
                    Path.GetFileName(files[idx]), files[idx], "appkey" + idx, "APP", ctx, rules, jsonPath, null);
            }

            Task.WaitAll(tasks);

            bool anyFault = false;
            for (int i = 0; i < 4; i++)
            {
                bool finished = tasks[i].IsCompleted && !tasks[i].IsFaulted && !tasks[i].IsCanceled;
                anyFault = anyFault || !finished;
                Check("T2: call " + i + " completed without fault", finished,
                    tasks[i].IsFaulted ? (tasks[i].Exception != null ? tasks[i].Exception.Message : "faulted") : "");
                if (finished)
                {
                    var r = tasks[i].Result;
                    Check("T2: call " + i + " write-back learned (Verified=false)",
                        r.MatchSource == "learned" && r.Switch == null && r.Reason == "written-back unverified",
                        "src=" + r.MatchSource + " sw=" + (r.Switch ?? "null") + " reason=" + (r.Reason ?? "null"));
                }
            }

            Check("T2: no .tmp leftover", !File.Exists(jsonPath + ".tmp"));
            string content = File.ReadAllText(jsonPath);
            LocalLearnedDB db = null;
            Check("T2: file is valid JSON", TryParseJson(content, out db));
            Check("T2: SchemaVersion still 6", db != null && db.SchemaVersion == 6, db != null ? db.SchemaVersion.ToString() : "null");
            Check("T2: exactly 4 new entries (no lost writes)", db != null && db.Entries != null && db.Entries.Count == 4,
                "count=" + (db != null && db.Entries != null ? db.Entries.Count.ToString() : "null"));
            if (db != null && db.Entries != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Check("T2: entry present " + Path.GetFileName(files[i]),
                        db.Entries.Exists(e => e != null && string.Equals(e.FileName, Path.GetFileName(files[i]), StringComparison.OrdinalIgnoreCase)));
                }
                Check("T2: entries carry SHA256 hashes",
                    db.Entries.TrueForAll(e => e != null && !string.IsNullOrEmpty(e.Hash) && e.Hash.Length == 64));
                Check("T2: entries are Verified=false (learned, not verified)",
                    db.Entries.TrueForAll(e => e != null && e.Verified == false));
            }

            Console.WriteLine();
            Console.WriteLine(fails == 0 ? "LearnLoopWritebackSerializationTests: ALL PASS" : "LearnLoopWritebackSerializationTests: " + fails + " FAILURES");
            return fails == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    static bool TryParseJson(string content, out LocalLearnedDB db)
    {
        db = null;
        try
        {
            db = Newtonsoft.Json.JsonConvert.DeserializeObject<LocalLearnedDB>(content);
            return db != null;
        }
        catch
        {
            return false;
        }
    }
}
// ========================================================================================
// T3 — hash cache: identical SHA256 on repeated hash of the same temp file
//      SwitchHashCache exposes no hit counter; hit-counting is not observable and no public
//      API is added just for it.
// ========================================================================================
class LearnLoopHashCacheHitTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "LearnLoopHashCacheHitTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            SwitchHashCache.Clear();
            string path = Path.Combine(tempDir, "hash_hit_test.bin");
            File.WriteAllBytes(path, Encoding.UTF8.GetBytes("hash-hit-test-content-1234567890"));

            string h1 = SwitchHashCache.GetHashAsync(path).Result;
            string h2 = SwitchHashCache.GetHashAsync(path).Result;

            Check("T3: first hash is SHA256 (64 hex chars)", h1 != null && h1.Length == 64, "len=" + (h1 != null ? h1.Length : -1));
            Check("T3: identical SHA256 on repeated hash (cache hit)", h1 == h2, "h1=" + h1 + " h2=" + h2);
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }

        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "LearnLoopHashCacheHitTests: ALL PASS" : "LearnLoopHashCacheHitTests: " + fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }
}

// ========================================================================================
// T4 — SwitchHashCache.Clear() then re-hash the same temp file returns identical SHA256
// ========================================================================================
class LearnLoopHashCacheClearTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "LearnLoopHashCacheClearTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            SwitchHashCache.Clear();
            string path = Path.Combine(tempDir, "hash_clear_test.bin");
            File.WriteAllBytes(path, Encoding.UTF8.GetBytes("hash-clear-test-content-abcdef"));

            string h1 = SwitchHashCache.GetHashAsync(path).Result;
            SwitchHashCache.Clear();
            string h2 = SwitchHashCache.GetHashAsync(path).Result;

            Check("T4: hash after Clear identical to pre-Clear hash", h1 == h2 && h1.Length == 64, "h1=" + h1 + " h2=" + h2);
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }

        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "LearnLoopHashCacheClearTests: ALL PASS" : "LearnLoopHashCacheClearTests: " + fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }
}