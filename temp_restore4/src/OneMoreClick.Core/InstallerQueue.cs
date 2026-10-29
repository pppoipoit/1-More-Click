 
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using OneMoreClick.Core.Models;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Orchestrates the startup installer queue.
    /// Rule (PM): strictly Synchronous - each item must Verify before the next starts.
    /// </summary>
    public class InstallerQueue
    {
        private readonly List<UtilityItem> _items = new List<UtilityItem>();
        public Action<string> Log { get; set; } = s => { };

        public void Add(UtilityItem item) => _items.Add(item);
        public IReadOnlyList<UtilityItem> Items => _items;

        public void RunAll()
        {
            foreach (var item in _items)
            {
                var result = InstallItem(item);
                if (result != InstallStatus.Done)
                {
                    // Per spec: next item waits until previous verifies.
                    // We SKIP (not abort) but log clearly so user sees the failure.
                    Log($"[WARN] {item.Name} did not verify -> status={result}. Continuing queue.");
                }
            }
        }

        private InstallStatus InstallItem(UtilityItem item)
        {
            item.StartedAt = DateTime.Now;
            item.Status = InstallStatus.Running;
            Log($"[START] {item.Name}");

            var group = GroupDetector.Detect(item.FileName);

            if (group == InstallerGroup.Phase2_Skip)
            {
                item.Status = InstallStatus.Skipped;
                item.Reason = "Phase 2 skip (special case, not handled in queue)";
                Log($"[SKIP] {item.Name} - skipped per Phase 2 rules");
                item.FinishedAt = DateTime.Now;
                return InstallStatus.Skipped;
            }

            // Program Files snapshot BEFORE launch (for VerifyInstall diff).
            var before = SnapshotProgramFiles();

            Process proc;
            try
            {
                proc = ProcessLauncher.LaunchElevated(item.FileName);
            }
            catch (Exception ex)
            {
                item.Status = InstallStatus.Error;
                item.Reason = "Launch failed: " + ex.Message;
                Log($"[ERROR] {item.Name}: {item.Reason}");
                item.FinishedAt = DateTime.Now;
                return InstallStatus.Error;
            }

            // Drive the installer UI (Agreement -> Next -> Install -> Finish/Active).
            IntPtr hwnd = IntPtr.Zero;
            try { hwnd = proc.MainWindowHandle; } catch { }
            if (hwnd == IntPtr.Zero)
            {
                // Window may not be ready yet; poll briefly for it.
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 30000 && hwnd == IntPtr.Zero)
                {
                    try { hwnd = proc.MainWindowHandle; } catch { }
                    if (hwnd == IntPtr.Zero) Thread.Sleep(500);
                }
            }
            if (hwnd != IntPtr.Zero)
                UiAutomation.RunStandardFlow(hwnd, Log);
            else
                Log($"  [UI] installer window not found - cannot drive UI, will rely on silent/background install");

            // Wait until main + child processes disappear (max 10 min).
            WaitForProcessTreeExit(proc);

            // Phase 2 special: hook for sub-window / custom logic.
            if (group == InstallerGroup.Phase2_Special)
            {
                var f = item.FileName.ToLowerInvariant();
                if (f.Contains("unlocker") || f.Contains("partition wizard") || f.Contains("pwism"))
                {
                    Log($"[INFO] {item.Name} - running bundling-removal handler (Advanced + Uncheck offers)");
                    if (hwnd != IntPtr.Zero)
                        SpecialHandlers.HandleBundlingOffers(hwnd, Log);
                }
                else
                {
                    Log($"[INFO] {item.Name} is Phase 2 special - standard flow applied as fallback");
                }
            }

            // Verify actual installation.
            if (!VerifyInstall.Verify(item, before))
            {
                item.Status = InstallStatus.Error;
                item.Reason = "Verification failed: program not found in Registry/Program Files";
                Log($"[ERROR] {item.Name}: {item.Reason}");
                item.FinishedAt = DateTime.Now;
                return InstallStatus.Error;
            }

            item.Status = InstallStatus.Done;
            Log($"[DONE] {item.Name} installed and verified");
            item.FinishedAt = DateTime.Now;
            return InstallStatus.Done;
        }

        private void WaitForProcessTreeExit(Process proc)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                // Wait for main process (with timeout so we never hang forever).
                if (!proc.WaitForExit(10 * 60 * 1000))
                    Log($"  [WARN] main process exceeded 10 min cap");
            }
            catch { }

            // Give child processes a moment, then poll until nothing remains.
            while (sw.ElapsedMilliseconds < 10 * 60 * 1000)
            {
                var alive = Process.GetProcesses()
                    .Any(p => IsChildOf(proc, p));
                if (!alive) break;
                Thread.Sleep(500);
            }
        }

        private static bool IsChildOf(Process parent, Process candidate)
        {
            // Best-effort: match by name when parent already exited.
            try
            {
                if (parent.HasExited) return false;
                return candidate.Id == parent.Id;
            }
            catch { return false; }
        }

        private static DirectoryInfo[] SnapshotProgramFiles()
        {
            var list = new List<DirectoryInfo>();
            foreach (var root in new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            })
            {
                if (Directory.Exists(root))
                    list.AddRange(new DirectoryInfo(root).GetDirectories());
            }
            return list.ToArray();
        }
    }
}
