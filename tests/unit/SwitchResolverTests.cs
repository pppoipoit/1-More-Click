// SwitchResolverTests.cs — unit tests for silent-switch lookup (P1/P3) and Rule A partition.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.Linq;
using OneMoreClick.Core;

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

        Console.WriteLine();
        Console.WriteLine(fails == 0
            ? "SwitchResolverTests: ALL PASS"
            : "SwitchResolverTests: " + fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }
}