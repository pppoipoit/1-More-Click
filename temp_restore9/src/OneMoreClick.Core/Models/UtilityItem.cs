using System;
using System.Collections.Generic;
using System.Linq;

namespace OneMoreClick.Core.Models
{
    /// <summary>
    /// Represents a single installer entry in the startup queue.
    /// No filename or version is hard-coded; detection is keyword-based.
    /// </summary>
    public class UtilityItem
    {
        public string FileName { get; set; }           // full path to installer
        public string Name => System.IO.Path.GetFileName(FileName);
        public InstallStatus Status { get; set; } = InstallStatus.Pending;
        public string Reason { get; set; }             // failure / skip reason
        public DateTime StartedAt { get; set; }
        public DateTime FinishedAt { get; set; }

        // Expected install evidence (used by VerifyInstall).
        // Left null -> verification falls back to Program Files snapshot diff.
        public string ExpectedName { get; set; }
        public string ExpectedInstallPath { get; set; }
    }

    public enum InstallStatus
    {
        Pending,
        Running,
        Done,
        Error,
        Skipped
    }
}