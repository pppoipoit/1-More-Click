using System;
using System.IO;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Safety bucket assigned to a detected installer entry.
    /// A future execution engine can refuse anything that is not <see cref="App"/>.
    /// </summary>
    public enum SafetyBucket
    {
        /// <summary>Looks like a normal application installer.</summary>
        App,
        /// <summary>Disk/USB format, imaging, MBR, BIOS/password or uninstall tool.</summary>
        Danger,
        /// <summary>-fix.exe virus remover / activator / crack-adjacent tool.</summary>
        RiskTool,
        /// <summary>Crack/keygen/patch/activator/loader suspect (word-bounded).</summary>
        SkipSuspect,
        /// <summary>ARM/IA64 installer on an x64/x86 target.</summary>
        ArchIncompatible,
        /// <summary>MSU targeting older Windows on a newer OS.</summary>
        OsIncompatible,
        /// <summary>Redist/SDK/payload/language-pack sub-component.</summary>
        Component,
        /// <summary>Self-extracting archive (WinRAR/7z), not an installer.</summary>
        SfxExtract,
        /// <summary>Too small to be a real installer.</summary>
        TooSmall,
        /// <summary>No install-family marker detected.</summary>
        NoMarker,
        /// <summary>Executable extension appears before the final extension (disguise).</summary>
        Suspicious,
        /// <summary>Final extension is not a recognized installer extension.</summary>
        Unknown,
        /// <summary>Script extension (.bat/.cmd/.com) — may execute but is unverified (amber).</summary>
        ScriptUnverified
    }

    /// <summary>
    /// OS + target-arch inputs for classification.
    ///
    /// Values come from the existing startup OS-detection
    /// (<see cref="OSCapabilityService.Current">OSCapabilityService</see>) and are
    /// wired into <see cref="Current"/> at app startup. They are injectable here so
    /// unit tests can override them without touching the machine.
    /// </summary>
    public class OsArchContext
    {
        /// <summary>"x64" | "x86" | "arm64" | "ia64"</summary>
        public string TargetArch { get; set; }
        /// <summary>True when the running OS is Windows 11 (build 22000+).</summary>
        public bool IsWin11OrNewer { get; set; }
        /// <summary>Detected OS version.</summary>
        public Version OsVersion { get; set; }

        /// <summary>
        /// Production context. Set from <see cref="OSCapabilityService.Current"/>
        /// at app startup. Defaults to a best-effort <see cref="FromEnvironment"/>
        /// fallback so the classifier never needs a null check.
        /// </summary>
        public static OsArchContext Current { get; set; }

        static OsArchContext() => Current = FromEnvironment();

        private static OsArchContext FromEnvironment()
        {
            var v = Environment.OSVersion.Version;
            return new OsArchContext
            {
                TargetArch = Environment.Is64BitOperatingSystem ? "x64" : "x86",
                IsWin11OrNewer = v >= new Version(10, 0, 22000),
                OsVersion = v
            };
        }
    }

    /// <summary>
    /// One detected installer entry (output of InstallerFamilyDetector).
    /// </summary>
    public class InstallerEntry
    {
        /// <summary>Full path to the installer file.</summary>
        public string FileName { get; set; }
        /// <summary>
        /// Installer family: nsis | inno | msi | msp | msu | wix | installshield |
        /// advinstaller | squirrel | setupfactory | 7zsfx | winrarsfx | ghost |
        /// no-marker | too-small.
        /// </summary>
        public string Family { get; set; }
        /// <summary>Candidate silent switch for the family (from the detector).</summary>
        public string CandidateSilentSwitch { get; set; }
    }

    /// <summary>
    /// Pure, testable safety classifier: one detected entry -&gt; one SafetyBucket.
    /// No registry access, no file I/O, no process execution.
    /// </summary>
    public sealed class InstallerSafetyClassifier
    {
        private readonly OsArchContext _os;

        /// <summary>
        /// Creates a classifier using the production <see cref="OsArchContext.Current"/>
        /// (wired from OSCapabilityService at app startup; environment fallback otherwise).
        /// </summary>
        public InstallerSafetyClassifier() : this(null) { }

        /// <summary>
        /// Creates a classifier. When <paramref name="os"/> is null the production
        /// <see cref="OsArchContext.Current"/> is used (wired from OSCapabilityService
        /// at app startup; environment fallback otherwise). Tests should pass their
        /// own OsArchContext.
        /// </summary>
        public InstallerSafetyClassifier(OsArchContext os = null)
        {
            _os = os ?? OsArchContext.Current;
        }

        /// <summary>Classification result: bucket plus the rule id that decided it.</summary>
        public sealed class SafetyClassification
        {
            public SafetyBucket Bucket { get; }
            public string RuleId { get; }
            public string Reason { get; }
            public SafetyClassification(SafetyBucket bucket, string ruleId, string reason)
            {
                Bucket = bucket; RuleId = ruleId; Reason = reason;
            }
        }

        /// <summary>Classifies a single detected entry with the deciding rule id.</summary>
        public SafetyClassification ClassifyDetailed(InstallerEntry entry)
        {
            // G0: null entry.
            if (entry == null)
                return new SafetyClassification(SafetyBucket.Unknown, "G0-null-entry", "entry is null");

            var file = entry.FileName ?? string.Empty;

            // G1: unparseable name (empty, trailing dot/space, or invalid path chars).
            if (string.IsNullOrEmpty(file) || file.EndsWith(".") || file.EndsWith(" "))
                return new SafetyClassification(SafetyBucket.Unknown, "G1-parse-failure", "unparseable file name");

            string finalExt;
            try { finalExt = Path.GetExtension(file) ?? string.Empty; }
            catch (Exception ex)
            {
                return new SafetyClassification(SafetyBucket.Unknown, "G1-parse-failure",
                    "invalid path: " + ex.Message);
            }

            var lower = file.ToLowerInvariant();

            // R1: double-extension disguise — an executable extension before the final
            // extension (e.g. "mrt.exe._p", "setup.exe.txt", "a.exe.exe"). Checked
            // before the whitelist so disguised files classify Suspicious, not Unknown.
            if (SafetyRules.IsDoubleExtensionDisguise(lower))
                return new SafetyClassification(SafetyBucket.Suspicious, "R1-double-extension",
                    "executable extension before final extension");

            // Script: .bat / .cmd / .com → ScriptUnverified (amber), never green.
            // Checked before W1 so scripts are not lumped with generic Unknown.
            if (SafetyRules.IsScriptExtension(finalExt))
                return new SafetyClassification(SafetyBucket.ScriptUnverified, "S3-script-unverified",
                    "script extension '" + finalExt + "' is unverified");

            // W1: final extension must be in the installer whitelist.
            if (!SafetyRules.IsInstallerExtension(finalExt))
                return new SafetyClassification(SafetyBucket.Unknown, "W1-not-installer-ext",
                    "final extension '" + finalExt + "' is not in the installer whitelist");

            var family = entry.Family ?? string.Empty;

            // Priority order (first match wins):
            // Danger &gt; RiskTool &gt; SkipSuspect &gt; ArchIncompatible &gt; OsIncompatible
            // &gt; Component &gt; SfxExtract &gt; TooSmall &gt; NoMarker &gt; App
            if (SafetyRules.IsDanger(file)) return new SafetyClassification(SafetyBucket.Danger, "D1-danger", "dangerous tool name");
            if (SafetyRules.IsRiskTool(file)) return new SafetyClassification(SafetyBucket.RiskTool, "R2-risk-tool", "risk-tool name");
            if (SafetyRules.IsSkipSuspect(file)) return new SafetyClassification(SafetyBucket.SkipSuspect, "S1-skip-suspect", "suspect crack/keygen/patch/activator/loader name");
            if (SafetyRules.IsArchIncompatible(file, _os)) return new SafetyClassification(SafetyBucket.ArchIncompatible, "A1-arch-incompatible", "ARM/IA64 installer on x86/x64 target");
            if (SafetyRules.IsOsIncompatible(file, family, _os)) return new SafetyClassification(SafetyBucket.OsIncompatible, "O1-os-incompatible", "MSU targets older Windows on newer OS");
            if (SafetyRules.IsComponent(file)) return new SafetyClassification(SafetyBucket.Component, "C1-component", "redist/SDK/payload sub-component path");
            if (SafetyRules.IsSfxExtract(family)) return new SafetyClassification(SafetyBucket.SfxExtract, "X1-sfx-extract", "self-extracting archive family");
            if (SafetyRules.IsTooSmall(family)) return new SafetyClassification(SafetyBucket.TooSmall, "T1-too-small", "too-small family");
            if (SafetyRules.IsNoMarker(family)) return new SafetyClassification(SafetyBucket.NoMarker, "N1-no-marker", "no install-family marker detected");

            // M1: env/t2_map must agree for green ("App"); a non-APP entry demotes to Unknown.
            if (!SafetyRules.T2MapAgrees(file))
                return new SafetyClassification(SafetyBucket.Unknown, "M1-t2map-disagrees", "t2_map lists the file as non-installer/unsafe");

            // W2: green "App".
            return new SafetyClassification(SafetyBucket.App, "W2-installer-ext",
                "whitelisted final extension, no disguise, t2_map agrees");
        }

        /// <summary>Classifies a single detected entry (bucket only).</summary>
        public SafetyBucket Classify(InstallerEntry entry) => ClassifyDetailed(entry).Bucket;
    }
}
