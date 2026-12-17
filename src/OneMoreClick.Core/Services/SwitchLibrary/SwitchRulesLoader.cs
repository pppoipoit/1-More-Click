// SwitchRulesLoader.cs — loads Data\\SwitchRules.json (rules as data).
// Missing/unreadable file -> empty rules, never throws. Logs through an optional diagnostics hook.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    public static class SwitchRulesLoader
    {
        /// <summary>Optional diagnostics hook.</summary>
        public static Action<string> Log { get; set; }

        /// <summary>
        /// Load SwitchRules from jsonPath. Missing/invalid file -> empty rules; never throws.
        /// </summary>
        public static SwitchRules Load(string jsonPath)
        {
            var empty = new SwitchRules();
            try
            {
                if (string.IsNullOrEmpty(jsonPath)) return empty;
                if (!File.Exists(jsonPath))
                {
                    Log?.Invoke("[RULES] missing SwitchRules.json - no switches will be issued");
                    return empty;
                }

                string json;
                try
                {
                    json = File.ReadAllText(jsonPath, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Log?.Invoke("[RULES] failed to read SwitchRules.json: " + ex.Message);
                    return empty;
                }
                if (string.IsNullOrEmpty(json)) return empty;

                SwitchRules parsed;
                try
                {
                    parsed = JsonConvert.DeserializeObject<SwitchRules>(json);
                }
                catch (Exception ex)
                {
                    Log?.Invoke("[RULES] failed to parse SwitchRules.json: " + ex.Message);
                    return empty;
                }
                if (parsed == null) return empty;

                // Normalize null containers so callers never null-check.
                if (parsed.FamilySwitches == null) parsed.FamilySwitches = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (parsed.TierRules == null) parsed.TierRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (parsed.SfxRepackAppKeys == null) parsed.SfxRepackAppKeys = new List<string>();
                if (parsed.InstallShieldPolicy == null) parsed.InstallShieldPolicy = new InstallShieldPolicy();

                return parsed;
            }
            catch (Exception ex)
            {
                Log?.Invoke("[RULES] unexpected error loading SwitchRules.json: " + ex.Message);
                return empty;
            }
        }
    }
}