using System;
using System.Collections.Generic;
using System.Linq;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Installer classification used by the queue to decide which flow to run.
    /// Detection is purely keyword-based (String.Contains, ignore case) so that
    /// future version bumps of any installer keep working without code changes.
    /// </summary>
    public enum InstallerGroup
    {
        /// <summary>Standard UI-automation flow (Agreement -> Next -> Install -> Finish).</summary>
        Phase1,
        /// <summary>Special-case installer that must be skipped from the main queue (logged).</summary>
        Phase2_Skip,
        /// <summary>Special-case installer needing custom logic / sub-window handling.</summary>
        Phase2_Special
    }

    public static class GroupDetector
    {
        // ---- Phase 1 keywords (standard UI automation) ----
        private static readonly string[] Phase1Keywords =
        {
            "chrome", "firefox",
            "lineinst",
            "teamviewer", "ultraviewer",
            "typora",
            "pdfelement",
            "chrom remote desktop",
            "vlc",
            "aimp",
            "acdsee",
            "hashtab",
            "usb safely remove",
            "winrar"
        };

        // ---- Phase 2 skip keywords (must be skipped + logged) ----
        // NOTE (Cowder review): "autoplay" alone is too broad, combined with "adobe".
        private static bool IsPhase2Skip(string f)
        {
            if (f.Contains("oinstall")) return true;                 // Office C2R
            if (f.Contains("autoplay") && f.Contains("adobe")) return true; // Adobe Master Collection
            if (f.Contains("adobe") && f.Contains("master collection")) return true;
            return false;
        }

        // ---- Phase 2 special keywords ----
        private static bool IsPhase2Special(string f)
        {
            if (f.Contains("acrordr")) return true;      // Adobe Reader - child process on extract
            if (f.Contains("potplayer")) return true;
            if (f.Contains("opencodec")) return true;
            if (f.Contains("k-lite")) return true;
            if (f.Contains("anydesk")) return true;
            // NOTE (Cowder review): "pw" too broad -> use "partition wizard" / "pwism".
            if (f.Contains("unlocker")) return true;
            if (f.Contains("partition wizard")) return true;
            if (f.Contains("pwism")) return true;        // MiniTool Partition Wizard setup exe
            return false;
        }

        public static InstallerGroup Detect(string fileName)
        {
            var f = (fileName ?? string.Empty).ToLowerInvariant();

            // Phase 2 must be checked BEFORE Phase 1 to avoid mis-routing.
            if (IsPhase2Skip(f)) return InstallerGroup.Phase2_Skip;
            if (IsPhase2Special(f)) return InstallerGroup.Phase2_Special;

            // Phase 1 standard keywords.
            if (Phase1Keywords.Any(k => f.Contains(k)))
                return InstallerGroup.Phase1;

            // Anything else -> fall back to standard Phase 1 UI automation.
            return InstallerGroup.Phase1;
        }
    }
}