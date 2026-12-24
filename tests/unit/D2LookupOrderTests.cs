// D2LookupOrderTests.cs — D2 6-step lookup order priority tests.
// Verifies strict priority: hash > curated > learned-name > runtime-detect > rules > write-back.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

class D2LookupOrderTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    static void AppendAllBytes(string path, byte[] bytes)
    {
        using (var fs = new FileStream(path, FileMode.Append, FileAccess.Write))
        {
            fs.Write(bytes, 0, bytes.Length);
        }
    }

    static byte[] BuildPeWithOverlay(byte[] overlaySig)
    {
        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write(new byte[] { 0x4D, 0x5A });
            bw.Write(new byte[0x3C - 2]);
            bw.Write((uint)0x80);
            bw.Write(new byte[0x80 - ms.Position]);
            bw.Write(new byte[] { 0x50, 0x45, 0x00, 0x00 });
            bw.Write((ushort)0x14C);
            bw.Write((ushort)1);
            bw.Write((uint)0);
            bw.Write((uint)0);
            bw.Write((uint)0);
            bw.Write((ushort)0x60);
            bw.Write(new byte[0x60]);
            bw.Write(System.Text.Encoding.ASCII.GetBytes(".text\0\0\0"));
            bw.Write((uint)0x100);
            bw.Write((uint)0x1000);
            bw.Write((uint)0x100);
            bw.Write((uint)0x200);
            bw.Write(new byte[20]);
            bw.Write(overlaySig);
            return ms.ToArray();
        }
    }

    static SilentSwitchDB MakeSsDb(params (string FileName, string SilentSwitch, string Notes)[] entries)
    {
        var db = new SilentSwitchDB();
        foreach (var e in entries)
            db.Entries.Add(new SilentSwitchEntry { FileName = e.FileName, SilentSwitch = e.SilentSwitch, Notes = e.Notes });
        return db;
    }

    static LocalLearnedDB MakeLlDb(params (string FileName, string Family, string ReadStatus, bool Verified, string CandidateSwitch, string Hash)[] entries)
    {
        var db = new LocalLearnedDB();
        foreach (var e in entries)
            db.Entries.Add(new LocalLearnedEntry
            {
                FileName = e.FileName,
                Family = e.Family,
                ReadStatus = e.ReadStatus,
                Verified = e.Verified,
                CandidateSwitch = e.CandidateSwitch ?? string.Empty,
                Hash = e.Hash ?? string.Empty
            });
        return db;
    }

    static SwitchDbContext MakeCtx(SilentSwitchDB ss, LocalLearnedDB ll)
    {
        return new SwitchDbContext
        {
            SilentSwitchDb = ss ?? new SilentSwitchDB(),
            LocalLearnedDb = ll ?? new LocalLearnedDB(),
            ChocolateyDb = new ChocolateySwitchDB(),
            DataFolder = string.Empty
        };
    }

    static SwitchRules MakeRules(params (string family, string sw)[] switches)
    {
        var r = new SwitchRules();
        if (switches != null)
            foreach (var s in switches) r.FamilySwitches[s.family] = s.sw;
        return r;
    }

    static int Main()
    {
        int totalFails = 0;

        Console.WriteLine("=== D2 Learn Loop Tests ===");
        Console.WriteLine();

        totalFails += SwitchHashCacheTests.Run();
        Console.WriteLine();
        totalFails += PureBinaryFamilyDetectorTests.Run();
        Console.WriteLine();
        totalFails += LearnedDbWriterTests.Run();
        Console.WriteLine();
        // L7-fix-c: ADD-path learn-loop wiring tests (T1-T4)
        totalFails += LearnLoopTierGateTests.Run();
        Console.WriteLine();
        totalFails += LearnLoopWritebackSerializationTests.Run();
        Console.WriteLine();
        totalFails += LearnLoopHashCacheHitTests.Run();
        Console.WriteLine();
        totalFails += LearnLoopHashCacheClearTests.Run();
        Console.WriteLine();
        totalFails += RunLookupOrderTests();
        Console.WriteLine();

        Console.WriteLine("=== TOTAL: " + (totalFails == 0 ? "ALL PASS" : totalFails + " FAILURES") + " ===");
        return totalFails == 0 ? 0 : 1;
    }

    static int RunLookupOrderTests()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "D2LookupOrderTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // D2 Step 1: Hash match takes priority over everything
            {
                SwitchHashCache.Clear();
                string tempFile = Path.Combine(tempDir, "hash_priority_test.exe");
                File.WriteAllBytes(tempFile, new byte[] { 0x01, 0x02, 0x03 });
                string hash = SwitchHashCache.GetHashAsync(tempFile).Result;

                var ll = MakeLlDb(("hash_priority_test.exe", "Known", "Ok", true, "/from-hash", hash));
                var ss = MakeSsDb(("hash_priority_test.exe", "/from-ss", "curated"));
                var ctx = MakeCtx(ss, ll);

                var rules = MakeRules(("nsis", "/S"));
                rules.TierRules["APP"] = "conditional";

                var jsonPath = Path.Combine(tempDir, "LocalLearned_hash_priority.json");
                var result = SwitchResolver.ResolveWithHashAsync(
                    "hash_priority_test.exe", tempFile, "appkey", "APP", ctx, rules, jsonPath).Result;

                Check("D2 step1: hash match beats curated", result.MatchSource == "hash" && result.Switch == "/from-hash",
                    "src=" + result.MatchSource + " sw=" + result.Switch);
            }

            // D2 Step 2: Curated SilentSwitchDB beats learned-name
            {
                var ll = MakeLlDb(("curated_beats_learned.exe", "Known", "Ok", true, "/from-learned", ""));
                var ss = MakeSsDb(("curated_beats_learned.exe", "/from-ss", "curated"));
                var ctx = MakeCtx(ss, ll);

                var rules = MakeRules(("nsis", "/S"));
                rules.TierRules["APP"] = "conditional";

                var result = SwitchResolver.ResolveWithHashAsync(
                    "curated_beats_learned.exe", null, "appkey", "APP", ctx, rules, null).Result;

                Check("D2 step2: curated beats learned-name", result.MatchSource == "ss" && result.Switch == "/from-ss",
                    "src=" + result.MatchSource + " sw=" + result.Switch);
            }

            // D2 Step 3: LocalLearned name match beats runtime detect
            {
                var ll = MakeLlDb(("name_match_beats_runtime.exe", "Known", "Ok", true, "/from-learned-name", ""));
                var ss = new SilentSwitchDB(); // empty
                var ctx = MakeCtx(ss, ll);

                var rules = MakeRules(("nsis", "/S"));
                rules.TierRules["APP"] = "conditional";

                var result = SwitchResolver.ResolveWithHashAsync(
                    "name_match_beats_runtime.exe", null, "appkey", "APP", ctx, rules, null).Result;

                Check("D2 step3: learned-name beats runtime/rules", result.MatchSource == "learned" && result.Switch == "/from-learned-name",
                    "src=" + result.MatchSource + " sw=" + result.Switch);
            }

            // D2 Step 4: Runtime family detect + rules switch
            {
                SwitchHashCache.Clear();
                string tempFile = Path.Combine(tempDir, "runtime_detect_test.exe");
                File.WriteAllBytes(tempFile, BuildPeWithOverlay(System.Text.Encoding.ASCII.GetBytes("NullsoftInst")));

                var ll = new LocalLearnedDB();
                var ss = new SilentSwitchDB();
                var ctx = MakeCtx(ss, ll);

                var rules = MakeRules(("nsis", "/S"));
                rules.TierRules["APP"] = "conditional";

                var jsonPath = Path.Combine(tempDir, "LocalLearned_runtime.json");
                var result = SwitchResolver.ResolveWithHashAsync(
                    "runtime_detect_test.exe", tempFile, "appkey", "APP", ctx, rules, jsonPath).Result;

                Check("D2 step4: runtime-detect NSIS + rules /S", result.Family == "NSIS" && result.MatchSource == "rules" && result.Switch == "/S",
                    "fam=" + result.Family + " src=" + result.MatchSource + " sw=" + result.Switch);
            }

            // D2 Step 5: SwitchRules family switch (InstallShield)
            {
                SwitchHashCache.Clear();
                string tempFile = Path.Combine(tempDir, "rules_switch_test.exe");
                File.WriteAllBytes(tempFile, BuildPeWithOverlay(System.Text.Encoding.ASCII.GetBytes("ISSELFREG")));

                var ll = new LocalLearnedDB();
                var ss = new SilentSwitchDB();
                var ctx = MakeCtx(ss, ll);

                var rules = MakeRules(("installshield", "/s"));
                rules.TierRules["APP"] = "conditional";

                var jsonPath = Path.Combine(tempDir, "LocalLearned_rules.json");
                var result = SwitchResolver.ResolveWithHashAsync(
                    "rules_switch_test.exe", tempFile, "appkey", "APP", ctx, rules, jsonPath).Result;

                Check("D2 step5: rules family switch InstallShield -> /s", result.MatchSource == "rules" && result.Switch == "/s" && result.Family == "InstallShield",
                    "src=" + result.MatchSource + " sw=" + result.Switch + " fam=" + result.Family);
            }

            // D2 Step 6: Write-back new entry with Verified=false
            {
                SwitchHashCache.Clear();
                string tempFile = Path.Combine(tempDir, "writeback_test.exe");
                File.WriteAllBytes(tempFile, new byte[] { 0xAA, 0xBB, 0xCC });

                var ll = new LocalLearnedDB();
                var ss = new SilentSwitchDB();
                var ctx = MakeCtx(ss, ll);

                var rules = new SwitchRules();
                rules.TierRules["APP"] = "conditional";

                var jsonPath = Path.Combine(tempDir, "LocalLearned_writeback.json");
                var result = SwitchResolver.ResolveWithHashAsync(
                    "writeback_test.exe", tempFile, "appkey", "APP", ctx, rules, jsonPath).Result;

                Check("D2 step6: write-back Verified=false", result.MatchSource == "learned" && result.Switch == null && result.Reason == "written-back unverified",
                    "src=" + result.MatchSource + " sw=" + result.Switch + " reason=" + result.Reason);

                Check("D2 step6: write-back file exists", File.Exists(jsonPath));
                string content = File.ReadAllText(jsonPath);
                Check("D2 step6: entry has Verified=false", content.Contains("\"Verified\": false") || content.Contains("\"Verified\":false"));
                Check("D2 step6: no .tmp leftover", !File.Exists(jsonPath + ".tmp"));
            }

            // D2: Tier gate blocks before any switch
            {
                var ll = MakeLlDb(("blocked.exe", "Known", "Ok", true, "/silent", ""));
                var ss = new SilentSwitchDB();
                var ctx = MakeCtx(ss, ll);

                var rules = MakeRules(("nsis", "/S"));
                rules.TierRules["DANGER"] = "blocked";

                var result = SwitchResolver.ResolveWithHashAsync(
                    "blocked.exe", null, "appkey", "DANGER", ctx, rules, null).Result;

                Check("D2: tier gate blocks (DANGER)", result.MatchSource == "none" && result.Switch == null && result.Reason != null && result.Reason.Contains("risk-blocked tier=DANGER"),
                    "src=" + result.MatchSource + " reason=" + result.Reason);
            }

            Console.WriteLine();
            Console.WriteLine(fails == 0
                ? "D2LookupOrderTests: ALL PASS"
                : "D2LookupOrderTests: " + fails + " FAILURES");
            return fails == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }
}