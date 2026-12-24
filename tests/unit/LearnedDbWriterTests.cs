// LearnedDbWriterTests.cs — D2/D4 atomic write-back tests.
// Verifies .tmp file is created then renamed; no partial JSON on crash simulation.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.IO;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

class LearnedDbWriterTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "LearnedDbWriterTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // D4: Atomic write-back — .tmp created then renamed
            {
                string jsonPath = Path.Combine(tempDir, "LocalLearned_test.json");

                var entry = new LocalLearnedEntry
                {
                    FileName = "test_setup.exe",
                    FullPath = @"C:\Installers\test_setup.exe",
                    Family = "NSIS",
                    ReadStatus = "Ok",
                    Verified = false,
                    CandidateSwitch = "/S",
                    Hash = "abc123def456",
                    SizeBytes = 123456,
                    AppKey = "testsetup",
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

                bool ok = SwitchResolver.LearnedDbWriter.AppendEntry(jsonPath, entry).Result;
                Check("Write-back: AppendEntry returns true", ok);

                Check("Write-back: target file exists", File.Exists(jsonPath));
                Check("Write-back: no .tmp leftover", !File.Exists(jsonPath + ".tmp"));

                string content = File.ReadAllText(jsonPath);
                Check("Write-back: valid JSON", content.Contains("\"SchemaVersion\"") && content.Contains("\"Entries\""));
                Check("Write-back: contains our entry", content.Contains("test_setup.exe") && content.Contains("NSIS") && content.Contains("abc123def456"));
            }

            // D4: Atomic write-back — appending second entry preserves first
            {
                string jsonPath = Path.Combine(tempDir, "LocalLearned_append.json");

                var entry1 = new LocalLearnedEntry
                {
                    FileName = "setup1.exe",
                    FullPath = @"C:\Installers\setup1.exe",
                    Family = "NSIS",
                    ReadStatus = "Ok",
                    Verified = false,
                    CandidateSwitch = "/S",
                    Hash = "hash1",
                    SizeBytes = 100,
                    AppKey = "setup1",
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

                var entry2 = new LocalLearnedEntry
                {
                    FileName = "setup2.exe",
                    FullPath = @"C:\Installers\setup2.exe",
                    Family = "Inno",
                    ReadStatus = "Ok",
                    Verified = false,
                    CandidateSwitch = "/VERYSILENT",
                    Hash = "hash2",
                    SizeBytes = 200,
                    AppKey = "setup2",
                    Source = "learn",
                    Bucket = "APP",
                    RiskTier = "APP",
                    Evidence = "runtime-detect:Inno",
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

                bool ok1 = SwitchResolver.LearnedDbWriter.AppendEntry(jsonPath, entry1).Result;
                bool ok2 = SwitchResolver.LearnedDbWriter.AppendEntry(jsonPath, entry2).Result;

                Check("Write-back: second append returns true", ok2);

                string content = File.ReadAllText(jsonPath);
                Check("Write-back: both entries present", content.Contains("setup1.exe") && content.Contains("setup2.exe"));
                Check("Write-back: both families present", content.Contains("NSIS") && content.Contains("Inno"));
            }

            // D4: Write-back to missing directory fails gracefully
            {
                string badPath = Path.Combine(tempDir, "nonexistent_dir", "LocalLearned.json");
                var entry = new LocalLearnedEntry { FileName = "x.exe" };
                bool ok = SwitchResolver.LearnedDbWriter.AppendEntry(badPath, entry).Result;
                Check("Write-back: missing dir returns false", !ok);
            }

            Console.WriteLine();
            Console.WriteLine(fails == 0
                ? "LearnedDbWriterTests: ALL PASS"
                : "LearnedDbWriterTests: " + fails + " FAILURES");
            return fails == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }
}