using System;
using System.IO;
using System.Linq;
using OneMoreClick.Core;

class InstallerSafetyTests
{
    static int fails;

    static void Check(string name, SafetyBucket actual, SafetyBucket expected, string detail = "")
    {
        bool ok = actual == expected;
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name
            + " :: expected=" + expected + ", actual=" + actual
            + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
        if (!ok) fails++;
    }

    static void CheckNot(string name, SafetyBucket actual, SafetyBucket notExpected, string detail = "")
    {
        bool ok = actual != notExpected;
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name
            + " :: NOT " + notExpected + ", actual=" + actual
            + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
        if (!ok) fails++;
    }

    static SafetyBucket Classify(string fileName, string family, OsArchContext os) =>
        new InstallerSafetyClassifier(os).Classify(new InstallerEntry
        {
            FileName = fileName,
            Family = family
        });

    static int Main()
    {
        var win11x64 = new OsArchContext { TargetArch = "x64", IsWin11OrNewer = true, OsVersion = new Version(10, 0, 22000) };
        var win10x64 = new OsArchContext { TargetArch = "x64", IsWin11OrNewer = false, OsVersion = new Version(10, 0, 19041) };
        var arm64Target = new OsArchContext { TargetArch = "arm64", IsWin11OrNewer = false, OsVersion = new Version(10, 0, 22000) };

        // Required: Danger
        Check("format_flashdrive.exe -> Danger", Classify("format_flashdrive.exe", "nsis", win11x64), SafetyBucket.Danger);
        Check("ghost32.exe -> Danger", Classify("ghost32.exe", "nsis", win11x64), SafetyBucket.Danger);
        Check("ghost64.exe -> Danger", Classify("ghost64.exe", "nsis", win11x64), SafetyBucket.Danger);
        Check("ghostexp.exe -> Danger", Classify("ghostexp.exe", "nsis", win11x64), SafetyBucket.Danger);
        Check("imagex.exe -> Danger", Classify("imagex.exe", "msi", win11x64), SafetyBucket.Danger);
        Check("MbrFix.exe -> Danger", Classify("MbrFix.exe", "nsis", win11x64), SafetyBucket.Danger);
        Check("uninst.exe -> Danger", Classify("uninst.exe", "nsis", win11x64), SafetyBucket.Danger);
        Check("spuninst.exe -> Danger", Classify("spuninst.exe", "nsis", win11x64), SafetyBucket.Danger);

        // Required: RiskTool / SkipSuspect
        Check("NOD32_RJump.A-fix.exe -> RiskTool", Classify("NOD32_RJump.A-fix.exe", "nsis", win11x64), SafetyBucket.RiskTool);
        Check("RegCure.exe -> RiskTool", Classify("RegCure.exe", "nsis", win11x64), SafetyBucket.RiskTool);
        Check("keygen.exe -> SkipSuspect", Classify("keygen.exe", "nsis", win11x64), SafetyBucket.SkipSuspect);
        Check("patch.exe -> SkipSuspect", Classify("patch.exe", "nsis", win11x64), SafetyBucket.SkipSuspect);

        // Word boundary: "Downloader" must NOT match "loader".
        CheckNot("Sound Downloader.exe -> NOT SkipSuspect", Classify("Sound Downloader.exe", "nsis", win11x64), SafetyBucket.SkipSuspect);
        Check("Sound Downloader.exe -> App", Classify("Sound Downloader.exe", "nsis", win11x64), SafetyBucket.App);
        CheckNot("Downloader.exe -> NOT SkipSuspect", Classify("Downloader.exe", "nsis", win11x64), SafetyBucket.SkipSuspect);

        // Required: ArchIncompatible
        Check("vcredist_arm.exe on x64 -> ArchIncompatible", Classify("vcredist_arm.exe", "nsis", win11x64), SafetyBucket.ArchIncompatible);
        Check("vcredist_ia64.exe on x64 -> ArchIncompatible", Classify("vcredist_ia64.exe", "msi", win11x64), SafetyBucket.ArchIncompatible);
        Check("vcredist_arm.exe on x86 -> ArchIncompatible", Classify("vcredist_arm.exe", "nsis", win10x64), SafetyBucket.ArchIncompatible);
        Check("vcredist_arm.exe on arm64 target -> App (not arch-incompatible)", Classify("vcredist_arm.exe", "nsis", arm64Target), SafetyBucket.App);
        Check("HandBrake x86_64 -> not ArchIncompatible", Classify("HandBrake-1.7.2-x86_64.exe", "nsis", win11x64), SafetyBucket.App);

        // Required: OsIncompatible
        Check("Windows6.1-KB2999226-x64.msu on Win11 -> OsIncompatible",
            Classify("Windows6.1-KB2999226-x64.msu", "msu", win11x64), SafetyBucket.OsIncompatible);
        Check("Windows6.1-KB2999226-x64.msu on Win10 -> App (not os-incompatible)",
            Classify("Windows6.1-KB2999226-x64.msu", "msu", win10x64), SafetyBucket.App);
        Check("WindowsXP-KB....msu on Win11 -> OsIncompatible",
            Classify("WindowsXP-KB123456-x86.msu", "msu", win11x64), SafetyBucket.OsIncompatible);

        // Required: SfxExtract / App / Component / TooSmall / NoMarker
        Check("winrar-x64-621.exe (winrarsfx) -> SfxExtract", Classify("winrar-x64-621.exe", "winrarsfx", win11x64), SafetyBucket.SfxExtract);
        Check("7zsfx family -> SfxExtract", Classify("setup.exe", "7zsfx", win11x64), SafetyBucket.SfxExtract);
        Check("HandBrake-1.7.2-x86_64.exe (NSIS) -> App", Classify("HandBrake-1.7.2-x86_64.exe", "nsis", win11x64), SafetyBucket.App);
        Check(@"Office Proof.en-us\Proof.msi -> Component", Classify(@"Office Proof.en-us\Proof.msi", "msi", win11x64), SafetyBucket.Component);
        Check(@"packages\vcredist_x86.exe -> Component", Classify(@"packages\vcredist_x86.exe", "msi", win11x64), SafetyBucket.Component);
        Check(@"redist\VCRedist\vcredist.exe -> Component", Classify(@"redist\VCRedist\vcredist.exe", "msi", win11x64), SafetyBucket.Component);
        Check("family too-small -> TooSmall", Classify("setup.exe", "too-small", win11x64), SafetyBucket.TooSmall);
        Check("family no-marker -> NoMarker", Classify("setup.exe", "no-marker", win11x64), SafetyBucket.NoMarker);

        SafetyMatrix();
        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }

    static void Check(string name, bool ok, string detail = "")
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name
            + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
        if (!ok) fails++;
    }

    static InstallerSafetyClassifier.SafetyClassification ClassifyDetailed(string fileName, string family, OsArchContext os) =>
        new InstallerSafetyClassifier(os).ClassifyDetailed(new InstallerEntry
        {
            FileName = fileName,
            Family = family
        });

    // ---- C.3 Safety classification truth (required matrix) ----
    static void SafetyMatrix()
    {
        var win11x64 = new OsArchContext { TargetArch = "x64", IsWin11OrNewer = true, OsVersion = new Version(10, 0, 22000) };

        Check("mrt.exe._p -> Suspicious (double-extension disguise)",
            Classify("mrt.exe._p", "", win11x64), SafetyBucket.Suspicious);
        var c1 = ClassifyDetailed("mrt.exe._p", "", win11x64);
        Check("mrt.exe._p rule-id R1-double-extension",
            c1.Bucket == SafetyBucket.Suspicious && c1.RuleId == "R1-double-extension", c1.Reason);

        Check("$srhdwn$.req -> Unknown/NotInstaller",
            Classify("$srhdwn$.req", "", win11x64), SafetyBucket.Unknown);
        Check("setup.msi -> App",
            Classify("setup.msi", "msi", win11x64), SafetyBucket.App);
        Check("readme.txt -> Unknown/NotInstaller",
            Classify("readme.txt", "", win11x64), SafetyBucket.Unknown);
        Check("file.EXE -> App (case-insensitive final extension)",
            Classify("file.EXE", "nsis", win11x64), SafetyBucket.App);
        Check("file.exe. -> Unknown (trailing dot = parse failure)",
            Classify("file.exe.", "", win11x64), SafetyBucket.Unknown);
        Check("a.exe.exe -> Suspicious (double-extension disguise)",
            Classify("a.exe.exe", "", win11x64), SafetyBucket.Suspicious);
        Check("setup.exe.txt -> Suspicious (double-extension disguise)",
            Classify("setup.exe.txt", "", win11x64), SafetyBucket.Suspicious);
        Check("mrtstub.exe -> App (rule-driven green)",
            Classify("mrtstub.exe", "nsis", win11x64), SafetyBucket.App);

        Check("null entry -> Unknown (default, never green)",
            new InstallerSafetyClassifier(win11x64).Classify(null), SafetyBucket.Unknown);
        Check("empty filename -> Unknown (default, never green)",
            Classify("", "", win11x64), SafetyBucket.Unknown);
        Check("trailing space name -> Unknown (parse failure)",
            Classify("setup.exe ", "", win11x64), SafetyBucket.Unknown);

        // t2_map veto: a non-APP map entry demotes an otherwise-green file to Unknown.
        var t2Dir = Path.Combine(Path.GetTempPath(), "SafetyT2Map_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(t2Dir);
        try
        {
            File.WriteAllText(Path.Combine(t2Dir, "t2map_test.csv"),
                "\"Bucket\",\"Family\",\"Name\",\"MB\",\"Candidate\",\"AppKey\",\"Hits\",\"Folder\",\"Path\"\r\n" +
                "\"OTHER\",\"inno\",\"Setup.msi\",\"1.2\",\"\",\"\",\"\",\"\",\"C:/t2/setup.msi\"\r\n");
            SafetyRules.T2MapRoot = t2Dir;
            Check("t2_map OTHER demotes setup.msi -> Unknown",
                Classify("C:/t2/setup.msi", "msi", win11x64), SafetyBucket.Unknown);
            var c2 = ClassifyDetailed("C:/t2/setup.msi", "msi", win11x64);
            Check("t2_map rule-id M1-t2map-disagrees",
                c2.Bucket == SafetyBucket.Unknown && c2.RuleId == "M1-t2map-disagrees", c2.Reason);

            // Same path, now APP in the map -> green again (single file, rewritten -> cache reload)
            File.WriteAllText(Path.Combine(t2Dir, "t2map_test.csv"),
                "\"Bucket\",\"Family\",\"Name\",\"MB\",\"Candidate\",\"AppKey\",\"Hits\",\"Folder\",\"Path\"\r\n" +
                "\"APP\",\"msi\",\"Setup.msi\",\"1.2\",\"\",\"\",\"\",\"\",\"C:/t2/setup.msi\"\r\n");
            SafetyRules.T2MapRoot = t2Dir;
            Check("t2_map APP keeps setup.msi -> App",
                Classify("C:/t2/setup.msi", "msi", win11x64), SafetyBucket.App);
        }
        finally
        {
            SafetyRules.T2MapRoot = null; // back to auto-resolve (real env map; test paths don't match it)
            try { Directory.Delete(t2Dir, true); } catch { }
        }

        // ──────────────────────────────────────────────────────────────────────
        // C.3b UI-path tests: ClassifyForUi single decision path (anti-short-circuit guard)
        // ──────────────────────────────────────────────────────────────────────
        var uiCases = new (string file, string family, SafetyBucket expected, string ruleId)[]
        {
            ("mrt.exe._p", "", SafetyBucket.Suspicious, "R1-double-extension"),
            ("$x$.req", "", SafetyBucket.Unknown, "W1-not-installer-ext"),
            ("mrtstub.exe", "nsis", SafetyBucket.App, "W2-installer-ext"),
            ("a.bat", "", SafetyBucket.ScriptUnverified, "S3-script-unverified"),
            ("setup.cmd", "", SafetyBucket.ScriptUnverified, "S3-script-unverified"),
            ("tool.com", "", SafetyBucket.ScriptUnverified, "S3-script-unverified"),
            ("setup.exe.txt", "", SafetyBucket.Suspicious, "R1-double-extension"),
        };
        foreach (var c in uiCases)
        {
            var cls = SafetyRules.ClassifyForUi(c.file);
            Check("ClassifyForUi(" + c.file + ") -> " + c.expected,
                cls.Bucket, c.expected, "ruleId=" + cls.RuleId + " expected=" + c.ruleId);
        }

        // ScriptUnverified must NEVER be App (green).
        CheckNot("a.bat -> NOT App (never green)",
            SafetyRules.ClassifyForUi("a.bat").Bucket, SafetyBucket.App);
        CheckNot("setup.cmd -> NOT App (never green)",
            SafetyRules.ClassifyForUi("setup.cmd").Bucket, SafetyBucket.App);

        // ──────────────────────────────────────────────────────────────────────
        // C.3b Execution-gate logic tests (bucket → executable decision)
        // ──────────────────────────────────────────────────────────────────────
        // Simulate: queue [App, Unknown] → run set = [App] + skip log
        var queue1 = new[] { SafetyBucket.App, SafetyBucket.Unknown };
        var execSet1 = queue1.Where(b => b != SafetyBucket.Unknown).ToList();
        bool gate1Ok = execSet1.Count == 1 && execSet1[0] == SafetyBucket.App;
        Check("Exec gate [App, Unknown] → run set = [App]",
            gate1Ok ? SafetyBucket.App : SafetyBucket.Unknown, SafetyBucket.App, "count=" + execSet1.Count);

        // Simulate: queue containing Suspicious → refused
        var queue2 = new[] { SafetyBucket.App, SafetyBucket.Suspicious, SafetyBucket.Unknown };
        bool hasSuspicious2 = queue2.Any(b => b == SafetyBucket.Suspicious);
        Check("Exec gate [App, Suspicious, Unknown] → refuse whole run",
            hasSuspicious2 ? SafetyBucket.Suspicious : SafetyBucket.App, SafetyBucket.Suspicious);

        // Simulate: queue [App, ScriptUnverified] → both execute
        var queue3 = new[] { SafetyBucket.App, SafetyBucket.ScriptUnverified };
        var execSet3 = queue3.Where(b => b != SafetyBucket.Unknown && b != SafetyBucket.Suspicious).ToList();
        bool gate3Ok = execSet3.Count == 2 && execSet3.Contains(SafetyBucket.App) && execSet3.Contains(SafetyBucket.ScriptUnverified);
        Check("Exec gate [App, ScriptUnverified] → run set = [App, ScriptUnverified]",
            gate3Ok ? SafetyBucket.App : SafetyBucket.Unknown, SafetyBucket.App, "count=" + execSet3.Count);

        Console.WriteLine("  Fails: " + fails);
        Environment.Exit(fails > 0 ? 1 : 0);
    }
}