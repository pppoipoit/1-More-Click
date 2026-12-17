// SwitchRules.cs — risk-tier / family-switch / install-shield / sfx-repack rules as owner-editable data.
// All policy decisions are encoded here; the resolver contains no hardcoded tier or switch logic.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Owner-editable rule set loaded from Data\\SwitchRules.json.
    /// Missing file -> empty rules (no switches will be issued).
    /// </summary>
    public class SwitchRules
    {
        /// <summary>Installer family -> silent switch (null = conditional / not runnable by rule).</summary>
        public Dictionary<string, string> FamilySwitches { get; set; }
        /// <summary>Bucket/tier -> "blocked" | "blocked-unless-repack" | "conditional" | other.</summary>
        public Dictionary<string, string> TierRules { get; set; }
        /// <summary>AppKeys allowed to run as SFX repack (inner installer family switch applies).</summary>
        public List<string> SfxRepackAppKeys { get; set; }
        /// <summary>InstallShield subtype resolution policy (P3).</summary>
        public InstallShieldPolicy InstallShieldPolicy { get; set; }

        public SwitchRules()
        {
            FamilySwitches = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            TierRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            SfxRepackAppKeys = new List<string>();
            InstallShieldPolicy = new InstallShieldPolicy();
        }
    }

    public class InstallShieldPolicy
    {
        /// <summary>Marker token scanned in the CSV Hits column for the ISSELFREG subtype.</summary>
        public string IsSelfRegMarker { get; set; }
        /// <summary>Switch issued for the ISSELFREG subtype.</summary>
        public string SelfRegSwitch { get; set; }
        /// <summary>Switch issued when embedded-MSI evidence exists (sibling .msi / MSI marker).</summary>
        public string MsiEvidenceSwitch { get; set; }
        /// <summary>Switch issued when the subtype cannot be evidenced (null = not runnable).</summary>
        public string UnknownSwitch { get; set; }

        public InstallShieldPolicy()
        {
            IsSelfRegMarker = "ISSELFREG";
            SelfRegSwitch = "/s";
            MsiEvidenceSwitch = "/s /v\"/qn\"";
            UnknownSwitch = null;
        }
    }
}