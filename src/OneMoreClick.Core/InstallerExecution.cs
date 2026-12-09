// InstallerExecution.cs — pure execution engine for installer queue (Rabbit Run / Snail Turbo).
// No UI, no registry, no WPF types. Net48-safe C# (no nullable annotations, no C#8+, no $"").
// UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace OneMoreClick.Core
{
    public class ProcessResult
    {
        public bool Success { get; set; }
        public int ExitCode { get; set; }
        public string Output { get; set; }
        public string Error { get; set; }
        public string Log { get; set; }
        public ProcessResult() { Output = string.Empty; Error = string.Empty; Log = string.Empty; }
    }

    public interface IProcessLauncher
    {
        ProcessResult Launch(string executablePath, string arguments, bool waitForExit, int timeoutSeconds);
    }

    public enum ExecutionMode
    {
        RabbitRun,
        SnailTurbo
    }

    public class InstallerLogEntry
    {
        public string AppName { get; set; }
        public string Status { get; set; }
        public int ExitCode { get; set; }
        public string Arguments { get; set; }
        public string Log { get; set; }
        public string Phase { get; set; }
        public InstallerLogEntry() { AppName = string.Empty; Status = string.Empty; Arguments = string.Empty; Log = string.Empty; Phase = string.Empty; }
    }

    public class ExecutionResult
    {
        public bool OverallSuccess { get; set; }
        public bool RebootPending { get; set; }
        public List<InstallerLogEntry> LogEntries { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int SkippedCount { get; set; }
        public int WaitingCount { get; set; }
        public string Summary { get; set; }
        public ExecutionResult() { LogEntries = new List<InstallerLogEntry>(); Summary = string.Empty; }
    }

    public static class ExecutionEngine
    {
        private const int DefaultTimeoutSeconds = 600;
        private const int DefaultTurboBatchSize = 1;
        private const int DefaultTurboDelaySeconds = 0;

        public static ExecutionResult RunQueue(PlistDocument doc, string currentDriveRoot, ExecutionMode mode, IProcessLauncher launcher, Action<InstallerLogEntry> progressCallback)
        {
            var result = new ExecutionResult();
            if (doc == null) { result.OverallSuccess = false; result.Summary = "Error: document is null"; return result; }
            if (launcher == null) { result.OverallSuccess = false; result.Summary = "Error: launcher is null"; return result; }
            if (string.IsNullOrEmpty(currentDriveRoot)) { result.OverallSuccess = false; result.Summary = "Error: currentDriveRoot is null or empty"; return result; }
            int preCount = (doc.PreAuto != null) ? doc.PreAuto.Count : 0;
            int mainCount = (doc.MainAuto != null) ? doc.MainAuto.Count : 0;
            if (preCount == 0 && mainCount == 0)
            {
                result.OverallSuccess = true;
                result.Summary = "Passed 0/0, Failed 0, Skipped 0, Waiting 0";
                return result;
            }
            int batchSize = DefaultTurboBatchSize;
            int delaySeconds = DefaultTurboDelaySeconds;
            if (mode == ExecutionMode.SnailTurbo)
            {
                batchSize = doc.TurboBatchSize > 0 ? doc.TurboBatchSize : DefaultTurboBatchSize;
                delaySeconds = doc.TurboDelaySeconds >= 0 ? doc.TurboDelaySeconds : DefaultTurboDelaySeconds;
            }
            int processedPre = 0;
            if (doc.PreAuto != null)
            {
                foreach (var entry in doc.PreAuto)
                {
                    if (result.RebootPending) break;
                    var logEntry = RunSingleEntry(entry, currentDriveRoot, "Pre", launcher);
                    result.LogEntries.Add(logEntry);
                    processedPre++;
                    if (logEntry.ExitCode == 3010 || logEntry.ExitCode == 1641) result.RebootPending = true;
                    if (progressCallback != null) progressCallback(logEntry);
                }
            }
            if (result.RebootPending)
            {
                MarkRemainingWait(doc.PreAuto, processedPre, "Pre", result);
                if (doc.MainAuto != null) MarkAllWait(doc.MainAuto, "Main", result);
                FinalizeResult(result);
                return result;
            }
            if (doc.MainAuto != null)
            {
                if (mode == ExecutionMode.RabbitRun)
                {
                    int processedMain = 0;
                    foreach (var entry in doc.MainAuto)
                    {
                        if (result.RebootPending) break;
                        var logEntry = RunSingleEntry(entry, currentDriveRoot, "Main", launcher);
                        result.LogEntries.Add(logEntry);
                        processedMain++;
                        if (logEntry.ExitCode == 3010 || logEntry.ExitCode == 1641) result.RebootPending = true;
                        if (progressCallback != null) progressCallback(logEntry);
                    }
                    if (result.RebootPending) MarkRemainingWait(doc.MainAuto, processedMain, "Main", result);
                }
                else
                {
                    RunSnailTurboMain(doc.MainAuto, currentDriveRoot, launcher, batchSize, delaySeconds, result, progressCallback);
                }
            }
            FinalizeResult(result);
            return result;
        }

        private static void RunSnailTurboMain(List<PlistEntry> entries, string currentDriveRoot, IProcessLauncher launcher, int batchSize, int delaySeconds, ExecutionResult result, Action<InstallerLogEntry> progressCallback)
        {
            int i = 0;
            while (i < entries.Count && !result.RebootPending)
            {
                var entry = entries[i];
                if (IsMsiOrMsp(entry.RelativePath))
                {
                    var logEntry = RunSingleEntry(entry, currentDriveRoot, "Main", launcher);
                    result.LogEntries.Add(logEntry);
                    i++;
                    if (logEntry.ExitCode == 3010 || logEntry.ExitCode == 1641) result.RebootPending = true;
                    if (progressCallback != null) progressCallback(logEntry);
                }
                else
                {
                    int batchStart = i;
                    while (i < entries.Count && (i - batchStart) < batchSize && !IsMsiOrMsp(entries[i].RelativePath)) i++;
                    for (int j = batchStart; j < i && !result.RebootPending; j++)
                    {
                        var logEntry = RunSingleEntry(entries[j], currentDriveRoot, "Main", launcher);
                        result.LogEntries.Add(logEntry);
                        if (logEntry.ExitCode == 3010 || logEntry.ExitCode == 1641) result.RebootPending = true;
                        if (progressCallback != null) progressCallback(logEntry);
                    }
                    if (!result.RebootPending && i < entries.Count && delaySeconds > 0) Thread.Sleep(delaySeconds * 1000);
                }
            }
            if (result.RebootPending && i < entries.Count)
            {
                for (int k = i; k < entries.Count; k++) result.LogEntries.Add(MakeWaitEntry(entries[k], "Main"));
            }
        }

        private static InstallerLogEntry RunSingleEntry(PlistEntry entry, string currentDriveRoot, string phase, IProcessLauncher launcher)
        {
            var logEntry = new InstallerLogEntry();
            logEntry.AppName = entry.AppName ?? string.Empty;
            logEntry.Phase = phase;
            logEntry.Arguments = entry.Switch ?? string.Empty;
            logEntry.ExitCode = -1;
            logEntry.Status = "FAIL";
            logEntry.Log = string.Empty;
            try
            {
                string absolutePath = RootAnchorResolver.ComposePath(currentDriveRoot, entry.RelativePath ?? string.Empty);
                string arguments = entry.Switch ?? string.Empty;
                ProcessResult pr = launcher.Launch(absolutePath, arguments, true, DefaultTimeoutSeconds);
                logEntry.ExitCode = pr.ExitCode;
                logEntry.Log = pr.Log ?? string.Empty;
                if (pr.ExitCode == 0 || pr.ExitCode == 3010 || pr.ExitCode == 1641) logEntry.Status = "PASS";
                else logEntry.Status = "FAIL";
            }
            catch (Exception ex)
            {
                logEntry.ExitCode = -1;
                logEntry.Status = "FAIL";
                logEntry.Log = "Exception: " + ex.Message;
            }
            return logEntry;
        }

        private static InstallerLogEntry MakeWaitEntry(PlistEntry entry, string phase)
        {
            return new InstallerLogEntry { AppName = entry.AppName ?? string.Empty, Status = "WAIT", ExitCode = 0, Arguments = entry.Switch ?? string.Empty, Log = "Skipped due to reboot pending", Phase = phase };
        }

        private static void MarkRemainingWait(List<PlistEntry> entries, int processedCount, string phase, ExecutionResult result)
        {
            for (int i = processedCount; i < entries.Count; i++) result.LogEntries.Add(MakeWaitEntry(entries[i], phase));
        }

        private static void MarkAllWait(List<PlistEntry> entries, string phase, ExecutionResult result)
        {
            MarkRemainingWait(entries, 0, phase, result);
        }

        private static bool IsMsiOrMsp(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return false;
            string lower = relativePath.ToLowerInvariant();
            return lower.EndsWith(".msi") || lower.EndsWith(".msp");
        }

        private static void FinalizeResult(ExecutionResult result)
        {
            int passed = 0, failed = 0, skipped = 0, waiting = 0;
            foreach (var le in result.LogEntries)
            {
                if (le.Status == "PASS") passed++;
                else if (le.Status == "FAIL") failed++;
                else if (le.Status == "SKIP") skipped++;
                else if (le.Status == "WAIT") waiting++;
            }
            result.PassedCount = passed;
            result.FailedCount = failed;
            result.SkippedCount = skipped;
            result.WaitingCount = waiting;
            int total = passed + failed + skipped + waiting;
            result.OverallSuccess = (failed == 0 && waiting == 0);
            result.Summary = string.Format("Passed {0}/{1}, Failed {2}, Skipped {3}, Waiting {4}", passed, total, failed, skipped, waiting);
        }

        public static ExecutionResult DryRun(PlistDocument doc, string currentDriveRoot, ExecutionMode mode)
        {
            var result = new ExecutionResult();
            if (doc == null) { result.OverallSuccess = false; result.Summary = "Error: document is null"; return result; }
            if (string.IsNullOrEmpty(currentDriveRoot)) { result.OverallSuccess = false; result.Summary = "Error: currentDriveRoot is null or empty"; return result; }
            int preCount = (doc.PreAuto != null) ? doc.PreAuto.Count : 0;
            int mainCount = (doc.MainAuto != null) ? doc.MainAuto.Count : 0;
            if (preCount == 0 && mainCount == 0)
            {
                result.OverallSuccess = true;
                result.Summary = "Passed 0/0, Failed 0, Skipped 0, Waiting 0";
                return result;
            }
            if (doc.PreAuto != null)
            {
                foreach (var entry in doc.PreAuto)
                {
                    result.LogEntries.Add(new InstallerLogEntry { AppName = entry.AppName ?? string.Empty, Status = "DRY", ExitCode = 0, Arguments = entry.Switch ?? string.Empty, Log = "Dry run - no process launched", Phase = "Pre" });
                }
            }
            if (doc.MainAuto != null)
            {
                foreach (var entry in doc.MainAuto)
                {
                    result.LogEntries.Add(new InstallerLogEntry { AppName = entry.AppName ?? string.Empty, Status = "DRY", ExitCode = 0, Arguments = entry.Switch ?? string.Empty, Log = "Dry run - no process launched", Phase = "Main" });
                }
            }
            FinalizeResult(result);
            return result;
        }
    }
}