// SwitchPolicy.cs — fail-closed safety/tier policy for silent-switch resolution.
// Pure static helper: no I/O, no process launch, no UI. Net48-safe C#
// (no nullable annotations, no C#8+, no $"" string interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using OneMoreClick.Core;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Fail-closed policy that decides whether a safety bucket may receive a silent
    /// switch. Mirrors the owner-approved Core execution gate
    /// (<see cref="InstallerSafetyTests"/>: run set = [App, ScriptUnverified];
    /// Unknown and Suspicious are excluded). Only tiers with an explicitly recognised
    /// non-blocking value ("conditional") are non-blocking.
    /// </summary>
    public static class SwitchPolicy
    {
        /// <summary>
        /// Maps a SafetyBucket to the tier key used by SwitchRules.TierRules.
        /// Returns null when the bucket has no owner-approved tier (fail closed).
        /// </summary>
        public static string BucketToTierKey(SafetyBucket bucket)
        {
            switch (bucket)
            {
                case SafetyBucket.Danger: return "DANGER";
                case SafetyBucket.RiskTool: return "RISK-TOOL";
                case SafetyBucket.SkipSuspect: return "SKIP-SUSPECT";
                case SafetyBucket.SfxExtract: return "SFX-EXTRACT";
                case SafetyBucket.App: return "APP";
                case SafetyBucket.Component: return "COMPONENT";
                case SafetyBucket.ScriptUnverified: return "OTHER";
                default: return null;
            }
        }

        /// <summary>
        /// Fail-closed: blocked unless the bucket maps to a tier whose TierRules value
        /// is exactly "conditional" (ordinal, case-insensitive).
        /// </summary>
        public static bool IsBlockedByTier(SafetyBucket bucket, SwitchRules rules, string appKey = null)
        {
            // rules null or TierRules null => nothing is authorised (fail closed).
            if (rules == null || rules.TierRules == null) return true;

            string tier = BucketToTierKey(bucket);
            // unmapped bucket => no tier => blocked.
            if (string.IsNullOrEmpty(tier)) return true;

            // key absent from TierRules => blocked.
            if (!rules.TierRules.ContainsKey(tier)) return true;

            string value = rules.TierRules[tier];
            // null/empty/unrecognised value => blocked.
            if (string.IsNullOrEmpty(value)) return true;
            if (!string.Equals(value, "conditional", StringComparison.OrdinalIgnoreCase))
            {
                // "blocked" => blocked.
                if (string.Equals(value, "blocked", StringComparison.OrdinalIgnoreCase)) return true;
                // "blocked-unless-repack" => blocked unless appKey in SfxRepackAppKeys.
                if (string.Equals(value, "blocked-unless-repack", StringComparison.OrdinalIgnoreCase))
                {
                    if (rules.SfxRepackAppKeys == null) return true;
                    if (string.IsNullOrEmpty(appKey)) return true;
                    foreach (string k in rules.SfxRepackAppKeys)
                    {
                        if (k != null && string.Equals(k, appKey, StringComparison.OrdinalIgnoreCase))
                            return false; // repack override authorised
                    }
                    return true;
                }
                // any other value is unrecognised => blocked (fail closed).
                return true;
            }
            return false; // "conditional" => not blocked (runnable)
        }

        /// <summary>True when the item's real safety bucket permits execution. Fail-closed.</summary>
        public static bool IsRunnable(SafetyBucket bucket, SwitchRules rules, string appKey = null)
        {
            return !IsBlockedByTier(bucket, rules, appKey);
        }

        /// <summary>
        /// Maps the detector's family string to a SwitchRules.json family key using
        /// ordinal case-insensitive comparison against the ACTUAL detector output names.
        /// Only the key is returned; the switch is read from SwitchRules.FamilySwitches.
        /// Never read InstallerFamilyDetector.FamilyTable / CandidateArgs /
        /// FamilyCandidateArgs (7zsfx="-y", winrarsfx="-s", installshield malformed,
        /// ghost family absent from JSON).
        /// </summary>
        public static string MapDetectorFamilyToRuleKey(string detectorFamily)
        {
            if (string.IsNullOrEmpty(detectorFamily)) return null;
            if (string.Equals(detectorFamily, "NSIS", StringComparison.OrdinalIgnoreCase)) return "nsis";
            if (string.Equals(detectorFamily, "Inno", StringComparison.OrdinalIgnoreCase)) return "inno";
            if (string.Equals(detectorFamily, "WiX", StringComparison.OrdinalIgnoreCase)) return "wix";
            if (string.Equals(detectorFamily, "InstallShield", StringComparison.OrdinalIgnoreCase)) return "installshield";
            if (string.Equals(detectorFamily, "7zSFX", StringComparison.OrdinalIgnoreCase)) return "7zsfx";
            if (string.Equals(detectorFamily, "SFX-RAR4", StringComparison.OrdinalIgnoreCase)) return "winrarsfx";
            if (string.Equals(detectorFamily, "SFX-RAR5", StringComparison.OrdinalIgnoreCase)) return "winrarsfx";
            return null;
        }
    }
}
