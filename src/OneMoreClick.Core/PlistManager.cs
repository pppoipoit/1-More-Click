// PlistManager.cs — pure library for app-list load/save (.txt / .md / .1mt JSON)
// No UI, no registry, no file scanning. Net48-safe C# (no nullable annotations, no C#8+).
// UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Result of a Plist load/save/parse/write operation.
    /// Never throws on bad input; IO errors are reported as error results.
    /// </summary>
    public class PlistResult
    {
        public bool Success { get; set; }
        public PlistDocument Document { get; set; }
        public List<string> Errors { get; set; }

        public PlistResult()
        {
            Errors = new List<string>();
        }
    }

    /// <summary>
    /// Top-level plist document (matches .1mt JSON schema).
    /// </summary>
    public class PlistDocument
    {
        public string RootFolderName { get; set; }
        public string OriginalDrive { get; set; }
        public string CurrentDriveRoot { get; set; }
        public string ExecutionMode { get; set; }       // "Rabbit Run" (sequential) or "Snail Turbo" (batch+delay)
        public int TurboBatchSize { get; set; }         // Snail Turbo: batch size
        public int TurboDelaySeconds { get; set; }      // Snail Turbo: delay between batches
        public List<PlistEntry> PreAuto { get; set; }
        public List<PlistEntry> MainAuto { get; set; }

        public PlistDocument()
        {
            PreAuto = new List<PlistEntry>();
            MainAuto = new List<PlistEntry>();
        }
    }

    /// <summary>
    /// Single app entry in a plist.
    /// </summary>
    public class PlistEntry
    {
        public string AppName { get; set; }
        public string RelativePath { get; set; }
        public string Switch { get; set; }
        public string Status { get; set; }
        public string Phase { get; set; }
        public bool TurboCompatible { get; set; }   // Snail Turbo compatibility; .msi/.msp always false
    }

    /// <summary>
    /// Pure library: loads/saves app-list files (.txt / .md / .1mt JSON).
    /// No file existence checks, no scanning, no moving/copying source files,
    /// no registry, no UI types.
    /// </summary>
    public static class PlistManager
    {
        // ---- Safe defaults (documented per spec §5) ----
        // Default safe mode = Rabbit Run (sequential, one installer at a time).
        // Snail Turbo (batch + delay) is configured via TurboBatchSize/TurboDelaySeconds.
        private const string DefaultExecutionMode = "Rabbit Run";
        private const int DefaultTurboBatchSize = 1;
        private const int DefaultTurboDelaySeconds = 0;
        private const string DefaultStatus = "unknown";

        /// <summary>
        /// Load a plist from file. Dispatches by extension:
        /// .txt / .md → text; .1mt → JSON; other → error result.
        /// </summary>
        public static PlistResult LoadFromFile(string path)
        {
            var result = new PlistResult();
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    result.Success = false;
                    result.Errors.Add("path is null or empty");
                    return result;
                }

                string ext = Path.GetExtension(path).ToLowerInvariant();
                string content;
                try
                {
                    content = File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.Errors.Add("read failed: " + ex.Message);
                    return result;
                }

                if (ext == ".txt" || ext == ".md")
                    return ParseText(content);
                if (ext == ".1mt" || ext == ".json")
                    return ParseJson(content);

                result.Success = false;
                result.Errors.Add("unsupported extension: " + ext);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add("unexpected: " + ex.Message);
                return result;
            }
        }

        /// <summary>
        /// Save a plist to file. Dispatches by extension:
        /// .txt / .md → text; .1mt → JSON; other → error result.
        /// </summary>
        public static PlistResult SaveToFile(string path, PlistDocument doc)
        {
            var result = new PlistResult();
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    result.Success = false;
                    result.Errors.Add("path is null or empty");
                    return result;
                }
                if (doc == null)
                {
                    result.Success = false;
                    result.Errors.Add("document is null");
                    return result;
                }

                string ext = Path.GetExtension(path).ToLowerInvariant();
                string content;
                if (ext == ".txt" || ext == ".md")
                    content = WriteText(doc);
                else if (ext == ".1mt" || ext == ".json")
                    content = WriteJson(doc);
                else
                {
                    result.Success = false;
                    result.Errors.Add("unsupported extension: " + ext);
                    return result;
                }

                try
                {
                    File.WriteAllText(path, content, Encoding.UTF8);
                    result.Success = true;
                    result.Document = doc;
                    return result;
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.Errors.Add("write failed: " + ex.Message);
                    return result;
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add("unexpected: " + ex.Message);
                return result;
            }
        }
        /// <summary>
        /// Parse text-format plist content (string-level, for tests).
        /// Format: one path per line; # = comment; blank lines skipped;
        /// optional args after FIRST '|' (args may contain more '|');
        /// trim whitespace; preserve order.
        /// </summary>
        public static PlistResult ParseText(string content)
        {
            var result = new PlistResult();
            try
            {
                var doc = new PlistDocument();
                doc.ExecutionMode = DefaultExecutionMode;
                doc.TurboBatchSize = DefaultTurboBatchSize;
                doc.TurboDelaySeconds = DefaultTurboDelaySeconds;

                if (content == null)
                {
                    result.Success = true;
                    result.Document = doc;
                    return result;
                }

                using (var reader = new StringReader(content))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;
                        if (trimmed[0] == '#') continue;

                        int pipeIdx = trimmed.IndexOf('|');
                        string pathPart;
                        string argsPart = null;
                        if (pipeIdx >= 0)
                        {
                            pathPart = trimmed.Substring(0, pipeIdx).Trim();
                            argsPart = trimmed.Substring(pipeIdx + 1);
                        }
                        else
                        {
                            pathPart = trimmed;
                        }

                        if (pathPart.Length > 0)
                        {
                            var entry = new PlistEntry
                            {
                                AppName = System.IO.Path.GetFileName(pathPart),
                                RelativePath = pathPart,
                                Switch = argsPart ?? string.Empty,
                                Status = DefaultStatus,
                                Phase = string.Empty,
                                TurboCompatible = IsTurboCompatible(pathPart)
                            };
                            doc.MainAuto.Add(entry);
                        }
                    }
                }

                result.Success = true;
                result.Document = doc;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add("parse text failed: " + ex.Message);
                return result;
            }
        }

        /// <summary>
        /// Write text-format plist content. One "path" or "path|args" per line.
        /// Comments are NOT preserved (documented limitation).
        /// </summary>
        public static string WriteText(PlistDocument doc)
        {
            if (doc == null) return string.Empty;

            var sb = new StringBuilder();
            foreach (var entry in doc.MainAuto)
            {
                if (string.IsNullOrEmpty(entry.Switch))
                    sb.AppendLine(entry.RelativePath);
                else
                    sb.AppendLine(entry.RelativePath + "|" + entry.Switch);
            }
            return sb.ToString();
        }
        /// <summary>
        /// Parse JSON-format plist content (.1mt). Unknown fields ignored.
        /// Invalid JSON → Success=false + error message, no exception escapes.
        /// </summary>
        public static PlistResult ParseJson(string content)
        {
            var result = new PlistResult();
            try
            {
                if (content == null)
                {
                    result.Success = false;
                    result.Errors.Add("json content is null");
                    return result;
                }

                PlistDocument doc;
                try
                {
                    doc = JsonConvert.DeserializeObject<PlistDocument>(content);
                }
                catch (JsonException ex)
                {
                    result.Success = false;
                    result.Errors.Add("invalid json: " + ex.Message);
                    return result;
                }

                if (doc == null)
                {
                    result.Success = false;
                    result.Errors.Add("json deserialized to null");
                    return result;
                }

                // Apply safe defaults for missing optional fields.
                if (string.IsNullOrEmpty(doc.ExecutionMode))
                    doc.ExecutionMode = DefaultExecutionMode;
                if (doc.TurboBatchSize == 0)
                    doc.TurboBatchSize = DefaultTurboBatchSize;
                if (doc.PreAuto == null)
                    doc.PreAuto = new List<PlistEntry>();
                if (doc.MainAuto == null)
                    doc.MainAuto = new List<PlistEntry>();

                // Force TurboCompatible=false for .msi / .msp (spec rule: .msi/.msp are incompatible with Snail Turbo batch mode).
                foreach (var entry in doc.PreAuto)
                    ForceTurboCompatible(entry);
                foreach (var entry in doc.MainAuto)
                    ForceTurboCompatible(entry);

                // Apply Status default for entries missing it.
                foreach (var entry in doc.PreAuto)
                    if (string.IsNullOrEmpty(entry.Status)) entry.Status = DefaultStatus;
                foreach (var entry in doc.MainAuto)
                    if (string.IsNullOrEmpty(entry.Status)) entry.Status = DefaultStatus;

                result.Success = true;
                result.Document = doc;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add("parse json failed: " + ex.Message);
                return result;
            }
        }

        /// <summary>
        /// Write JSON-format plist content (.1mt), Formatting.Indented.
        /// </summary>
        public static string WriteJson(PlistDocument doc)
        {
            return JsonConvert.SerializeObject(doc, Formatting.Indented);
        }

        // ---- Helpers ----

        private static bool IsTurboCompatible(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return false;
            string lower = relativePath.ToLowerInvariant();
            // .msi / .msp are forbidden from Snail Turbo (batch mode); they may run in Rabbit Run.
            if (lower.EndsWith(".msi") || lower.EndsWith(".msp"))
                return false;
            return true;
        }

        private static void ForceTurboCompatible(PlistEntry entry)
        {
            if (entry == null) return;
            if (!string.IsNullOrEmpty(entry.RelativePath))
            {
                string lower = entry.RelativePath.ToLowerInvariant();
                if (lower.EndsWith(".msi") || lower.EndsWith(".msp"))
                    entry.TurboCompatible = false;
            }
        }
    }
    }