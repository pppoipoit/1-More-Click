// RootAnchorResolver.cs — pure path composition library for PlistDocument path resolution.
// No UI, no install logic, no process launch, no registry, no file copy/move, no dialogs.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Summary of a path resolution operation.
    /// </summary>
    public class ResolveSummary
    {
        public int TotalEntries { get; set; }
        public int DriveMismatchCount { get; set; }
        public int EmptyPathCount { get; set; }
        public int MsiMspCount { get; set; }
        public string OriginalDriveLetter { get; set; }
        public string CurrentDriveLetter { get; set; }
        public bool IsDriveMismatch { get; set; }

        public ResolveSummary()
        {
            OriginalDriveLetter = string.Empty;
            CurrentDriveLetter = string.Empty;
        }
    }

    /// <summary>
    /// Result of a ResolveAll operation. Never throws on bad input; errors are reported.
    /// </summary>
    public class ResolveResult
    {
        public bool Success { get; set; }
        public PlistDocument ResolvedDoc { get; set; }
        public List<string> Errors { get; set; }
        public ResolveSummary Summary { get; set; }

        public ResolveResult()
        {
            Errors = new List<string>();
            Summary = new ResolveSummary();
        }
    }

    public static class RootAnchorResolver
    {
        public static ResolveResult ResolveAll(PlistDocument doc, string currentDriveRoot)
        {
            var result = new ResolveResult();

            try
            {
                if (doc == null)
                {
                    result.Success = false;
                    result.Errors.Add("document is null");
                    return result;
                }

                if (string.IsNullOrEmpty(currentDriveRoot))
                {
                    result.Success = false;
                    result.Errors.Add("currentDriveRoot is null or empty");
                    return result;
                }

                string normalizedRoot = NormalizeRoot(currentDriveRoot);
                string currentDriveLetter = GetDriveLetter(normalizedRoot);
                string originalDriveLetter = GetDriveLetter(doc.OriginalDrive);

                bool isDriveMismatch = false;
                if (!string.IsNullOrEmpty(originalDriveLetter) && !string.IsNullOrEmpty(currentDriveLetter))
                {
                    isDriveMismatch = !string.Equals(originalDriveLetter, currentDriveLetter, StringComparison.OrdinalIgnoreCase);
                }

                var resolvedDoc = new PlistDocument
                {
                    RootFolderName = doc.RootFolderName,
                    OriginalDrive = doc.OriginalDrive,
                    ExecutionMode = doc.ExecutionMode,
                    TurboBatchSize = doc.TurboBatchSize,
                    TurboDelaySeconds = doc.TurboDelaySeconds,
                    CurrentDriveRoot = normalizedRoot,
                    PreAuto = new List<PlistEntry>(),
                    MainAuto = new List<PlistEntry>()
                };

                int emptyPathCount = 0;
                int msiMspCount = 0;
                int driveMismatchCount = 0;

                ResolveList(doc.PreAuto, resolvedDoc.PreAuto, normalizedRoot, ref emptyPathCount, ref msiMspCount, ref driveMismatchCount, isDriveMismatch);
                ResolveList(doc.MainAuto, resolvedDoc.MainAuto, normalizedRoot, ref emptyPathCount, ref msiMspCount, ref driveMismatchCount, isDriveMismatch);

                result.Success = true;
                result.ResolvedDoc = resolvedDoc;

                result.Summary = new ResolveSummary
                {
                    TotalEntries = (doc.PreAuto != null ? doc.PreAuto.Count : 0) + (doc.MainAuto != null ? doc.MainAuto.Count : 0),
                    DriveMismatchCount = driveMismatchCount,
                    EmptyPathCount = emptyPathCount,
                    MsiMspCount = msiMspCount,
                    OriginalDriveLetter = originalDriveLetter ?? string.Empty,
                    CurrentDriveLetter = currentDriveLetter ?? string.Empty,
                    IsDriveMismatch = isDriveMismatch
                };

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add("unexpected: " + ex.Message);
                return result;
            }
        }

        public static string ComposePath(string root, string relative)
        {
            if (string.IsNullOrEmpty(root))
            {
                return string.IsNullOrEmpty(relative) ? string.Empty : relative.TrimEnd('\\', '/');
            }

            if (string.IsNullOrEmpty(relative))
            {
                return root.TrimEnd('\\', '/');
            }

            string combined = Path.Combine(root.TrimEnd('\\', '/'), relative.TrimStart('\\', '/'));
            return NormalizePath(combined);
        }

        public static bool TryDetectDriveMismatch(PlistDocument doc, string currentDriveRoot,
            out string originalDriveLetter, out string currentDriveLetter)
        {
            originalDriveLetter = string.Empty;
            currentDriveLetter = string.Empty;

            if (doc == null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(doc.OriginalDrive))
            {
                return false;
            }

            if (string.IsNullOrEmpty(currentDriveRoot))
            {
                return false;
            }

            originalDriveLetter = GetDriveLetter(doc.OriginalDrive);
            currentDriveLetter = GetDriveLetter(currentDriveRoot.TrimEnd('\\', '/'));

            if (string.IsNullOrEmpty(originalDriveLetter) || string.IsNullOrEmpty(currentDriveLetter))
            {
                return false;
            }

            return !string.Equals(originalDriveLetter, currentDriveLetter, StringComparison.OrdinalIgnoreCase);
        }

        public static ResolveSummary Summarize(PlistDocument original, PlistDocument resolved, string currentDriveRoot)
        {
            var summary = new ResolveSummary();

            try
            {
                int total = 0;
                int emptyPath = 0;
                int msiMsp = 0;

                if (original != null)
                {
                    if (original.PreAuto != null)
                    {
                        foreach (var entry in original.PreAuto)
                        {
                            total++;
                            if (string.IsNullOrEmpty(entry.RelativePath)) emptyPath++;
                            if (IsMsiOrMsp(entry.RelativePath)) msiMsp++;
                        }
                    }
                    if (original.MainAuto != null)
                    {
                        foreach (var entry in original.MainAuto)
                        {
                            total++;
                            if (string.IsNullOrEmpty(entry.RelativePath)) emptyPath++;
                            if (IsMsiOrMsp(entry.RelativePath)) msiMsp++;
                        }
                    }
                }

                string originalDriveLetter = GetDriveLetter(original != null ? original.OriginalDrive : null);
                string currentDriveLetter2 = GetDriveLetter(currentDriveRoot);
                bool isMismatch = false;
                if (!string.IsNullOrEmpty(originalDriveLetter) && !string.IsNullOrEmpty(currentDriveLetter2))
                {
                    isMismatch = !string.Equals(originalDriveLetter, currentDriveLetter2, StringComparison.OrdinalIgnoreCase);
                }

                int mismatchCount = isMismatch ? total : 0;

                summary.TotalEntries = total;
                summary.DriveMismatchCount = mismatchCount;
                summary.EmptyPathCount = emptyPath;
                summary.MsiMspCount = msiMsp;
                summary.OriginalDriveLetter = originalDriveLetter ?? string.Empty;
                summary.CurrentDriveLetter = currentDriveLetter2 ?? string.Empty;
                summary.IsDriveMismatch = isMismatch;
            }
            catch (Exception)
            {
            }

            return summary;
        }

        private static void ResolveList(List<PlistEntry> source, List<PlistEntry> destination,
            string normalizedRoot, ref int emptyPathCount, ref int msiMspCount, ref int driveMismatchCount,
            bool isDriveMismatch)
        {
            if (source == null) return;

            foreach (var entry in source)
            {
                var newEntry = new PlistEntry
                {
                    AppName = entry.AppName,
                    RelativePath = entry.RelativePath,
                    Switch = entry.Switch,
                    Status = entry.Status,
                    Phase = entry.Phase,
                    TurboCompatible = entry.TurboCompatible
                };

                if (string.IsNullOrEmpty(entry.RelativePath))
                {
                    newEntry.Status = "error";
                    emptyPathCount++;
                }
                else
                {
                    string composed = ComposePath(normalizedRoot, entry.RelativePath);
                    newEntry.RelativePath = composed;

                    if (IsMsiOrMsp(entry.RelativePath))
                    {
                        newEntry.TurboCompatible = false;
                        msiMspCount++;
                    }
                }

                if (isDriveMismatch)
                {
                    driveMismatchCount++;
                }

                destination.Add(newEntry);
            }
        }

        private static string NormalizeRoot(string root)
        {
            string trimmed = root.TrimEnd('\\', '/');
            return NormalizePath(trimmed);
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            try
            {
                return Path.GetFullPath(path);
            }
            catch (Exception)
            {
                return path.TrimEnd('\\', '/');
            }
        }

        private static string GetDriveLetter(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                string root = Path.GetPathRoot(path);
                if (string.IsNullOrEmpty(root)) return null;
                if (root.Length >= 1 && char.IsLetter(root[0]) && root.Length >= 2 && root[1] == ':')
                {
                    return root.Substring(0, 1).ToUpperInvariant();
                }
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsMsiOrMsp(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return false;
            string lower = relativePath.ToLowerInvariant();
            return lower.EndsWith(".msi") || lower.EndsWith(".msp");
        }
    }
}