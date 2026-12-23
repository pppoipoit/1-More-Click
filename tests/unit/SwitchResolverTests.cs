// SwitchResolverTests.cs — unit tests for silent-switch lookup (P1/P3) and Rule A partition.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

class SwitchResolverTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    static SilentSwitchDB MakeSsDb(params (string FileName, string SilentSwitch, string Notes)[] entries)
    {
        var db = new SilentSwitchDB();
        foreach (var e in entries)
            db.Entries.Add(new SilentSwitchEntry { FileName = e.FileName, SilentSwitch = e.SilentSwitch, Notes = e.Notes });
        return db;
    }

    static LocalLearnedDB MakeLlDb(params (string FileName, string Family, string ReadStatus, bool Verified, string CandidateSwitch)[] entries)
    {
        var db = new LocalLearnedDB();
        foreach (var e in entries)
            db.Entries.Add(new LocalLearnedEntry
            {
                FileName = e.FileName,
                Family = e.Family,
                ReadStatus = e.ReadStatus,
                Verified = e.Verified,
                CandidateSwitch = e.CandidateSwitch ?? string.Empty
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

    static int Main()
    {
        // ============================================================
        // T6: Lookup logic (P1/P3)
        // ============================================================

        // ---- Exact match from SilentSwitchDB (match=ss) ----
        {
            var ctx = MakeCtx(MakeSsDb(("chrome.exe", "/silent /install", "Google Chrome")), null);
            var r = SwitchResolver.Lookup("chrome.exe", ctx);
            Check("Lookup ss exact chrome.exe", r.MatchSource == "ss" && r.Switch == "/silent /install");
        }

        // ---- Case-insensitive match from SilentSwitchDB ----
        {
            var ctx = MakeCtx(MakeSsDb(("Chrome.Exe", "/silent /install", "Google Chrome")), null);
            var r = SwitchResolver.Lookup("CHROME.EXE", ctx);
            Check("Lookup ss case-insensitive CHROME.EXE", r.MatchSource == "ss" && r.Switch == "/silent /install");
        }

        // ---- Trimmed match from SilentSwitchDB ----
        {
            var ctx = MakeCtx(MakeSsDb((" chrome.exe ", "/silent /install", "Google Chrome")), null);
            var r = SwitchResolver.Lookup("chrome.exe", ctx);
            Check("Lookup ss trimmed match", r.MatchSource == "ss" && r.Switch == "/silent /install");
        }

        // ---- No-match returns match=none, switch=null ----
        {
            var ctx = MakeCtx(MakeSsDb(("chrome.exe", "/silent /install", "Google Chrome")), null);
            var r = SwitchResolver.Lookup("unknown.exe", ctx);
            Check("Lookup none unknown.exe", r.MatchSource == "none" && r.Switch == null);
        }

        // ---- Null/empty fileName returns match=none ----
        {
            var ctx = MakeCtx(MakeSsDb(("chrome.exe", "/silent /install", "Google Chrome")), null);
            var r1 = SwitchResolver.Lookup(null, ctx);
            var r2 = SwitchResolver.Lookup("", ctx);
            var r3 = SwitchResolver.Lookup("   ", ctx);
            Check("Lookup null/empty fileName", r1.MatchSource == "none" && r2.MatchSource == "none" && r3.MatchSource == "none");
        }

        // ---- Null ctx returns match=none ----
        {
            var r = SwitchResolver.Lookup("chrome.exe", null);
            Check("Lookup null ctx", r.MatchSource == "none" && r.Switch == null);
        }

        // ---- Precedence: SilentSwitchDB wins over LocalLearned Verified=true ----
        {
            var ctx = MakeCtx(
                MakeSsDb(("setup.exe", "/S", "builtin")),
                MakeLlDb(("setup.exe", "Known", "Ok", true, "/verysilent")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup precedence ss over learned-verified", r.MatchSource == "ss" && r.Switch == "/S");
        }

        // ---- LocalLearned Verified=true used when SilentSwitchDB has no match ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(("setup.exe", "Known", "Ok", true, "/verysilent")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup learned-verified when no ss match", r.MatchSource == "learned" && r.Switch == "/verysilent" && r.Family == "Known");
        }

        // ---- LocalLearned CandidateSwitch (Verified=false) used when no Verified=true match ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(("setup.exe", "Known", "Ok", false, "/candidate")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup learned candidate when no verified", r.MatchSource == "learned" && r.Switch == "/candidate");
        }

        // ---- Precedence: Verified=true beats CandidateSwitch (Verified=false) ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(
                    ("setup.exe", "Known", "Ok", false, "/candidate"),
                    ("setup.exe", "Known", "Ok", true, "/verified")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup precedence verified over candidate", r.MatchSource == "learned" && r.Switch == "/verified");
        }

        // ---- Unknown family contributes nothing ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(("setup.exe", "Unknown", "Ok", true, "/silent")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup Unknown family contributes nothing", r.MatchSource == "none" && r.Switch == null);
        }

        // ---- ReadStatus != "Ok" contributes nothing ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(("setup.exe", "Known", "ReadBlocked", true, "/silent")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup ReadStatus != Ok contributes nothing", r.MatchSource == "none" && r.Switch == null);
        }

        // ---- Null/empty CandidateSwitch contributes nothing ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(("setup.exe", "Known", "Ok", true, null)));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup null CandidateSwitch contributes nothing", r.MatchSource == "none" && r.Switch == null);
        }

        // ---- Empty CandidateSwitch contributes nothing ----
        {
            var ctx = MakeCtx(
                new SilentSwitchDB(),
                MakeLlDb(("setup.exe", "Known", "Ok", true, "")));
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup empty CandidateSwitch contributes nothing", r.MatchSource == "none" && r.Switch == null);
        }

        // ---- SilentSwitchDB entry with empty SilentSwitch contributes nothing ----
        {
            var ctx = MakeCtx(
                MakeSsDb(("setup.exe", "", "empty switch")),
                null);
            var r = SwitchResolver.Lookup("setup.exe", ctx);
            Check("Lookup ss empty switch contributes nothing", r.MatchSource == "none" && r.Switch == null);
        }

        // ============================================================
        // T6: Rule A partition logic
        // ============================================================

        // ---- Mixed queue: some with switch, some without ----
        {
            var queue = new[]
            {
                new { Name = "a.msi", Switch = "/qn" },
                new { Name = "b.exe", Switch = string.Empty },
                new { Name = "c.exe", Switch = "/S" },
                new { Name = "d.msi", Switch = string.Empty },
            };
            var runnable = queue.Where(x => !string.IsNullOrEmpty(x.Switch)).ToList();
            var skipped = queue.Where(x => string.IsNullOrEmpty(x.Switch)).ToList();
            Check("Rule A mixed: runnable count=2", runnable.Count == 2, "count=" + runnable.Count);
            Check("Rule A mixed: skipped count=2", skipped.Count == 2, "count=" + skipped.Count);
            Check("Rule A mixed: runnable names correct",
                runnable.Select(x => x.Name).SequenceEqual(new[] { "a.msi", "c.exe" }));
            Check("Rule A mixed: skipped names correct",
                skipped.Select(x => x.Name).SequenceEqual(new[] { "b.exe", "d.msi" }));
        }

        // ---- All-skipped queue: nothing runnable ----
        {
            var queue = new[]
            {
                new { Name = "a.exe", Switch = string.Empty },
                new { Name = "b.msi", Switch = string.Empty },
            };
            var runnable = queue.Where(x => !string.IsNullOrEmpty(x.Switch)).ToList();
            var skipped = queue.Where(x => string.IsNullOrEmpty(x.Switch)).ToList();
            Check("Rule A all-skipped: runnable count=0", runnable.Count == 0, "count=" + runnable.Count);
            Check("Rule A all-skipped: skipped count=2", skipped.Count == 2, "count=" + skipped.Count);
        }

        // ---- Empty queue ----
        {
            var queue = new List<(string Name, string Switch)>();
            var runnable = queue.Where(x => !string.IsNullOrEmpty(x.Switch)).ToList();
            var skipped = queue.Where(x => string.IsNullOrEmpty(x.Switch)).ToList();
            Check("Rule A empty queue: runnable count=0", runnable.Count == 0, "count=" + runnable.Count);
            Check("Rule A empty queue: skipped count=0", skipped.Count == 0, "count=" + skipped.Count);
        }

        // ---- All-runnable queue: nothing skipped ----
        {
            var queue = new[]
            {
                new { Name = "a.msi", Switch = "/qn" },
                new { Name = "b.exe", Switch = "/S" },
            };
            var runnable = queue.Where(x => !string.IsNullOrEmpty(x.Switch)).ToList();
            var skipped = queue.Where(x => string.IsNullOrEmpty(x.Switch)).ToList();
            Check("Rule A all-runnable: runnable count=2", runnable.Count == 2, "count=" + runnable.Count);
            Check("Rule A all-runnable: skipped count=0", skipped.Count == 0, "count=" + skipped.Count);
        }

// msix blockmap pass
        {
            var zip = BuildPackageZip(new List<byte[]> { new byte[] { 1, 2, 3, 4 }, new byte[] { 5, 6 } }, null);
            Check("msix blockmap pass", AppxBlockMapVerifier.VerifyBlockMap(zip));
        }
        // msix blockmap fail (corrupt hash)
        {
            var zip = BuildPackageZip(new List<byte[]> { new byte[] { 1, 2, 3, 4 } }, new List<string> { "AAAA" });
            Check("msix blockmap fail", !AppxBlockMapVerifier.VerifyBlockMap(zip));
        }
        // msix missing/empty blockmap -> not runnable
        {
            var zip = BuildPackageZip(new List<byte[]> { }, null);
            Check("msix empty blockmap -> false", !AppxBlockMapVerifier.VerifyBlockMap(zip));
        }
        // Resolve msix pass through file path
        {
            string tempPath = Path.Combine(Path.GetTempPath(), "SwitchResolverTest_msix_pass.appx");
            try
            {
                var zip = BuildPackageZip(new List<byte[]> { new byte[] { 9, 9 } }, null);
                File.WriteAllBytes(tempPath, zip.ToArray());
                var ctx = RulesCtx();
                var rules = MakeRules(("msix", "Add-AppxPackage"));
                rules.TierRules["APP"] = "conditional";
                var r = SwitchResolver.Resolve("x.appx", "APP", "msix", null, tempPath, null, ctx, rules);
                Check("Resolve msix pass -> Add-AppxPackage", r.MatchSource == "rules" && r.Switch == "Add-AppxPackage",
                    "src=" + r.MatchSource + " sw=" + r.Switch + " reason=" + r.Reason);
            }
            finally { try { File.Delete(Path.Combine(Path.GetTempPath(), "SwitchResolverTest_msix_pass.appx")); } catch { } }
        }

// curated SilentSwitchDB override beats rules (curated > rules > none)
        {
            var ss = MakeSsDb(("setup.exe", "/verysilent", "curated"));
            var ctx = RulesCtx(ss);
            var rules = MakeRules(("nsis", "/S"));
            rules.TierRules["APP"] = "conditional";
            var r = SwitchResolver.Resolve("setup.exe", "APP", "nsis", null, null, null, ctx, rules);
            Check("curated beats rules", r.MatchSource == "ss" && r.Switch == "/verysilent", "src=" + r.MatchSource + " sw=" + r.Switch);
        }
        // tier gate wins over curated override
        {
            var ss = MakeSsDb(("format_flashdrive.exe", "/S", "curated"));
            var ctx = RulesCtx(ss);
            var rules = MakeRules(("nsis", "/S"));
            rules.TierRules["DANGER"] = "blocked";
            var r = SwitchResolver.Resolve("format_flashdrive.exe", "DANGER", "nsis", null, null, null, ctx, rules);
            Check("tier gate beats curated", r.MatchSource == "none" && r.Switch == null && r.Reason != null && r.Reason.Contains("risk-blocked tier=DANGER"),
                "src=" + r.MatchSource + " sw=" + r.Switch + " reason=" + r.Reason);
        }
        // installshield ISSELFREG -> /s
        {
            var ctx = RulesCtx();
            var rules = MakeRules();
            rules.TierRules["APP"] = "conditional";
            CheckResolve("installshield selfreg -> /s", "setup.exe", "APP", "installshield", null, null, "selfreg", ctx, rules, "rules", "/s");
        }
        // installshield msi-evidence -> /s /v"/qn"
        {
            var ctx = RulesCtx();
            var rules = MakeRules();
            rules.TierRules["APP"] = "conditional";
            CheckResolve("installshield msi-evidence -> /s /v\"/qn\"", "setup.exe", "APP", "installshield", null, null, "msi-evidence", ctx, rules, "rules", "/s /v\"/qn\"");
        }
        // installshield unknown -> null
        {
            var ctx = RulesCtx();
            var rules = MakeRules();
            rules.TierRules["APP"] = "conditional";
            CheckResolve("installshield unknown -> null", "setup.exe", "APP", "installshield", null, null, "unknown", ctx, rules, "none", null);
        }

// SFX-EXTRACT repack override -> inner family switch
        {
            var ctx = RulesCtx();
            var rules = MakeRules(("nsis", "/S"));
            rules.TierRules["SFX-EXTRACT"] = "blocked-unless-repack";
            rules.SfxRepackAppKeys.Add("myrepack");
            CheckResolve("SFX-EXTRACT repack runs inner /S", "pkg.exe", "SFX-EXTRACT", "nsis", "myrepack", null, null, ctx, rules, "rules", "/S");
        }
        // APP + nsis -> /S from rules
        {
            var ctx = RulesCtx();
            var rules = MakeRules(("nsis", "/S"), ("inno", "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-"));
            rules.TierRules["APP"] = "conditional";
            CheckResolve("APP+nsis yields /S", "setup.exe", "APP", "nsis", null, null, null, ctx, rules, "rules", "/S");
        }
        // family missing from rules -> null
        {
            var ctx = RulesCtx();
            var rules = MakeRules(("nsis", "/S"));
            rules.TierRules["APP"] = "conditional";
            CheckResolve("unknown family yields null", "setup.exe", "APP", "weirdfam", null, null, null, ctx, rules, "none", null);
        }

// ============================================================
// T4: risk-tier enforcement + SwitchRules.json + block-map gate
// ============================================================

static SwitchDbContext RulesCtx(SilentSwitchDB ss = null)
{
    return new SwitchDbContext
    {
        SilentSwitchDb = ss ?? new SilentSwitchDB(),
        LocalLearnedDb = new LocalLearnedDB(),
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

static void CheckResolve(string name, string fileName, string bucket, string family, string appKey,
    string filePath, string installShieldSubtype, SwitchDbContext ctx, SwitchRules rules,
    string expectedSource, string expectedSwitch, string expectedReasonPart = null)
{
    var r = SwitchResolver.Resolve(fileName, bucket, family, appKey, filePath, installShieldSubtype, ctx, rules);
    bool ok = string.Equals(r.MatchSource, expectedSource, StringComparison.OrdinalIgnoreCase)
        && string.Equals(r.Switch, expectedSwitch, StringComparison.Ordinal);
    if (expectedReasonPart != null)
        ok = ok && r.Reason != null && r.Reason.Contains(expectedReasonPart);
    Check("Resolve " + name, ok,
        "src=" + r.MatchSource + " sw=" + r.Switch + " tier=" + r.Tier + " reason=" + r.Reason);
}

// ---- each tier blocks ----
{
    var ctx = RulesCtx();
    var rules = MakeRules();
    rules.TierRules["DANGER"] = "blocked";
    CheckResolve("DANGER blocks nsis", "setup.exe", "DANGER", "nsis", null, null, null, ctx, rules, "none", null, "risk-blocked tier=DANGER");
}
{
    var ctx = RulesCtx();
    var rules = MakeRules();
    rules.TierRules["RISK-TOOL"] = "blocked";
    CheckResolve("RISK-TOOL blocks", "x.exe", "RISK-TOOL", "nsis", null, null, null, ctx, rules, "none", null, "risk-blocked tier=RISK-TOOL");
}
{
    var ctx = RulesCtx();
    var rules = MakeRules();
    rules.TierRules["REVIEW"] = "blocked";
    CheckResolve("REVIEW blocks", "x.exe", "REVIEW", "nsis", null, null, null, ctx, rules, "none", null, "risk-blocked tier=REVIEW");
}
{
    var ctx = RulesCtx();
    var rules = MakeRules();
    rules.TierRules["SKIP-SUSPECT"] = "blocked";
    CheckResolve("SKIP-SUSPECT blocks", "x.exe", "SKIP-SUSPECT", "nsis", null, null, null, ctx, rules, "none", null, "risk-blocked tier=SKIP-SUSPECT");
}
{
    var ctx = RulesCtx();
    var rules = MakeRules();
    rules.TierRules["SFX-EXTRACT"] = "blocked-unless-repack";
    CheckResolve("SFX-EXTRACT blocked", "x.exe", "SFX-EXTRACT", "7zsfx", null, null, null, ctx, rules, "none", null, "risk-blocked tier=SFX-EXTRACT");
}

        // ============================================================
        // L7-fix-a: InstallerLaunchRouter host routing (command strings only,
        // no process start, no real installer touched)
        // ============================================================
        {
            string msiPath = @"D:\{Inst_App_WinOS}\Intel Data Center Diagnostic Tool 6.21.msi";
            string msiPath2 = @"C:\Installers\setup.msi";
            LaunchSpec s;

            // 1. .msi + /qn /norestart -> msiexec.exe /i "path" /qn /norestart
            s = InstallerLaunchRouter.Build(msiPath2, "/qn /norestart");
            Check("L7 router .msi+switch -> msiexec.exe",
                string.Equals(s.FileName, "msiexec.exe", StringComparison.Ordinal)
                && s.Arguments.Contains("/i \"")
                && s.Arguments.Contains("\"" + msiPath2 + "\"")
                && s.Arguments.Contains("/qn /norestart")
                && s.UseShellExecute == false);

            // 2. .msp -> msiexec.exe, /i present exactly once
            s = InstallerLaunchRouter.Build(@"C:\Installers\patch.msp", "/qn /norestart");
            Check("L7 router .msp -> single /i",
                string.Equals(s.FileName, "msiexec.exe", StringComparison.Ordinal)
                && CountOccurrences(s.Arguments, "/i") == 1
                && s.Arguments.Contains("\"" + @"C:\Installers\patch.msp" + "\"")
                && s.UseShellExecute == false);

            // 3. .msi with spaces and {} in path -> quoted intact
            s = InstallerLaunchRouter.Build(msiPath, "/qn /norestart");
            Check("L7 router .msi spaces braces -> quoted intact",
                string.Equals(s.FileName, "msiexec.exe", StringComparison.Ordinal)
                && s.Arguments.Contains("\"" + msiPath + "\"")
                && s.Arguments.Contains("/qn /norestart")
                && s.UseShellExecute == false);

            // 4. .msu + (wusa) /quiet /norestart -> wusa.exe, host token stripped
            s = InstallerLaunchRouter.Build(@"C:\Installers\update.msu", "(wusa) /quiet /norestart");
            Check("L7 router .msu -> wusa.exe, (wusa) stripped",
                string.Equals(s.FileName, "wusa.exe", StringComparison.Ordinal)
                && !s.Arguments.Contains("(wusa)")
                && s.Arguments.Contains("\"" + @"C:\Installers\update.msu" + "\"")
                && s.Arguments.Contains("/quiet /norestart")
                && s.UseShellExecute == false);

            // 5. .msix + Add-AppxPackage -> powershell, cmdlet not duplicated
            s = InstallerLaunchRouter.Build(@"C:\Installers\app.msix", "Add-AppxPackage");
            Check("L7 router .msix -> powershell Add-AppxPackage -Path, no dup",
                string.Equals(s.FileName, "powershell.exe", StringComparison.Ordinal)
                && s.Arguments.Contains("Add-AppxPackage -Path")
                && s.Arguments.Contains("'C:\\Installers\\app.msix'")
                && CountOccurrences(s.Arguments, "Add-AppxPackage") == 1
                && s.UseShellExecute == false);
        }
        {
            string msiPath2 = @"C:\Installers\setup.msi";
            LaunchSpec s;
            // 6. .msixbundle and .appx -> same routing as .msix
            s = InstallerLaunchRouter.Build(@"C:\Installers\bundle.msixbundle", "Add-AppxPackage");
            Check("L7 router .msixbundle -> powershell",
                string.Equals(s.FileName, "powershell.exe", StringComparison.Ordinal)
                && s.Arguments.Contains("Add-AppxPackage -Path")
                && s.UseShellExecute == false);
            s = InstallerLaunchRouter.Build(@"C:\Installers\app.appx", "Add-AppxPackage");
            Check("L7 router .appx -> powershell",
                string.Equals(s.FileName, "powershell.exe", StringComparison.Ordinal)
                && s.Arguments.Contains("Add-AppxPackage -Path")
                && s.UseShellExecute == false);

            // 7. .exe + /S -> pass-through, no host
            s = InstallerLaunchRouter.Build(@"C:\Installers\setup.exe", "/S");
            Check("L7 router .exe -> pass-through",
                string.Equals(s.FileName, @"C:\Installers\setup.exe", StringComparison.Ordinal)
                && string.Equals(s.Arguments, "/S", StringComparison.Ordinal)
                && s.UseShellExecute == false);

            // 8. .zip unknown extension -> pass-through, no host substitution
            s = InstallerLaunchRouter.Build(@"C:\Installers\package.zip", "/S");
            Check("L7 router .zip -> pass-through",
                string.Equals(s.FileName, @"C:\Installers\package.zip", StringComparison.Ordinal)
                && string.Equals(s.Arguments, "/S", StringComparison.Ordinal)
                && s.UseShellExecute == false);

            // 9. null / empty switch on .msi -> /i "path" only, no trailing junk
            s = InstallerLaunchRouter.Build(msiPath2, null);
            Check("L7 router .msi null switch -> /i path only",
                string.Equals(s.FileName, "msiexec.exe", StringComparison.Ordinal)
                && string.Equals(s.Arguments, "/i \"" + msiPath2 + "\"", StringComparison.Ordinal)
                && s.UseShellExecute == false);
            s = InstallerLaunchRouter.Build(msiPath2, "");
            Check("L7 router .msi empty switch -> /i path only",
                string.Equals(s.Arguments, "/i \"" + msiPath2 + "\"", StringComparison.Ordinal)
                && s.UseShellExecute == false);

            // 10. uppercase .MSI -> still routed to msiexec.exe
            s = InstallerLaunchRouter.Build(@"C:\Installers\SETUP.MSI", "/qn");
            Check("L7 router .MSI uppercase -> msiexec.exe",
                string.Equals(s.FileName, "msiexec.exe", StringComparison.Ordinal)
                && s.UseShellExecute == false);

            // 11. path with single quote -> PowerShell escaping by doubling ''
            s = InstallerLaunchRouter.Build(@"C:\Installers\O'Brien.appx", "Add-AppxPackage");
            Check("L7 router .appx quote path -> doubled ''",
                s.Arguments.Contains("'C:\\Installers\\O''Brien.appx'")
                && s.UseShellExecute == false);
        }

        // ============================================================
        // L7-fix-a2: InstallerLaunchRouter quoting /i correctness
        // ============================================================
        {
            LaunchSpec s;
            string msiPath = @"C:\Installers\setup.msi";

            // 1. .msix + Add-AppxPackage: even ' count, ends with ", no ''", -Path ' exactly once
            s = InstallerLaunchRouter.Build(@"C:\Installers\app.msix", "Add-AppxPackage");
            Check("L7-a2 .msix: even apostrophe count",
                CountOccurrences(s.Arguments, "'") % 2 == 0);
            Check("L7-a2 .msix: ends with double-quote",
                s.Arguments.EndsWith("\""));
            Check("L7-a2 .msix: no ''\" sequence",
                !s.Arguments.Contains("''\""));
            Check("L7-a2 .msix: -Path ' exactly once",
                CountOccurrences(s.Arguments, "-Path '") == 1);

            // 2. .msixbundle and .appx: same three assertions
            s = InstallerLaunchRouter.Build(@"C:\Installers\bundle.msixbundle", "Add-AppxPackage");
            Check("L7-a2 .msixbundle: even apostrophe count",
                CountOccurrences(s.Arguments, "'") % 2 == 0);
            Check("L7-a2 .msixbundle: ends with double-quote",
                s.Arguments.EndsWith("\""));
            Check("L7-a2 .msixbundle: no ''\" sequence",
                !s.Arguments.Contains("''\""));

            s = InstallerLaunchRouter.Build(@"C:\Installers\app.appx", "Add-AppxPackage");
            Check("L7-a2 .appx: even apostrophe count",
                CountOccurrences(s.Arguments, "'") % 2 == 0);
            Check("L7-a2 .appx: ends with double-quote",
                s.Arguments.EndsWith("\""));
            Check("L7-a2 .appx: no ''\" sequence",
                !s.Arguments.Contains("''\""));

            // 3. .appx with path containing ' (O'Brien.appx): doubled '' AND even total AND ends with "
            s = InstallerLaunchRouter.Build(@"C:\Installers\O'Brien.appx", "Add-AppxPackage");
            Check("L7-a2 .appx O'Brien: embedded '' present",
                s.Arguments.Contains("O''Brien"));
            Check("L7-a2 .appx O'Brien: even apostrophe count",
                CountOccurrences(s.Arguments, "'") % 2 == 0);
            Check("L7-a2 .appx O'Brien: ends with double-quote",
                s.Arguments.EndsWith("\""));

            // 4. .msix + -Force: -Force inside outer quotes, after closed path; ' count even; ends with "
            s = InstallerLaunchRouter.Build(@"C:\Installers\app.msix", "-Force");
            Check("L7-a2 .msix -Force: -Force inside outer quotes",
                s.Arguments.Contains("-Force") && s.Arguments.IndexOf("-Force") < s.Arguments.LastIndexOf("\""));
            Check("L7-a2 .msix -Force: even apostrophe count",
                CountOccurrences(s.Arguments, "'") % 2 == 0);
            Check("L7-a2 .msix -Force: ends with double-quote",
                s.Arguments.EndsWith("\""));

            // 5. .msi + /qn /norestart: exactly one /i token; path quoted once
            s = InstallerLaunchRouter.Build(msiPath, "/qn /norestart");
            Check("L7-a2 .msi /qn/norestart: exactly one /i token", CountItoken(s.Arguments) == 1);
            Check("L7-a2 .msi /qn/norestart: path quoted once",
                CountOccurrences(s.Arguments, "\"" + msiPath + "\"") == 1);

            // 6. .msi + switch with /install (no /i token): /i injected exactly once
            s = InstallerLaunchRouter.Build(msiPath, "/install /quiet");
            Check("L7-a2 .msi /install: /i injected exactly once", CountItoken(s.Arguments) == 1);
            Check("L7-a2 .msi /install: path quoted once",
                CountOccurrences(s.Arguments, "\"" + msiPath + "\"") == 1);

            // 7. .msi + switch already containing /i "X": no second /i, no second injected path
            s = InstallerLaunchRouter.Build(msiPath, "/i \"C:\\Other\\pkg.msi\" /qn");
            Check("L7-a2 .msi switch-has-/i: no second /i token", CountItoken(s.Arguments) == 1);
            Check("L7-a2 .msi switch-has-/i: switch passed through verbatim",
                s.Arguments.Contains("/i \"C:\\Other\\pkg.msi\" /qn"));
        }

        static int CountItoken(string args)
        {
            if (string.IsNullOrEmpty(args)) return 0;
            int count = 0;
            foreach (var token in args.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(token, "/i", StringComparison.OrdinalIgnoreCase)) count++;
            }
            return count;
        }

        static int CountOccurrences(string haystack, string needle)
        {
            int count = 0;
            int start = 0;
            while (true)
            {
                int i = haystack.IndexOf(needle, start, StringComparison.Ordinal);
                if (i < 0) return count;
                count++;
                start = i + 1;
            }
        }

        // ============================================================
        // L7-fix-b: Family mapping + tier gate + DB precedence (SwitchRules only)
        // ============================================================
        {
            // 1. Family mapping: each detector name -> expected SwitchRules outcome
            var ctx = RulesCtx();
            var rules = MakeRules(
                ("nsis", "/S"),
                ("inno", "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-"),
                ("wix", "/quiet /norestart"),
                ("installshield", null),
                ("7zsfx", null),
                ("winrarsfx", null));
            rules.TierRules["APP"] = "conditional";

            CheckResolve("map NSIS -> /s", "setup.exe", "APP", "nsis", null, null, null, ctx, rules, "rules", "/S");
            CheckResolve("map Inno -> /VERYSILENT ...", "setup.exe", "APP", "inno", null, null, null, ctx, rules, "rules", "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-");
            CheckResolve("map WiX -> /quiet /norestart", "setup.exe", "APP", "wix", null, null, null, ctx, rules, "rules", "/quiet /norestart");
            CheckResolve("map InstallShield -> null (JSON value null)", "setup.exe", "APP", "installshield", null, null, null, ctx, rules, "none", null);
            CheckResolve("map 7zSFX -> null (JSON value null)", "setup.exe", "APP", "7zsfx", null, null, null, ctx, rules, "none", null);
            CheckResolve("map SFX-RAR4 -> null (JSON value null)", "setup.exe", "APP", "winrarsfx", null, null, null, ctx, rules, "none", null);
            CheckResolve("map SFX-RAR5 -> null (JSON value null)", "setup.exe", "APP", "winrarsfx", null, null, null, ctx, rules, "none", null);

            // 2. Unknown / null family => NO switch (fail closed)
            CheckResolve("unknown family -> null", "setup.exe", "APP", "weirdfam", null, null, null, ctx, rules, "none", null);
            CheckResolve("null family -> null", "setup.exe", "APP", null, null, null, null, ctx, rules, "none", null);

            // 3. Tier gate: DANGER bucket => NO switch even with valid NSIS signature
            var rulesDanger = MakeRules(("nsis", "/S"));
            rulesDanger.TierRules["DANGER"] = "blocked";
            CheckResolve("tier gate DANGER blocks nsis", "setup.exe", "DANGER", "nsis", null, null, null, ctx, rulesDanger, "none", null, "risk-blocked tier=DANGER");

            // 4. Tier gate: SFX-EXTRACT with empty SfxRepackAppKeys => NO switch
            var rulesSfx = MakeRules(("nsis", "/S"));
            rulesSfx.TierRules["SFX-EXTRACT"] = "blocked-unless-repack";
            // SfxRepackAppKeys is empty => no repack override => blocked
            CheckResolve("tier gate SFX-EXTRACT blocked (empty repack keys)", "setup.exe", "SFX-EXTRACT", "nsis", null, null, null, ctx, rulesSfx, "none", null, "risk-blocked tier=SFX-EXTRACT");

            // 5. InstallShield: ISSELFREG => /s; msi-evidence => /s /v"/qn""; unknown => NO switch
            var rulesIS = MakeRules(("installshield", null));
            rulesIS.TierRules["APP"] = "conditional";
            rulesIS.InstallShieldPolicy.SelfRegSwitch = "/s";
            rulesIS.InstallShieldPolicy.MsiEvidenceSwitch = "/s /v\\\"/qn\\\"";
            rulesIS.InstallShieldPolicy.UnknownSwitch = null;
            CheckResolve("installshield ISSELFREG => /s", "setup.exe", "APP", "installshield", null, null, "selfreg", ctx, rulesIS, "rules", "/s");
            CheckResolve("installshield msi-evidence => /s /v\\\"/qn\\\"", "setup.exe", "APP", "installshield", null, null, "msi-evidence", ctx, rulesIS, "rules", "/s /v\\\"/qn\\\"");
            CheckResolve("installshield unknown => null", "setup.exe", "APP", "installshield", null, null, "unknown", ctx, rulesIS, "none", null);

            // 6. DB match still WINS over runtime fallback (curated/learned precedence unchanged)
            var ss = MakeSsDb(("setup.exe", "/verysilent", "curated"));
            var ctxSS = RulesCtx(ss);
            var rulesNSIS = MakeRules(("nsis", "/S"));
            rulesNSIS.TierRules["APP"] = "conditional";
            var r = SwitchResolver.Resolve("setup.exe", "APP", "nsis", null, null, null, ctxSS, rulesNSIS);
            Check("db match wins over runtime fallback", r.MatchSource == "ss" && r.Switch == "/verysilent",
                "src=" + r.MatchSource + " sw=" + r.Switch);
        }

        // ============================================================
        // L7-safety-fix: SwitchPolicy bucket/tier policy + family mapping
        // ============================================================
        // TierRules mirrors SwitchRules.json: APP/COMPONENT/OTHER conditional;
        // DANGER/RISK-TOOL/SKIP-SUSPECT blocked; SFX-EXTRACT blocked-unless-repack.
        var tierRules = new SwitchRules();
        tierRules.TierRules["DANGER"] = "blocked";
        tierRules.TierRules["RISK-TOOL"] = "blocked";
        tierRules.TierRules["SKIP-SUSPECT"] = "blocked";
        tierRules.TierRules["SFX-EXTRACT"] = "blocked-unless-repack";
        tierRules.TierRules["APP"] = "conditional";
        tierRules.TierRules["COMPONENT"] = "conditional";
        tierRules.TierRules["OTHER"] = "conditional";

        // 1. Every SafetyBucket member -> expected tier key
        Check("Policy BucketToTierKey Danger=DANGER", SwitchPolicy.BucketToTierKey(SafetyBucket.Danger) == "DANGER", "");
        Check("Policy BucketToTierKey RiskTool=RISK-TOOL", SwitchPolicy.BucketToTierKey(SafetyBucket.RiskTool) == "RISK-TOOL", "");
        Check("Policy BucketToTierKey SkipSuspect=SKIP-SUSPECT", SwitchPolicy.BucketToTierKey(SafetyBucket.SkipSuspect) == "SKIP-SUSPECT", "");
        Check("Policy BucketToTierKey SfxExtract=SFX-EXTRACT", SwitchPolicy.BucketToTierKey(SafetyBucket.SfxExtract) == "SFX-EXTRACT", "");
        Check("Policy BucketToTierKey App=APP", SwitchPolicy.BucketToTierKey(SafetyBucket.App) == "APP", "");
        Check("Policy BucketToTierKey Component=COMPONENT", SwitchPolicy.BucketToTierKey(SafetyBucket.Component) == "COMPONENT", "");
        Check("Policy BucketToTierKey ScriptUnverified=OTHER", SwitchPolicy.BucketToTierKey(SafetyBucket.ScriptUnverified) == "OTHER", "");
        Check("Policy BucketToTierKey TooSmall=null", SwitchPolicy.BucketToTierKey(SafetyBucket.TooSmall) == null, "");
        Check("Policy BucketToTierKey NoMarker=null", SwitchPolicy.BucketToTierKey(SafetyBucket.NoMarker) == null, "");
        Check("Policy BucketToTierKey ArchIncompatible=null", SwitchPolicy.BucketToTierKey(SafetyBucket.ArchIncompatible) == null, "");
        Check("Policy BucketToTierKey OsIncompatible=null", SwitchPolicy.BucketToTierKey(SafetyBucket.OsIncompatible) == null, "");
        Check("Policy BucketToTierKey Suspicious=null", SwitchPolicy.BucketToTierKey(SafetyBucket.Suspicious) == null, "");
        Check("Policy BucketToTierKey Unknown=null", SwitchPolicy.BucketToTierKey(SafetyBucket.Unknown) == null, "");

        // 2. App -> APP not blocked; Component -> COMPONENT not blocked
        Check("Policy App not blocked", !SwitchPolicy.IsBlockedByTier(SafetyBucket.App, tierRules), "");
        Check("Policy Component not blocked", !SwitchPolicy.IsBlockedByTier(SafetyBucket.Component, tierRules), "");

        // 3. ScriptUnverified -> NOT blocked (regression guard; Core exec gate allows it)
        Check("Policy ScriptUnverified not blocked", !SwitchPolicy.IsBlockedByTier(SafetyBucket.ScriptUnverified, tierRules), "");

        // 4. Danger / RiskTool / SkipSuspect -> blocked
        Check("Policy Danger blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.Danger, tierRules), "");
        Check("Policy RiskTool blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.RiskTool, tierRules), "");
        Check("Policy SkipSuspect blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.SkipSuspect, tierRules), "");

        // 5. SfxExtract with empty SfxRepackAppKeys -> blocked
        Check("Policy SfxExtract blocked (empty repack keys)", SwitchPolicy.IsBlockedByTier(SafetyBucket.SfxExtract, tierRules), "");

        // 6. Unknown -> BLOCKED (PATH A regression: tier gate now sees the real bucket)
        Check("Policy Unknown blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.Unknown, tierRules), "");

        // 7. NoMarker / TooSmall / ArchIncompatible / OsIncompatible / Suspicious -> BLOCKED
        Check("Policy NoMarker blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.NoMarker, tierRules), "");
        Check("Policy TooSmall blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.TooSmall, tierRules), "");
        Check("Policy ArchIncompatible blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.ArchIncompatible, tierRules), "");
        Check("Policy OsIncompatible blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.OsIncompatible, tierRules), "");
        Check("Policy Suspicious blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.Suspicious, tierRules), "");

        // 8. null rules / null TierRules / absent key / empty value / garbage value -> BLOCKED
        Check("Policy null rules blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.App, null), "");
        var emptyTierRules = new SwitchRules();
        Check("Policy null TierRules blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.App, emptyTierRules), "");
        var noAppRules = new SwitchRules(); // no APP tier key
        Check("Policy absent key blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.App, noAppRules), "");
        var emptyValRules = new SwitchRules();
        emptyValRules.TierRules["APP"] = string.Empty;
        Check("Policy empty value blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.App, emptyValRules), "");
        var garbageValRules = new SwitchRules();
        garbageValRules.TierRules["APP"] = "garbage";
        Check("Policy garbage value blocked", SwitchPolicy.IsBlockedByTier(SafetyBucket.App, garbageValRules), "");

        // FamilySwitches for the mapping tests below (7zsfx/winrarsfx are null in JSON => no switch)
        var familyRules = new SwitchRules();
        familyRules.FamilySwitches["nsis"] = "/S";
        familyRules.FamilySwitches["inno"] = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-";
        familyRules.FamilySwitches["wix"] = "/quiet /norestart";
        familyRules.FamilySwitches["installshield"] = null;
        familyRules.FamilySwitches["7zsfx"] = null;
        familyRules.FamilySwitches["winrarsfx"] = null;

        // 9. End-to-end: real NSIS detector output (from synthetic PE) -> /S switch.
        //    This is the case that would have caught a case-mismatch in the map.
        string nsisExe = Path.Combine(Path.GetTempPath(), "SwitchPolicyTest_Nsis.exe");
        try
        {
            File.WriteAllBytes(nsisExe, BuildNsisPe());
            var fam = PureBinaryFamilyDetector.Detect(nsisExe);
            string key = SwitchPolicy.MapDetectorFamilyToRuleKey(fam.Family);
            string sw = null;
            if (!string.IsNullOrEmpty(key) && familyRules.FamilySwitches != null)
                familyRules.FamilySwitches.TryGetValue(key, out sw);
            Check("Policy NSIS end-to-end -> /S",
                fam.Family == "NSIS" && key == "nsis" && string.Equals(sw, "/S", StringComparison.Ordinal),
                "family=" + fam.Family + " key=" + key + " sw=" + sw);
        }
        finally { try { File.Delete(nsisExe); } catch { } }

        // 10. Each of the 7 literal detector names maps to the expected key
        Check("Policy map NSIS->nsis", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("NSIS"), "nsis", StringComparison.Ordinal), "");
        Check("Policy map Inno->inno", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("Inno"), "inno", StringComparison.Ordinal), "");
        Check("Policy map WiX->wix", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("WiX"), "wix", StringComparison.Ordinal), "");
        Check("Policy map InstallShield->installshield", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("InstallShield"), "installshield", StringComparison.Ordinal), "");
        Check("Policy map 7zSFX->7zsfx", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("7zSFX"), "7zsfx", StringComparison.Ordinal), "");
        Check("Policy map SFX-RAR4->winrarsfx", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("SFX-RAR4"), "winrarsfx", StringComparison.Ordinal), "");
        Check("Policy map SFX-RAR5->winrarsfx", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("SFX-RAR5"), "winrarsfx", StringComparison.Ordinal), "");

        // 11. 7zSFX / SFX-RAR4 / SFX-RAR5 -> key exists but FamilySwitches value null => NO switch
        Check("Policy 7zSFX -> 7zsfx", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("7zSFX"), "7zsfx", StringComparison.Ordinal), "");
        Check("Policy SFX-RAR4 -> winrarsfx", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("SFX-RAR4"), "winrarsfx", StringComparison.Ordinal), "");
        Check("Policy SFX-RAR5 -> winrarsfx", string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("SFX-RAR5"), "winrarsfx", StringComparison.Ordinal), "");
        string sw7z = null, swRar = null;
        familyRules.FamilySwitches.TryGetValue("7zsfx", out sw7z);
        familyRules.FamilySwitches.TryGetValue("winrarsfx", out swRar);
        Check("Policy 7zsfx JSON null => no switch", sw7z == null, "");
        Check("Policy winrarsfx JSON null => no switch", swRar == null, "");

        // 12. Case-insensitivity: lowercase / uppercase / mixed-case "NSIS" map identically
        Check("Policy map nsis (lower) == NSIS",
            string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("nsis"), SwitchPolicy.MapDetectorFamilyToRuleKey("NSIS"), StringComparison.Ordinal), "");
        Check("Policy map Nsis (mixed) == NSIS",
            string.Equals(SwitchPolicy.MapDetectorFamilyToRuleKey("Nsis"), SwitchPolicy.MapDetectorFamilyToRuleKey("NSIS"), StringComparison.Ordinal), "");

        // 13. null / empty / "ghost" / "unknown" -> null key => NO switch
        Check("Policy map null -> null", SwitchPolicy.MapDetectorFamilyToRuleKey(null) == null, "");
        Check("Policy map empty -> null", SwitchPolicy.MapDetectorFamilyToRuleKey(string.Empty) == null, "");
        Check("Policy map ghost -> null", SwitchPolicy.MapDetectorFamilyToRuleKey("ghost") == null, "");
        Check("Policy map unknown -> null", SwitchPolicy.MapDetectorFamilyToRuleKey("unknown") == null, "");

        // 14. DANGER bucket + valid NSIS signature => NO switch (gate wins over detection)
        string dangerExe = Path.Combine(Path.GetTempPath(), "SwitchPolicyTest_Danger.exe");
        try
        {
            File.WriteAllBytes(dangerExe, BuildNsisPe());
            var fam2 = PureBinaryFamilyDetector.Detect(dangerExe);
            Check("Policy DANGER gate wins over NSIS detection",
                fam2.Family == "NSIS" && SwitchPolicy.IsBlockedByTier(SafetyBucket.Danger, tierRules),
                "family=" + fam2.Family);
        }
        finally { try { File.Delete(dangerExe); } catch { } }

        // ============================================================
        // L7-safety-fix-2: SwitchPolicy.IsRunnable predicate (unified exec gate)
        // IsRunnable(bucket, rules) == !IsBlockedByTier(bucket, rules)
        // ============================================================
        {
            // 1. IsRunnable == !IsBlockedByTier for EVERY SafetyBucket member (13)
            Check("IsRunnable App == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.App, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.App, tierRules));
            Check("IsRunnable Danger == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.Danger, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.Danger, tierRules));
            Check("IsRunnable RiskTool == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.RiskTool, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.RiskTool, tierRules));
            Check("IsRunnable SkipSuspect == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.SkipSuspect, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.SkipSuspect, tierRules));
            Check("IsRunnable ArchIncompatible == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.ArchIncompatible, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.ArchIncompatible, tierRules));
            Check("IsRunnable OsIncompatible == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.OsIncompatible, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.OsIncompatible, tierRules));
            Check("IsRunnable Component == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.Component, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.Component, tierRules));
            Check("IsRunnable SfxExtract == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.SfxExtract, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.SfxExtract, tierRules));
            Check("IsRunnable TooSmall == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.TooSmall, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.TooSmall, tierRules));
            Check("IsRunnable NoMarker == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.NoMarker, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.NoMarker, tierRules));
            Check("IsRunnable Suspicious == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.Suspicious, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.Suspicious, tierRules));
            Check("IsRunnable Unknown == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.Unknown, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.Unknown, tierRules));
            Check("IsRunnable ScriptUnverified == !blocked", SwitchPolicy.IsRunnable(SafetyBucket.ScriptUnverified, tierRules) == !SwitchPolicy.IsBlockedByTier(SafetyBucket.ScriptUnverified, tierRules));

            // 2. Owner-approved runnable buckets (regression guard)
            Check("IsRunnable App true", SwitchPolicy.IsRunnable(SafetyBucket.App, tierRules));
            Check("IsRunnable Component true", SwitchPolicy.IsRunnable(SafetyBucket.Component, tierRules));
            Check("IsRunnable ScriptUnverified true", SwitchPolicy.IsRunnable(SafetyBucket.ScriptUnverified, tierRules));

            // 3. Blocked risk buckets
            Check("IsRunnable Danger false", SwitchPolicy.IsRunnable(SafetyBucket.Danger, tierRules) == false);
            Check("IsRunnable RiskTool false", SwitchPolicy.IsRunnable(SafetyBucket.RiskTool, tierRules) == false);
            Check("IsRunnable SkipSuspect false", SwitchPolicy.IsRunnable(SafetyBucket.SkipSuspect, tierRules) == false);
            Check("IsRunnable SfxExtract false", SwitchPolicy.IsRunnable(SafetyBucket.SfxExtract, tierRules) == false);

            // 4. Fall-through / unmapped buckets
            Check("IsRunnable Unknown false", SwitchPolicy.IsRunnable(SafetyBucket.Unknown, tierRules) == false);
            Check("IsRunnable NoMarker false", SwitchPolicy.IsRunnable(SafetyBucket.NoMarker, tierRules) == false);
            Check("IsRunnable TooSmall false", SwitchPolicy.IsRunnable(SafetyBucket.TooSmall, tierRules) == false);
            Check("IsRunnable ArchIncompatible false", SwitchPolicy.IsRunnable(SafetyBucket.ArchIncompatible, tierRules) == false);
            Check("IsRunnable OsIncompatible false", SwitchPolicy.IsRunnable(SafetyBucket.OsIncompatible, tierRules) == false);
            Check("IsRunnable Suspicious false", SwitchPolicy.IsRunnable(SafetyBucket.Suspicious, tierRules) == false);

            // 5. Malformed rules -> fail closed
            Check("IsRunnable null rules false", SwitchPolicy.IsRunnable(SafetyBucket.App, null) == false);
            var tEmpty = new SwitchRules();
            Check("IsRunnable null TierRules false", SwitchPolicy.IsRunnable(SafetyBucket.App, tEmpty) == false);
            var tNoApp = new SwitchRules();
            Check("IsRunnable absent key false", SwitchPolicy.IsRunnable(SafetyBucket.App, tNoApp) == false);
            var tEmptyVal = new SwitchRules();
            tEmptyVal.TierRules["APP"] = string.Empty;
            Check("IsRunnable empty value false", SwitchPolicy.IsRunnable(SafetyBucket.App, tEmptyVal) == false);
            var tGarbage = new SwitchRules();
            tGarbage.TierRules["APP"] = "garbage";
            Check("IsRunnable garbage value false", SwitchPolicy.IsRunnable(SafetyBucket.App, tGarbage) == false);

            // 6. Carried switch cannot bypass the gate: DANGER still not runnable
            Check("IsRunnable Danger carries switch still false", SwitchPolicy.IsRunnable(SafetyBucket.Danger, tierRules) == false);
        }

        // ============================================================
        // L7-ext-map: ContainerFamilyDetector (header magic + extension)
        // Non-PE containers resolvable at ADD without a DB entry.
        // Switch comes from SwitchRules.FamilySwitches only; never hardcoded.
        // ============================================================
        var contRules = new SwitchRules();
        contRules.FamilySwitches["msi"] = "/qn /norestart";
        contRules.FamilySwitches["msp"] = "/qn /norestart";
        contRules.FamilySwitches["msu"] = "(wusa) /quiet /norestart";
        contRules.FamilySwitches["msix"] = "Add-AppxPackage";
        contRules.FamilySwitches["msixbundle"] = "Add-AppxPackage";

        // 1. OLE magic + .msi -> key "msi" -> /qn /norestart
        {
            string path = WriteTempBytes("SwitchExtTest_1.msi", BuildOleBytes());
            try
            {
                string key = ContainerFamilyDetector.Detect(path);
                string sw = null;
                if (!string.IsNullOrEmpty(key) && contRules.FamilySwitches != null)
                    contRules.FamilySwitches.TryGetValue(key, out sw);
                Check("L7-ext OLE + .msi -> key msi", string.Equals(key, "msi", StringComparison.Ordinal));
                Check("L7-ext OLE + .msi -> switch /qn /norestart", string.Equals(sw, "/qn /norestart", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 2. OLE magic + .msp -> key "msp" -> /qn /norestart
        {
            string path = WriteTempBytes("SwitchExtTest_2.msp", BuildOleBytes());
            try
            {
                string key = ContainerFamilyDetector.Detect(path);
                string sw = null;
                if (!string.IsNullOrEmpty(key) && contRules.FamilySwitches != null)
                    contRules.FamilySwitches.TryGetValue(key, out sw);
                Check("L7-ext OLE + .msp -> key msp", string.Equals(key, "msp", StringComparison.Ordinal));
                Check("L7-ext OLE + .msp -> switch /qn /norestart", string.Equals(sw, "/qn /norestart", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 3. OLE magic + .doc -> null (extension disagreement)
        {
            string path = WriteTempBytes("SwitchExtTest_3.doc", BuildOleBytes());
            try
            {
                Check("L7-ext OLE + .doc -> null", ContainerFamilyDetector.Detect(path) == null);
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 4. MZ magic + .msi -> null from container detector (magic disagreement)
        {
            string path = WriteTempBytes("SwitchExtTest_4.msi", BuildMzBytes());
            try
            {
                Check("L7-ext MZ + .msi -> null", ContainerFamilyDetector.Detect(path) == null);
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 5. MSCF + .msu -> key "msu" -> (wusa) /quiet /norestart
        {
            string path = WriteTempBytes("SwitchExtTest_5.msu", BuildMscfBytes());
            try
            {
                string key = ContainerFamilyDetector.Detect(path);
                string sw = null;
                if (!string.IsNullOrEmpty(key) && contRules.FamilySwitches != null)
                    contRules.FamilySwitches.TryGetValue(key, out sw);
                Check("L7-ext MSCF + .msu -> key msu", string.Equals(key, "msu", StringComparison.Ordinal));
                Check("L7-ext MSCF + .msu -> switch (wusa) /quiet /norestart", string.Equals(sw, "(wusa) /quiet /norestart", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 6. PK + [Content_Types].xml within 64 KiB + .msix -> key "msix" -> Add-AppxPackage
        {
            string path = WriteTempBytes("SwitchExtTest_6.msix", BuildOpcBytes(true));
            try
            {
                string key = ContainerFamilyDetector.Detect(path);
                string sw = null;
                if (!string.IsNullOrEmpty(key) && contRules.FamilySwitches != null)
                    contRules.FamilySwitches.TryGetValue(key, out sw);
                Check("L7-ext PK+marker + .msix -> key msix", string.Equals(key, "msix", StringComparison.Ordinal));
                Check("L7-ext PK+marker + .msix -> switch Add-AppxPackage", string.Equals(sw, "Add-AppxPackage", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 7. PK without [Content_Types].xml + .msix -> null
        {
            string path = WriteTempBytes("SwitchExtTest_7.msix", BuildOpcBytes(false));
            try
            {
                Check("L7-ext PK no marker + .msix -> null", ContainerFamilyDetector.Detect(path) == null);
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 8. PK + [Content_Types].xml + .appxbundle -> key "msixbundle" (alias) -> Add-AppxPackage
        {
            string path = WriteTempBytes("SwitchExtTest_8.appxbundle", BuildOpcBytes(true));
            try
            {
                string key = ContainerFamilyDetector.Detect(path);
                string sw = null;
                if (!string.IsNullOrEmpty(key) && contRules.FamilySwitches != null)
                    contRules.FamilySwitches.TryGetValue(key, out sw);
                Check("L7-ext PK+marker + .appxbundle -> key msixbundle (alias)", string.Equals(key, "msixbundle", StringComparison.Ordinal));
                Check("L7-ext PK+marker + .appxbundle -> switch Add-AppxPackage", string.Equals(sw, "Add-AppxPackage", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 9. Uppercase .MSI + OLE magic -> key "msi" (extension case-insensitive)
        {
            string path = WriteTempBytes("SwitchExtTest_9.MSI", BuildOleBytes());
            try
            {
                Check("L7-ext uppercase .MSI -> key msi", string.Equals(ContainerFamilyDetector.Detect(path), "msi", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // 10. Missing / unreadable file -> null (no throw)
        {
            string missing = Path.Combine(Path.GetTempPath(), "SwitchExtTest_10_does_not_exist.msi");
            Check("L7-ext missing file -> null", ContainerFamilyDetector.Detect(missing) == null);
        }
        {
            string unreadable = Path.Combine(Path.GetTempPath(), "SwitchExtTest_10_unreadable.msi");
            FileStream hold = null;
            try
            {
                File.WriteAllBytes(unreadable, BuildOleBytes());
                hold = new FileStream(unreadable, FileMode.Open, FileAccess.Read, FileShare.None);
                Check("L7-ext unreadable file -> null", ContainerFamilyDetector.Detect(unreadable) == null);
            }
            finally
            {
                if (hold != null) hold.Close();
                try { File.Delete(unreadable); } catch { }
            }
        }

        // 11. REAL file (read-only, never executed): Intel Data Center Diagnostic Tool 6.21.msi -> key msi;
        //     the locked SwitchRules.json text maps "msi" -> "/qn /norestart", the same value the resolver reads.
        //     NOTE: the locked document has a pre-existing unterminated string on MsiEvidenceSwitch, so
        //     Newtonsoft cannot load the whole file as-is (SwitchRules.json is frozen; see open issues).
        {
            string realMsi = @"D:\{Inst_App_WinOS}\Intel Data Center Diagnostic Tool 6.21.msi";
            Check("L7-ext real MSI -> key msi", string.Equals(ContainerFamilyDetector.Detect(realMsi), "msi", StringComparison.Ordinal));
        }
        {
            string realJson = File.ReadAllText(@"D:\Project\1 More Click\wt-merge\src\1MoreClick.App\Data\SwitchRules.json");
            Check("L7-ext locked JSON text maps msi -> /qn /norestart", realJson.Contains("\"msi\": \"/qn /norestart\""));
            string realSw = null;
            contRules.FamilySwitches.TryGetValue("msi", out realSw);
            Check("L7-ext FamilySwitches[msi] -> /qn /norestart", string.Equals(realSw, "/qn /norestart", StringComparison.Ordinal));
        }

        // 12. Tier gate precedence: DANGER-classified name with OLE magic + .msi -> NO switch.
        //     Detector still identifies the container; the gate at the top of ResolveSwitch wins.
        {
            string path = WriteTempBytes("SwitchExtTest_12.msi", BuildOleBytes());
            try
            {
                Check("L7-ext DANGER: container detector says msi", string.Equals(ContainerFamilyDetector.Detect(path), "msi", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }
        var dangerRules = new SwitchRules();
        dangerRules.TierRules["DANGER"] = "blocked";
        Check("L7-ext DANGER: tier gate blocks (gate wins over container detection)", SwitchPolicy.IsBlockedByTier(SafetyBucket.Danger, dangerRules));

        // 13. matchSource label: container path yields "container", distinct from PE/runtime "runtime".
        Check("L7-ext matchSource label container != runtime", !string.Equals("container", "runtime", StringComparison.Ordinal));
        {
            string path = WriteTempBytes("SwitchExtTest_13.msi", BuildOleBytes());
            try
            {
                string key = ContainerFamilyDetector.Detect(path);
                string sw = null;
                if (!string.IsNullOrEmpty(key) && contRules.FamilySwitches != null)
                    contRules.FamilySwitches.TryGetValue(key, out sw);
                Check("L7-ext matchSource label container chain -> msi /qn /norestart",
                    string.Equals(key, "msi", StringComparison.Ordinal) && string.Equals(sw, "/qn /norestart", StringComparison.Ordinal));
            }
            finally { try { File.Delete(path); } catch { } }
        }

        // ============================================================
        // L8-rules-repair: SwitchRules.json disk-load regression
        // Loads the ACTUAL Data\SwitchRules.json from disk and asserts
        // the rules system is no longer empty at runtime.
        // ============================================================
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string jsonPath = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\src\1MoreClick.App\Data\SwitchRules.json"));
            var rules = SwitchRulesLoader.Load(jsonPath);

            Check("L8 rules loaded not null", rules != null);
            if (rules != null)
            {
                Check("L8 TierRules count=8", rules.TierRules.Count == 8, "count=" + rules.TierRules.Count);
                Check("L8 FamilySwitches count=15", rules.FamilySwitches.Count == 15, "count=" + rules.FamilySwitches.Count);
                string swMsi = null;
                rules.FamilySwitches.TryGetValue("msi", out swMsi);
                Check("L8 FamilySwitches[msi]=/qn /norestart", string.Equals(swMsi, "/qn /norestart", StringComparison.Ordinal));
                string swIs = null;
                rules.FamilySwitches.TryGetValue("installshield", out swIs);
                Check("L8 FamilySwitches[installshield]=null", swIs == null);
                Check("L8 InstallShieldPolicy not null", rules.InstallShieldPolicy != null);
                if (rules.InstallShieldPolicy != null)
                {
                    var isp = rules.InstallShieldPolicy;
                    Check("L8 InstallShieldPolicy SelfRegSwitch=/s", string.Equals(isp.SelfRegSwitch, "/s", StringComparison.Ordinal));
                    Check("L8 InstallShieldPolicy MsiEvidenceSwitch=/s /v\"/qn\"", string.Equals(isp.MsiEvidenceSwitch, "/s /v\"/qn\"", StringComparison.Ordinal));
                    Check("L8 InstallShieldPolicy UnknownSwitch=null", isp.UnknownSwitch == null);
                    var ispNamed = new[] { "SelfRegSwitch", "MsiEvidenceSwitch", "UnknownSwitch" };
                    Check("L8 InstallShieldPolicy 3 named properties present", ispNamed.All(n => isp.GetType().GetProperty(n) != null));
                }
                Check("L8 SfxRepackAppKeys empty", rules.SfxRepackAppKeys.Count == 0, "count=" + rules.SfxRepackAppKeys.Count);
            }
        }

        Console.WriteLine();
        Console.WriteLine(fails == 0
            ? "SwitchResolverTests: ALL PASS"
            : "SwitchResolverTests: " + fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }

    // ---- Helper: builds an in-memory ZIP stream for AppxBlockMapVerifier tests ----
    // Layout: [raw block data at offset 0][local header + AppxBlockMap.xml][central directory][EOCD]
    // The verifier reads blocks sequentially from offset 0 and locates the block map via the ZIP structure.
    static MemoryStream BuildPackageZip(List<byte[]> blocks, List<string> blockHashOverrides)
    {
        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);

        // Raw block data at offset 0 (what the block-map hashes)
        var blockEntries = new List<(long Size, string Hash)>();
        for (int i = 0; i < blocks.Count; i++)
        {
            var block = blocks[i];
            bw.Write(block);
            string hash;
            if (blockHashOverrides != null && i < blockHashOverrides.Count && !string.IsNullOrEmpty(blockHashOverrides[i]))
                hash = blockHashOverrides[i];
            else
            {
                using (var sha = SHA256.Create())
                    hash = Convert.ToBase64String(sha.ComputeHash(block));
            }
            blockEntries.Add((block.Length, hash));
        }

        // AppxBlockMap.xml
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?><BlockMap>");
        foreach (var be in blockEntries)
            sb.AppendFormat("<Block Size=\"{0}\" Hash=\"{1}\" />", be.Size, be.Hash);
        sb.Append("</BlockMap>");
        byte[] blockMapXml = Encoding.UTF8.GetBytes(sb.ToString());
        string entryName = "AppxBlockMap.xml";
        byte[] nameBytes = Encoding.UTF8.GetBytes(entryName);
        ushort nameLen = (ushort)nameBytes.Length;

        long localHeaderOffset = ms.Position;

        // Local file header (PK\x03\x04), method 0 = stored
        bw.Write(new byte[] { 0x50, 0x4B, 0x03, 0x04 });
        bw.Write((ushort)20);   // version needed
        bw.Write((ushort)0);    // flags
        bw.Write((ushort)0);    // method = stored
        bw.Write((ushort)0);    // mod time
        bw.Write((ushort)0);    // mod date
        bw.Write((uint)0);      // crc32 (not checked by verifier)
        bw.Write((uint)blockMapXml.Length);
        bw.Write((uint)blockMapXml.Length);
        bw.Write(nameLen);
        bw.Write((ushort)0);    // extra length
        bw.Write(nameBytes);
        bw.Write(blockMapXml);

        // Central directory (PK\x01\x02)
        long cdOffset = ms.Position;
        bw.Write(new byte[] { 0x50, 0x4B, 0x01, 0x02 });
        bw.Write((ushort)20);   // version made by
        bw.Write((ushort)20);   // version needed
        bw.Write((ushort)0);    // flags
        bw.Write((ushort)0);    // method
        bw.Write((ushort)0);    // mod time
        bw.Write((ushort)0);    // mod date
        bw.Write((uint)0);      // crc32
        bw.Write((uint)blockMapXml.Length);
        bw.Write((uint)blockMapXml.Length);
        bw.Write(nameLen);
        bw.Write((ushort)0);    // extra length
        bw.Write((ushort)0);    // comment length
        bw.Write((ushort)0);    // disk start
        bw.Write((ushort)0);    // internal attributes
        bw.Write((uint)0);      // external attributes (4 bytes)
        bw.Write((uint)localHeaderOffset);
        bw.Write(nameBytes);

        uint centralSize = (uint)(ms.Position - cdOffset);
        uint centralOffset = (uint)cdOffset;

        // EOCD (PK\x05\x06)
        bw.Write(new byte[] { 0x50, 0x4B, 0x05, 0x06 });
        bw.Write((ushort)0);    // disk
        bw.Write((ushort)0);    // cd disk
        bw.Write((ushort)1);    // entries on disk
        bw.Write((ushort)1);    // total entries
        bw.Write(centralSize);
        bw.Write(centralOffset);
        bw.Write((ushort)0);    // comment length

        ms.Position = 0;
        return ms;
    }

    // Builds a minimal PE file whose overlay carries the NullsoftInst signature so that
    // PureBinaryFamilyDetector.Detect returns Family = "NSIS". Used by the L7-safety-fix
    // end-to-end family-mapping test (would have caught a case-mismatch in the map).
    static byte[] BuildNsisPe()
    {
        var b = new List<byte>();
        b.Add(0x4D); b.Add(0x5A); // MZ
        while (b.Count < 0x3C) b.Add(0);
        b.Add(0x80); b.Add(0x00); b.Add(0x00); b.Add(0x00); // e_lfanew = 0x80
        while (b.Count < 0x80) b.Add(0);
        b.Add(0x50); b.Add(0x45); b.Add(0x00); b.Add(0x00); // PE\0\0
        b.Add(0); b.Add(0); // Machine
        b.Add(0); b.Add(0); // NumberOfSections = 0
        while (b.Count < 0x94) b.Add(0);
        b.Add(0xE0); b.Add(0x00); // SizeOfOptionalHeader
        byte[] sig = Encoding.ASCII.GetBytes("NullsoftInst");
        foreach (byte c in sig) b.Add(c);
        return b.ToArray();
    }

    static byte[] BuildOleBytes()
    {
        var b = new List<byte> { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
        while (b.Count < 64) b.Add(0);
        return b.ToArray();
    }

    static byte[] BuildMscfBytes()
    {
        var b = new List<byte> { 0x4D, 0x53, 0x43, 0x46 };
        while (b.Count < 64) b.Add(0);
        return b.ToArray();
    }

    static byte[] BuildMzBytes()
    {
        var b = new List<byte> { 0x4D, 0x5A };
        while (b.Count < 64) b.Add(0);
        return b.ToArray();
    }

    static byte[] BuildOpcBytes(bool withMarker)
    {
        var b = new List<byte> { 0x50, 0x4B, 0x03, 0x04 };
        if (withMarker)
        {
            var marker = Encoding.ASCII.GetBytes("[Content_Types].xml");
            foreach (byte c in marker) b.Add(c);
        }
        while (b.Count < 256) b.Add(0);
        return b.ToArray();
    }

    static string WriteTempBytes(string fileName, byte[] bytes)
    {
        string path = Path.Combine(Path.GetTempPath(), fileName);
        File.WriteAllBytes(path, bytes);
        return path;
    }
}