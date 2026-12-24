// SwitchResolver.cs — pure silent-switch lookup + risk-tier enforcement (T4).
// Loads SilentSwitchDB, LocalLearnedDB, ChocolateySwitchDB from the app's Data folder.
// Moved here from OneMoreClick.Core (namespace change only, behavior identical).
// Lookup precedence (P3): SilentSwitchDB (curated) > LocalLearned Verified=true > LocalLearned CandidateSwitch.
// Exact filename match only (P1), case-insensitive, after trimming. No fuzzy matching.
// ChocolateySwitchDB is reference data only (P2) — never auto-assigns a switch.
// T4 enforcement (Resolve): tier gate (P1) BEFORE family switch; then SwitchRules.json family
// switch; then curated SilentSwitchDB override wins (curated > rules > none).
// msix rows additionally pass the P4 BlockMap gate at resolve time.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OneMoreClick.Core;
using Newtonsoft.Json;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Result of a silent-switch lookup / resolve.
    /// </summary>
    public class SwitchLookupResult
    {
        /// <summary> "ss" = SilentSwitchDB curated, "rules" = SwitchRules.json family switch,
        /// "none" = no match / blocked. </summary>
        public string MatchSource { get; set; }
        /// <summary> The resolved silent switch, or null if no match. </summary>
        public string Switch { get; set; }
        /// <summary> Installer family from the matched source, or null. </summary>
        public string Family { get; set; }
        /// <summary> Risk tier applied by the tier gate (P1), or null when no tier rule matches. </summary>
        public string Tier { get; set; }
        /// <summary> Skip reason when Switch is null (e.g. "risk-blocked tier=DANGER", "blockmap-failed"). </summary>
        public string Reason { get; set; }

        public SwitchLookupResult()
        {
            MatchSource = "none";
            Switch = null;
            Family = null;
            Tier = null;
            Reason = null;
        }
    }

    /// <summary>
    /// Container for all loaded switch databases.
    /// </summary>
    public class SwitchDbContext
    {
        public SilentSwitchDB SilentSwitchDb { get; set; }
        public LocalLearnedDB LocalLearnedDb { get; set; }
        public ChocolateySwitchDB ChocolateyDb { get; set; }
        public string DataFolder { get; set; }

        public SwitchDbContext()
        {
            SilentSwitchDb = new SilentSwitchDB();
            LocalLearnedDb = new LocalLearnedDB();
            ChocolateyDb = new ChocolateySwitchDB();
            DataFolder = string.Empty;
        }
    }

    /// <summary>
    /// Pure silent-switch lookup resolver. No UI, no file I/O beyond Load.
    /// </summary>
    public static class SwitchResolver
    {
        /// <summary>
        /// Load all three switch databases from the given data folder.
        /// Missing/unreadable files produce empty DBs — never throws.
        /// </summary>
        public static SwitchDbContext Load(string dataFolder)
        {
            var ctx = new SwitchDbContext { DataFolder = dataFolder ?? string.Empty };

            if (string.IsNullOrEmpty(dataFolder) || !Directory.Exists(dataFolder))
                return ctx;

            // SilentSwitchDB (curated)
            string ssPath = Path.Combine(dataFolder, "SilentSwitchDB.json");
            ctx.SilentSwitchDb = LoadSilentSwitchDB(ssPath);

            // LocalLearned (scan candidates)
            string llPath = Path.Combine(dataFolder, "LocalLearned.json");
            ctx.LocalLearnedDb = LoadLocalLearnedDB(llPath);

            // ChocolateySwitchDB (reference data only — not used for auto-assignment)
            string chocoPath = Path.Combine(dataFolder, "ChocolateySwitchDB.json");
            ctx.ChocolateyDb = LoadChocolateyDB(chocoPath);

            return ctx;
        }
        /// <summary>
        /// Resolve the silent switch for a file with T4 enforcement.
        /// Order: (1) tier gate from SwitchRules.json TierRules (P1) — blocked tiers yield
        /// a null switch with Reason="risk-blocked tier=<tier>"; (2) family switch from
        /// SwitchRules.json FamilySwitches (installshield resolved per P3 subtype evidence;
        /// msix/msixbundle/appx pass the P4 block-map gate); (3) SilentSwitchDB curated
        /// exact-name override still wins (curated > rules > none).
        /// </summary>
        public static SwitchLookupResult Resolve(
            string fileName,
            string bucket,
            string family,
            string appKey,
            string filePath,
            string installShieldSubtype,
            SwitchDbContext ctx,
            SwitchRules rules)
        {
            var result = new SwitchLookupResult();
            if (string.IsNullOrEmpty(fileName)) return result;
            if (ctx == null) ctx = new SwitchDbContext();
            if (rules == null) rules = new SwitchRules();

            string trimmed = fileName.Trim();
            if (string.IsNullOrEmpty(trimmed)) return result;

            // ---- (1) Tier gate (P1) — runs before any family switch -------------------------
            string tier = null;
            string tierRule = null;
            if (!string.IsNullOrEmpty(bucket) && rules.TierRules != null)
                tierRule = rules.TierRules.ContainsKey(bucket) ? rules.TierRules[bucket] : null;

            if (tierRule != null)
            {
                tier = bucket;
                bool blocked = false;
                if (string.Equals(tierRule, "blocked", StringComparison.OrdinalIgnoreCase))
                {
                    blocked = true;
                }
                else if (string.Equals(tierRule, "blocked-unless-repack", StringComparison.OrdinalIgnoreCase))
                {
                    // SFX-EXTRACT: only SfxRepackAppKeys entries may run (as repack of the inner family).
                    bool isRepackOverride = false;
                    if (!string.IsNullOrEmpty(appKey) && rules.SfxRepackAppKeys != null)
                    {
                        foreach (string k in rules.SfxRepackAppKeys)
                        {
                            if (k != null && string.Equals(k, appKey, StringComparison.OrdinalIgnoreCase))
                            {
                                isRepackOverride = true;
                                break;
                            }
                        }
                    }
                    if (!isRepackOverride) blocked = true;
                }
                if (blocked)
                {
                    result.MatchSource = "none";
                    result.Switch = null;
                    result.Family = null;
                    result.Tier = tier;
                    result.Reason = "risk-blocked tier=" + tier;
                    return result;
                }
                result.Tier = tier;
            }

            // ---- (2) Family switch from SwitchRules.json -----------------------------------
            string ruleSwitch = null;
            if (!string.IsNullOrEmpty(family) && rules.FamilySwitches != null)
                rules.FamilySwitches.TryGetValue(family, out ruleSwitch);

            if (!string.IsNullOrEmpty(family) &&
                string.Equals(family, "installshield", StringComparison.OrdinalIgnoreCase))
            {
                ruleSwitch = ResolveInstallShieldSwitch(installShieldSubtype, rules.InstallShieldPolicy);
            }
            else if (!string.IsNullOrEmpty(family) &&
                (string.Equals(family, "msix", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(family, "msixbundle", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(family, "appx", StringComparison.OrdinalIgnoreCase)))
            {
                // P4: block-map gate at resolve time (streamed, bounded memory).
                bool blockMapOk = false;
                if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                {
                    try
                    {
                        using (var s = File.OpenRead(filePath))
                            blockMapOk = AppxBlockMapVerifier.VerifyBlockMap(s);
                    }
                    catch { blockMapOk = false; }
                }
                if (!blockMapOk)
                {
                    ruleSwitch = null;
                    result.Reason = "blockmap-failed";
                }
            }

            if (ruleSwitch != null)
            {
                result.MatchSource = "rules";
                result.Switch = ruleSwitch;
                result.Family = family;
            }

            // ---- (3) Curated override (curated > rules > none) -----------------------------
            var curated = CuratedSwitch(trimmed, ctx);
            if (!string.IsNullOrEmpty(curated.Switch))
            {
                result.MatchSource = "ss";
                result.Switch = curated.Switch;
                result.Family = null; // SilentSwitchDB has no family
            }
            return result;
        }
        /// <summary>
        /// Tier-1 curated lookup only (SilentSwitchDB exact filename match). Used by Resolve
        /// so the curated override wins over rules without re-running the tier gate.
        /// </summary>
        private static SwitchLookupResult CuratedSwitch(string fileName, SwitchDbContext ctx)
        {
            var result = new SwitchLookupResult();
            if (ctx.SilentSwitchDb != null && ctx.SilentSwitchDb.Entries != null)
            {
                foreach (var entry in ctx.SilentSwitchDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (string.Equals(entryName, fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(entry.SilentSwitch))
                        {
                            result.MatchSource = "ss";
                            result.Switch = entry.SilentSwitch;
                            result.Family = null;
                            return result;
                        }
                    }
                }
            }
            return result;
        }

        private static string ResolveInstallShieldSwitch(string installShieldSubtype, InstallShieldPolicy policy)
        {
            if (policy == null) return null;
            if (!string.IsNullOrEmpty(installShieldSubtype))
            {
                if (string.Equals(installShieldSubtype, "selfreg", StringComparison.OrdinalIgnoreCase))
                    return policy.SelfRegSwitch;
                if (string.Equals(installShieldSubtype, "msi-evidence", StringComparison.OrdinalIgnoreCase))
                    return policy.MsiEvidenceSwitch;
                if (string.Equals(installShieldSubtype, "unknown", StringComparison.OrdinalIgnoreCase))
                    return policy.UnknownSwitch;
            }
            return policy.UnknownSwitch;
        }
        /// <summary>
        /// Resolve the silent switch for a file name using P1/P3 precedence.
        /// P1: Exact filename match only, case-insensitive, after trimming.
        /// P3: SilentSwitchDB (curated) > LocalLearned Verified=true > LocalLearned CandidateSwitch.
        /// An entry with ReadStatus != "Ok", Family = Unknown, or null/empty switch contributes NOTHING.
        /// </summary>
        public static SwitchLookupResult Lookup(string fileName, SwitchDbContext ctx)
        {
            var result = new SwitchLookupResult();
            if (string.IsNullOrEmpty(fileName) || ctx == null) return result;

            string trimmed = fileName.Trim();
            if (string.IsNullOrEmpty(trimmed)) return result;

            // ---- P3 tier 1: SilentSwitchDB (curated) ----
            // P1: exact filename match, case-insensitive, after trimming both sides.
            if (ctx.SilentSwitchDb != null && ctx.SilentSwitchDb.Entries != null)
            {
                foreach (var entry in ctx.SilentSwitchDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(entry.SilentSwitch))
                        {
                            result.MatchSource = "ss";
                            result.Switch = entry.SilentSwitch;
                            result.Family = null; // SilentSwitchDB has no family
                            return result;
                        }
                    }
                }
            }

            // ---- P3 tier 2: LocalLearned with Verified=true ----
            if (ctx.LocalLearnedDb != null && ctx.LocalLearnedDb.Entries != null)
            {
                foreach (var entry in ctx.LocalLearnedDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (!string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!entry.Verified) continue;
                    if (!string.Equals(entry.ReadStatus, "Ok", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(entry.Family, "Unknown", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.IsNullOrEmpty(entry.CandidateSwitch)) continue;

                    result.MatchSource = "learned";
                    result.Switch = entry.CandidateSwitch;
                    result.Family = entry.Family;
                    return result;
                }
            }

            // ---- P3 tier 3: LocalLearned CandidateSwitch (any Verified) ----
            if (ctx.LocalLearnedDb != null && ctx.LocalLearnedDb.Entries != null)
            {
                foreach (var entry in ctx.LocalLearnedDb.Entries)
                {
                    if (entry == null) continue;
                    string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                    if (!string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(entry.ReadStatus, "Ok", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(entry.Family, "Unknown", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.IsNullOrEmpty(entry.CandidateSwitch)) continue;

                    result.MatchSource = "learned";
                    result.Switch = entry.CandidateSwitch;
                    result.Family = entry.Family;
                    return result;
                }
            }

            // No match
            result.MatchSource = "none";
            result.Switch = null;
            result.Family = null;
            return result;
        }
    /// <summary>
    /// Load a SilentSwitchDB from JSON. Missing/invalid file -> empty DB, no exception.
    /// (Moved from InstallerDiscovery.LoadDB; behavior identical.)
    /// </summary>
    public static SilentSwitchDB LoadSilentSwitchDB(string jsonPath)
    {
        var empty = new SilentSwitchDB();
        try
        {
            if (string.IsNullOrEmpty(jsonPath)) return empty;
            if (!File.Exists(jsonPath)) return empty;

            string json;
            try
            {
                json = File.ReadAllText(jsonPath, Encoding.UTF8);
            }
            catch (Exception)
            {
                return empty;
            }
            if (string.IsNullOrEmpty(json)) return empty;

            SilentSwitchDB parsed;
            try
            {
                parsed = JsonConvert.DeserializeObject<SilentSwitchDB>(json);
            }
            catch (Exception)
            {
                return empty;
            }
            if (parsed == null || parsed.Entries == null) return empty;
            return parsed;
        }
        catch (Exception)
        {
            return empty;
        }
    }

    /// <summary>
    /// Load a LocalLearnedDB from JSON. Missing/invalid file -> empty DB, no exception.
    /// (Moved from InstallerDiscovery.LoadLocalLearnedDB; behavior identical.)
    /// </summary>
    public static LocalLearnedDB LoadLocalLearnedDB(string jsonPath)
    {
        var empty = new LocalLearnedDB();
        try
        {
            if (string.IsNullOrEmpty(jsonPath)) return empty;
            if (!File.Exists(jsonPath)) return empty;

            string json;
            try
            {
                json = File.ReadAllText(jsonPath, Encoding.UTF8);
            }
            catch (Exception)
            {
                return empty;
            }
            if (string.IsNullOrEmpty(json)) return empty;

            LocalLearnedDB parsed;
            try
            {
                parsed = JsonConvert.DeserializeObject<LocalLearnedDB>(json);
            }
            catch (Exception)
            {
                return empty;
            }
            if (parsed == null || parsed.Entries == null) return empty;
            return parsed;
        }
        catch (Exception)
        {
            return empty;
        }
    }

    /// <summary>
    /// Load a ChocolateySwitchDB from JSON. Missing/invalid file -> empty DB, no exception.
    /// (Moved from InstallerDiscovery.LoadChocolateyDB; behavior identical.)
    /// </summary>
    public static ChocolateySwitchDB LoadChocolateyDB(string jsonPath)
    {
        var empty = new ChocolateySwitchDB();
        try
        {
            if (string.IsNullOrEmpty(jsonPath)) return empty;
            if (!File.Exists(jsonPath)) return empty;

            string json;
            try
            {
                json = File.ReadAllText(jsonPath, Encoding.UTF8);
            }
            catch (Exception)
            {
                return empty;
            }
            if (string.IsNullOrEmpty(json)) return empty;

            ChocolateySwitchDB parsed;
            try
            {
                parsed = JsonConvert.DeserializeObject<ChocolateySwitchDB>(json);
            }
            catch (Exception)
            {
                return empty;
            }
            if (parsed == null || parsed.Entries == null) return empty;
            return parsed;
        }
        catch (Exception)
        {
            return empty;
        }
    }

    // ========================================================================================
    // D2: Lookup order with strict 6-step priority + atomic write-back
    // ========================================================================================

    public static async Task<SwitchLookupResult> ResolveWithHashAsync(
        string fileName,
        string filePath,
        string appKey,
        string bucket,
        SwitchDbContext ctx,
        SwitchRules rules,
        string localLearnedJsonPath,
        Action<string> log = null)
    {
        var result = new SwitchLookupResult();
        if (string.IsNullOrEmpty(fileName)) return result;
        if (ctx == null) ctx = new SwitchDbContext();
        if (rules == null) rules = new SwitchRules();

        string trimmed = fileName.Trim();
        if (string.IsNullOrEmpty(trimmed)) return result;

        log?.Invoke("[RESOLVE] start file=" + trimmed);

        // Tier gate (P1) — runs before any lookup
        if (!string.IsNullOrEmpty(bucket) && rules.TierRules != null)
        {
            string tierRule = rules.TierRules.ContainsKey(bucket) ? rules.TierRules[bucket] : null;
            if (tierRule != null && string.Equals(tierRule, "blocked", StringComparison.OrdinalIgnoreCase))
            {
                result.MatchSource = "none";
                result.Switch = null;
                result.Family = null;
                result.Tier = bucket;
                result.Reason = "risk-blocked tier=" + bucket;
                log?.Invoke("[RESOLVE] tier-gate blocked tier=" + bucket);
                return result;
            }
        }

        // Step 1: Hash match in LocalLearned.json (exact SHA256, Verified=true)
        if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath) && ctx.LocalLearnedDb != null && ctx.LocalLearnedDb.Entries != null)
        {
            string fileHash = await SwitchHashCache.GetHashAsync(filePath).ConfigureAwait(false);
            if (!string.IsNullOrEmpty(fileHash))
            {
                foreach (var entry in ctx.LocalLearnedDb.Entries)
                {
                    if (entry == null) continue;
                    if (!entry.Verified) continue;
                    if (!string.Equals(entry.Hash, fileHash, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(entry.ReadStatus, "Ok", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(entry.Family, "Unknown", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.IsNullOrEmpty(entry.CandidateSwitch)) continue;

                    result.MatchSource = "hash";
                    result.Switch = entry.CandidateSwitch;
                    result.Family = entry.Family;
                    result.Tier = bucket;
                    log?.Invoke("[RESOLVE] step1 hash-match switch=" + entry.CandidateSwitch + " family=" + entry.Family);
                    return result;
                }
            }
        }

        // Step 2: Curated SilentSwitchDB exact name match
        var curated = CuratedSwitch(trimmed, ctx);
        if (!string.IsNullOrEmpty(curated.Switch))
        {
            result.MatchSource = "ss";
            result.Switch = curated.Switch;
            result.Family = null;
            result.Tier = bucket;
            log?.Invoke("[RESOLVE] step2 curated switch=" + curated.Switch);
            return result;
        }

        // Step 3: LocalLearned name match (ignoring hash)
        if (ctx.LocalLearnedDb != null && ctx.LocalLearnedDb.Entries != null)
        {
            foreach (var entry in ctx.LocalLearnedDb.Entries)
            {
                if (entry == null) continue;
                string entryName = entry.FileName == null ? string.Empty : entry.FileName.Trim();
                if (!string.Equals(entryName, trimmed, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.Equals(entry.ReadStatus, "Ok", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(entry.Family, "Unknown", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrEmpty(entry.CandidateSwitch)) continue;

                result.MatchSource = "learned";
                result.Switch = entry.CandidateSwitch;
                result.Family = entry.Family;
                result.Tier = bucket;
                log?.Invoke("[RESOLVE] step3 learned-name switch=" + entry.CandidateSwitch + " family=" + entry.Family);
                return result;
            }
        }

        // Step 4: Runtime family detect (PureBinaryFamilyDetector)
        string detectedFamily = null;
        if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
        {
            var famResult = PureBinaryFamilyDetector.Detect(filePath);
            detectedFamily = famResult.Family;
            if (detectedFamily != null)
                log?.Invoke("[RESOLVE] step4 runtime-detect family=" + detectedFamily + " evidence=" + famResult.Evidence);
        }

        // Step 5: SwitchRules family switch
        string ruleSwitch = null;
        if (detectedFamily != null && rules.FamilySwitches != null)
            rules.FamilySwitches.TryGetValue(detectedFamily, out ruleSwitch);

        if (!string.IsNullOrEmpty(bucket) && rules.TierRules != null)
        {
            string tierRule = rules.TierRules.ContainsKey(bucket) ? rules.TierRules[bucket] : null;
            if (tierRule != null && string.Equals(tierRule, "blocked", StringComparison.OrdinalIgnoreCase))
            {
                result.MatchSource = "none";
                result.Switch = null;
                result.Family = null;
                result.Tier = bucket;
                result.Reason = "risk-blocked tier=" + bucket;
                log?.Invoke("[RESOLVE] tier-gate blocked tier=" + bucket);
                return result;
            }
        }

        if (!string.IsNullOrEmpty(ruleSwitch))
        {
            result.MatchSource = "rules";
            result.Switch = ruleSwitch;
            result.Family = detectedFamily;
            result.Tier = bucket;
            log?.Invoke("[RESOLVE] step5 rules switch=" + ruleSwitch + " family=" + detectedFamily);
            return result;
        }

        // Step 6: Write-back new entry to LocalLearned.json with Verified=false
        if (!string.IsNullOrEmpty(localLearnedJsonPath) && !string.IsNullOrEmpty(filePath) && File.Exists(filePath))
        {
            string fileHash = await SwitchHashCache.GetHashAsync(filePath).ConfigureAwait(false);
            var newEntry = new LocalLearnedEntry
            {
                FileName = trimmed,
                FullPath = filePath,
                Family = detectedFamily ?? "Unknown",
                ReadStatus = "Ok",
                Verified = false,
                CandidateSwitch = string.Empty,
                Hash = fileHash ?? string.Empty,
                SizeBytes = 0,
                AppKey = appKey ?? string.Empty,
                Source = "learn",
                Bucket = bucket ?? string.Empty,
                RiskTier = bucket ?? string.Empty,
                Evidence = detectedFamily != null ? "runtime-detect:" + detectedFamily : "no-signature",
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

            bool written = await LearnedDbWriter.AppendEntry(localLearnedJsonPath, newEntry, log).ConfigureAwait(false);
            if (written)
            {
                ctx.LocalLearnedDb.Entries.Add(newEntry);
            }

            result.MatchSource = "learned";
            result.Switch = null;
            result.Family = detectedFamily ?? "Unknown";
            result.Tier = bucket;
            result.Reason = "written-back unverified";
            log?.Invoke("[RESOLVE] step6 write-back Verified=false family=" + (detectedFamily ?? "Unknown"));
        }
        else
        {
            result.MatchSource = "none";
            result.Switch = null;
            result.Family = null;
            result.Tier = bucket;
        }

        return result;
    }

    /// <summary>
    /// Atomic write-back helper for LocalLearned.json.
    /// Writes to .tmp file first, then replaces the target (never partial writes).
    /// All learned-DB writes are single-writer serialized through _writeLock.
    /// </summary>
    public static class LearnedDbWriter
    {
        /// <summary>
        /// Single-writer guard: every learned-DB atomic write passes through this one
        /// SemaphoreSlim(1,1) so concurrent write-backs cannot interleave or lose entries.
        /// </summary>
        private static readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Append a new entry to LocalLearned.json atomically.
        /// Returns true on success.
        /// </summary>
        public static async Task<bool> AppendEntry(string jsonPath, LocalLearnedEntry entry, Action<string> log = null)
        {
            if (string.IsNullOrEmpty(jsonPath)) return false;

            await _writeLock.WaitAsync().ConfigureAwait(false);
            try
            {
                LocalLearnedDB db;
                try
                {
                    db = LoadLocalLearnedDB(jsonPath);
                }
                catch (Exception ex)
                {
                    log?.Invoke("[WRITEBACK] failed to load existing DB: " + ex.Message);
                    db = new LocalLearnedDB();
                }

            if (db.Entries == null) db.Entries = new List<LocalLearnedEntry>();
            db.Entries.Add(entry);

            string json;
            try
            {
                json = Newtonsoft.Json.JsonConvert.SerializeObject(db, Newtonsoft.Json.Formatting.Indented);
            }
            catch (Exception ex)
            {
                log?.Invoke("[WRITEBACK] failed to serialize: " + ex.Message);
                return false;
            }

            string tmpPath = jsonPath + ".tmp";
            string bakPath = jsonPath + ".bak";
            try
            {
                // Write to .tmp first
                File.WriteAllText(tmpPath, json, Encoding.UTF8);

                // Replace target atomically: keep a backup, then move .tmp over target
                if (File.Exists(jsonPath))
                {
                    try { File.Move(jsonPath, bakPath); } catch { /* best effort */ }
                }
                File.Move(tmpPath, jsonPath);

                // Remove backup on success
                try { if (File.Exists(bakPath)) File.Delete(bakPath); } catch { }

                log?.Invoke("[WRITEBACK] atomic write-back ok: " + jsonPath);
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke("[WRITEBACK] atomic move failed: " + ex.Message);
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                return false;
            }
            }
            finally
            {
                _writeLock.Release();
            }
        }
    }
}}