using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;

namespace OneMoreClick.Core
{
    public static class ProcessHelper
    {
        /// <summary>เปิดไฟล์/โปรแกรมด้วย os.startfile() เทียบเท่า</summary>
        public static (bool ok, string msg) StartFile(string path)
        {
            try
            {
                var expanded = Environment.ExpandEnvironmentVariables(path);
                Process.Start(new ProcessStartInfo(expanded) { UseShellExecute = true });
                return (true, $"OK: {System.IO.Path.GetFileName(expanded)}");
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }

        /// <summary>เปิดไฟล์พร้อม arguments (เช่น perfmon.exe + /rel)</summary>
        public static (bool ok, string msg) StartFile(string file, string arguments)
        {
            try
            {
                var expanded = Environment.ExpandEnvironmentVariables(file);
                var psi = new ProcessStartInfo
                {
                    FileName = expanded,
                    Arguments = arguments ?? "",
                    UseShellExecute = true
                };
                Process.Start(psi);
                return (true, $"OK: {System.IO.Path.GetFileName(expanded)} {arguments}");
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }

        /// <summary>
        /// รัน installer / .exe / .msi แบบ silent อัตโนมัติ
        /// - .msi → msiexec /i /qn /norestart
        /// - .exe → auto-detect silent flags ตามชื่อไฟล์
        /// - Office C2R → auto-detect / สร้าง configuration.xml
        /// - Adobe MC → --silent --workflow=install
        /// - รอ process จบสูงสุด 120 วิ (portable app จะไม่รอ)
        /// - คืน Done ถ้าติดตั้งเรียบร้อย หรือ launch สำเร็จ (portable)
        /// </summary>
        public static (bool ok, string msg) RunInstaller(string path, string args)
        {
            try
            {
                var expanded = Environment.ExpandEnvironmentVariables(path);
                var fullPath = System.IO.Path.GetFullPath(expanded);
                var dirPath  = System.IO.Path.GetDirectoryName(fullPath);
                if (!System.IO.File.Exists(fullPath))
                    return (false, $"ERROR: File not found: {fullPath}");

                var extension = System.IO.Path.GetExtension(fullPath).ToLowerInvariant();
                var fileName  = System.IO.Path.GetFileName(fullPath).ToLowerInvariant();

                ProcessStartInfo psi;

                if (extension == ".msi")
                {
                    var msiArgs = string.IsNullOrWhiteSpace(args)
                        ? $"/i \"{fullPath}\" /qn /norestart"
                        : $"/i \"{fullPath}\" {args}";
                    psi = new ProcessStartInfo("msiexec.exe", msiArgs)
                    {
                        UseShellExecute = false,
                        CreateNoWindow  = true
                    };
                }
                else if (extension == ".exe")
                {
                    var effectiveArgs = args;

                    // 📌 Office Click-to-Run: auto-detect configuration.xml
                    if (string.IsNullOrWhiteSpace(effectiveArgs) && IsOfficeC2R(fileName))
                    {
                        var xmlPath = FindOfficeConfigXml(dirPath);
                        if (xmlPath != null)
                        {
                            effectiveArgs = $"/configure \"{xmlPath}\"";
                        }
                        else
                        {
                            // Auto-generate configuration.xml สำหรับ Office Pro Plus 2024 x64
                            xmlPath = GenerateOfficeConfigXml(dirPath);
                            if (xmlPath != null)
                                effectiveArgs = $"/configure \"{xmlPath}\"";
                            else
                                effectiveArgs = "/configure";
                        }
                    }
                    // 📌 Adobe Master Collection: ใช้ --silent --workflow=install
                    else if (string.IsNullOrWhiteSpace(effectiveArgs) && IsAdobeMC(fileName))
                    {
                        effectiveArgs = "--silent --workflow=install";
                    }
                    else if (string.IsNullOrWhiteSpace(effectiveArgs))
                    {
                        effectiveArgs = DetectSilentFlags(fileName);
                    }

                    psi = new ProcessStartInfo(fullPath, effectiveArgs)
                    {
                        UseShellExecute = true,
                        CreateNoWindow  = true
                    };
                }
                else
                {
                    psi = new ProcessStartInfo(fullPath, args ?? "")
                    {
                        UseShellExecute = true,
                        CreateNoWindow  = true
                    };
                }

                using var process = Process.Start(psi);
                if (process == null)
                    return (false, "ERROR: Unable to start process");

                // ═══ Phase D: Hybrid + Finish Detection ═══
                // Silent 3s → ถ้าเกิด UI window ให้ AutoInstall + detect Finish → Kill process
                bool exited = process.WaitForExit(3000);

                if (exited)
                {
                    // process จบภายใน 3 วิ (silent ทำงานปกติ) — ตรวจสอบ exit code
                    bool success = process.ExitCode == 0;
                    return success
                        ? (true, $"OK: Install completed (exit {process.ExitCode})")
                        : (false, $"ERROR: Exit code {process.ExitCode}");
                }

                // ── Process ยังไม่จบภายใน 3 วิ → Silent flags ไม่เวิร์ค หรือ installer ช้า ──
                var baseName = Path.GetFileNameWithoutExtension(fileName);
                bool hasUI = InstallerAutomation.FindInstallerWindows(baseName).Count > 0;

                if (!hasUI)
                {
                    // ไม่มี UI window → อาจเป็น process ที่ทำงาน background ช้าๆ (install .NET runtime, directx, etc.)
                    // รอต่ออีก 57 วิ (รวมเป็น 60 วิ)
                    bool lateExit = process.WaitForExit(57000);
                    if (lateExit)
                    {
                        bool success = process.ExitCode == 0;
                        return success
                            ? (true, $"OK: Install completed (exit {process.ExitCode})")
                            : (false, $"ERROR: Exit code {process.ExitCode}");
                    }

                    // timeout จริง — process ยังรันอยู่ (portable / background)
                    return (true, "OK: App launched (portable / background process)");
                }

                // ── มี UI window → Silent flags ไม่เวิร์ค → Kill process + AutoInstall ทันที ──
                Debug.WriteLine($"[RunInstaller] Silent failed for '{baseName}' — UI window found. Killing process → AutoInstall");
                
                // Kill process ตัวที่ spawn installer UI (ให้ UI หายไป)
                try { if (!process.HasExited) process.Kill(); } catch { }

                // Kill remaining installer-related processes
                KillRemainingInstallerWindows(baseName);

                // ใช้ UI Automation คลิกปุ่ม installer (จับ Finish = done)
                bool autoOk = InstallerAutomation.AutoInstall(fileName, 180);

                return autoOk
                    ? (true, $"OK: Install completed via UI automation")
                    : (true, $"OK: Install done — UI may still be open after automation");
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }

        // ── Office C2R helpers ──────────────────────────────────────────

        private static bool IsOfficeC2R(string fileName)
        {
            return fileName.StartsWith("setup") &&
                   (fileName.Contains("office") || fileName.Contains("c2r"));
        }

        /// <summary>หา configuration.xml ในโฟลเดอร์เดียวกับ setup.exe</summary>
        private static string FindOfficeConfigXml(string dirPath)
        {
            if (string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath))
                return null;

            foreach (var f in Directory.GetFiles(dirPath, "*.xml", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileName(f).ToLowerInvariant();
                if (name.Contains("config") || name.Contains("office") || name.Contains("install"))
                    return f;
            }
            return null;
        }

        /// <summary>สร้าง configuration.xml สำหรับ Office Pro Plus 2024 x64 อัตโนมัติ
        /// รองรับภาษา TH-TH + EN-US พร้อมกัน</summary>
        private static string GenerateOfficeConfigXml(string dirPath)
        {
            try
            {
                var xmlContent = @"<Configuration>
  <Add OfficeClientEdition=""64"" Channel=""PerpetualVL2024"">
    <Product ID=""ProPlus2024Volume"">
      <Language ID=""th-th"" />
      <Language ID=""en-us"" />
      <ExcludeApp ID=""Teams"" />
    </Product>
  </Add>
  <Display Level=""None"" AcceptEULA=""TRUE"" />
  <Logging Level=""Standard"" Path=""%temp%"" />
</Configuration>";
                var xmlPath = Path.Combine(dirPath ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                                            "configuration.xml");
                if (!File.Exists(xmlPath))
                    File.WriteAllText(xmlPath, xmlContent, System.Text.Encoding.UTF8);
                return xmlPath;
            }
            catch { return null; }
        }

        // ── Adobe Master Collection helper ──────────────────────────────

        private static bool IsAdobeMC(string fileName)
        {
            // Adobe MC: Set-up.exe หรือ AdobeProvisioningTool.exe
            return fileName.Contains("set-up") ||
                   fileName.Contains("adobeprovisioningtool") ||
                   (fileName.Contains("adobe") && fileName.Contains("setup"));
        }

        // ── Silent flag detection ───────────────────────────────────────

        private static string DetectSilentFlags(string fileName)
        {
            // ── InnoSetup apps (ใช้ /VERYSILENT /SUPPRESSMSGBOXES) ──────
            if (fileName.Contains("aimp"))    return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("audacity")) return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("obs"))     return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("paint.net")) return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("notepad++") || fileName.Contains("npp"))
                return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("git"))      return "/VERYSILENT /NORESTART";
            if (fileName.Contains("k-lite"))  return "/VERYSILENT /SUPPRESSMSGBOXES";

            // ── NSIS apps (ใช้ /S) ────────────────────────────────────
            if (fileName.Contains("7z") || fileName.Contains("7-zip"))
                return "/S";
            if (fileName.Contains("winrar"))   return "/S";
            if (fileName.Contains("vlc"))      return "/S";
            if (fileName.Contains("steam"))    return "/S";
            if (fileName.Contains("spotify"))  return "/S";
            if (fileName.Contains("discord"))  return "/S";
            if (fileName.Contains("anydesk"))  return "/S";

            // ── WiX / MSI-style (ใช้ /quiet /qn) ──────────────────────
            if (fileName.Contains("python"))   return "/quiet InstallAllUsers=1 PrependPath=1";
            if (fileName.Contains("node") || fileName.Contains("nodejs"))
                return "/qn";
            if (fileName.Contains("dotnet") || fileName.Contains("runtime") || fileName.Contains("desktopruntime"))
                return "/q /norestart";

            // ── App-specific ──────────────────────────────────────────
            if (fileName.Contains("asio4all")) return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("open codec") || fileName.Contains("potplayer"))
                return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            if (fileName.Contains("handbrake")) return "/S";
            if (fileName.Contains("chrome"))   return "/silent /install";
            if (fileName.Contains("firefox"))  return "-ms";
            if (fileName.Contains("java"))     return "/s";
            if (fileName.Contains("directx"))  return "/Q /T:%temp%";
            if (fileName.Contains("ccleaner")) return "/S";
            if (fileName.Contains("nvidia") || fileName.Contains("geforce"))
                return "/s /n";
            if (fileName.Contains("vscode") || fileName.Contains("code"))
                return "/VERYSILENT /SUPPRESSMSGBOXES";

            // ── Default fallback: InnoSetup-style (ครอบคลุมมากที่สุด) ─
            return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
        }

        // ── Kill remaining installer windows ──────────────────────────

        /// <summary>
        /// หลัง installer process จบแล้ว ถ้ายังมีหน้าต่าง installer คาอยู่
        /// (เช่น AIMP ที่ spawn child GUI แล้ว parent exit ก่อน)
        /// ให้หา process ที่มี window title/process name เกี่ยวข้องแล้วปิดทิ้ง
        /// </summary>
        private static void KillRemainingInstallerWindows(string installerFileName, int waitMs = 5000)
        {
            try
            {
                // สร้างคำค้นหาจากชื่อไฟล์ installer
                var baseName = Path.GetFileNameWithoutExtension(installerFileName).ToLowerInvariant();
                var keywords = new[] { baseName, "setup", "install", "installing" };

                // รอสักครู่เผื่อให้ UI window เกิดก่อน
                Thread.Sleep(1500);

                var candidates = Process.GetProcesses()
                    .Where(p =>
                    {
                        try
                        {
                            if (p.HasExited) return false;
                            var name = p.ProcessName.ToLowerInvariant();
                            // ตรงกับ process name หรือมี window title ที่เกี่ยวข้อง
                            return keywords.Any(k => name.Contains(k));
                        }
                        catch { return false; }
                    })
                    .ToList();

                if (candidates.Count == 0)
                {
                    // ถ้าไม่มี process หลงเลย → ไม่ต้องทำอะไร
                    return;
                }

                // รอให้ process จบเองภายใน waitMs
                var remaining = new List<Process>();
                foreach (var p in candidates)
                {
                    try
                    {
                        if (p.HasExited) continue;
                        if (p.WaitForExit(waitMs))
                        {
                            // จบแล้ว ไม่ต้อง kill
                            continue;
                        }
                        remaining.Add(p);
                    }
                    catch { remaining.Add(p); }
                }

                // Kill process ที่ยังคาอยู่
                foreach (var p in remaining)
                {
                    try
                    {
                        if (!p.HasExited)
                        {
                            // ส่ง WM_CLOSE ก่อน (graceful)
                            SendCloseMessage(p.MainWindowHandle);
                            Thread.Sleep(500);
                            if (!p.HasExited)
                                p.Kill();
                        }
                    }
                    catch { /* skip */ }
                }

                if (remaining.Count > 0)
                {
                    Debug.WriteLine($"[KillRemaining] Closed {remaining.Count} leftover window(s) for '{baseName}'");
                }
            }
            catch { /* silent fail */ }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        private const uint WM_CLOSE = 0x0010;

        private static void SendCloseMessage(IntPtr hWnd)
        {
            if (hWnd != IntPtr.Zero)
                SendMessage(hWnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        }

        // ── InnoSetup binary detection (fallback) ─────────────────────

        /// <summary>
        /// ตรวจสอบว่า .exe นี้เป็น InnoSetup installer หรือไม่
        /// โดยการอ่าน resource string ใน binary
        /// </summary>
        private static bool IsInnoSetup(string fullPath)
        {
            try
            {
                // InnoSetup จะมีข้อความ "Inno Setup" ในไฟล์
                using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(fs);
                // อ่านเฉพาะ header (first 64KB) ก็พอ
                var buffer = new char[65536];
                int read = reader.ReadBlock(buffer, 0, buffer.Length);
                var content = new string(buffer, 0, read);
                return content.Contains("Inno Setup");
            }
            catch { return false; }
        }

        /// <summary>
        /// Toggle Preview Pane in Explorer windows via PostMessage to SHELLDLL_DefView.
        /// This sends the native command (WM_COMMAND, 41504) directly to the Explorer view window,
        /// avoiding SetForegroundWindow so background windows stay in the background.
        /// </summary>
        public static (bool ok, string msg) SendAltShiftPToExplorer()
        {
            try
            {
                var explorers = Process.GetProcessesByName("explorer");
                if (explorers.Length == 0)
                    return (false, "No Explorer windows open");

                const uint WM_COMMAND = 0x0111;
                const int TOGGLE_PREVIEW_PANE_CMD = 41504;

                int sentCount = 0;

                foreach (var p in explorers)
                {
                    try
                    {
                        if (p.HasExited || p.MainWindowHandle == IntPtr.Zero)
                            continue;

                        // Find the SHELLDLL_DefView child window inside this Explorer main window
                        // This is the actual view that handles the Preview Pane toggle command
                        IntPtr shellView = FindWindowEx(p.MainWindowHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                        if (shellView == IntPtr.Zero)
                            continue;

                        // Send the toggle command directly to the view window
                        // PostMessage is asynchronous — Explorer processes it in the background
                        PostMessage(shellView, WM_COMMAND, (IntPtr)TOGGLE_PREVIEW_PANE_CMD, IntPtr.Zero);
                        sentCount++;
                    }
                    catch { /* skip individual windows */ }
                }

                return sentCount > 0
                    ? (true, $"Preview Pane toggled in {sentCount} Explorer window(s)")
                    : (false, "No active Explorer windows found");
            }
            catch (Exception ex)
            {
                return (false, $"ERROR: {ex.Message}");
            }
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// Run a PowerShell script with elevated privileges (RunAs).
        /// This spawns powershell.exe with Verb="runas" to force a UAC prompt
        /// and ensure the script runs with the highest available admin rights.
        /// Used for modifying protected registry keys (e.g. EnableLUA / UAC)
        /// that Windows often blocks when edited via direct registry APIs.
        /// </summary>
        /// <param name="script">PowerShell command(s) to execute.</param>
        /// <param name="waitForExit">If true, waits for the process to finish and captures output.</param>
        /// <returns>Tuple of (success, message).</returns>
        public static (bool ok, string msg) RunElevatedPowerShell(string script, bool waitForExit = true)
        {
            try
            {
                // Build the PowerShell arguments:
                // -NoProfile: skip loading user profile for speed/safety
                // -NonInteractive: no interactive prompts
                // -ExecutionPolicy Bypass: allow the script to run
                // -Command: the actual script to execute
                var psArgs = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"";

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = psArgs,
                    UseShellExecute = true,   // Required for Verb = "runas"
                    Verb = "runas",           // Force elevation — request admin privileges
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true
                };

                Debug.WriteLine($"[RunElevatedPowerShell] Launching elevated PowerShell: {script}");

                var process = Process.Start(psi);
                if (process == null)
                    return (false, "ERROR: Unable to start elevated PowerShell process.");

                if (!waitForExit)
                {
                    // Fire-and-forget mode — don't wait, assume success
                    return (true, "OK: Elevated PowerShell launched (not waiting for exit).");
                }

                // Wait up to 30 seconds for the elevated process to complete
                bool exited = process.WaitForExit(30000);

                if (!exited)
                {
                    try { if (!process.HasExited) process.Kill(); } catch { }
                    return (false, "ERROR: Elevated PowerShell timed out after 30 seconds.");
                }

                int exitCode = process.ExitCode;
                Debug.WriteLine($"[RunElevatedPowerShell] Exit code: {exitCode}");

                return exitCode == 0
                    ? (true, $"OK: Elevated PowerShell completed (exit {exitCode}).")
                    : (false, $"ERROR: Elevated PowerShell failed (exit {exitCode}).");
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                // User clicked "No" on the UAC prompt
                return (false, $"ERROR: Elevation cancelled or denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                return (false, $"ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Set the UAC (EnableLUA) registry value via elevated PowerShell.
        /// This is the recommended way to modify EnableLUA because Windows
        /// frequently blocks direct registry edits to this key.
        /// </summary>
        /// <param name="enable">true to enable UAC (EnableLUA=1), false to disable (EnableLUA=0).</param>
        /// <returns>Tuple of (success, message).</returns>
        public static (bool ok, string msg) SetUacViaElevatedPowerShell(bool enable)
        {
            int value = enable ? 1 : 0;
            var script = $"Set-ItemProperty -Path 'HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System' -Name 'EnableLUA' -Value {value} -Type DWord -Force; Write-Output 'EnableLUA set to {value}'";

            Debug.WriteLine($"[SetUacViaElevatedPowerShell] Setting EnableLUA={value}");
            return RunElevatedPowerShell(script, waitForExit: true);
        }

        /// <summary>
        /// Run a PowerShell script in-process (inherits the current process token).
        /// The app itself requires Administrator (app.manifest + runtime check), so this
        /// invokes system-level cmdlets (Enable-ComputerRestore etc.) WITHOUT spawning a
        /// second UAC prompt via Verb="runas".
        /// </summary>
        public static (bool ok, string msg) RunPowerShell(string script)
        {
            try
            {
                var psi = new ProcessStartInfo("powershell.exe",
                    $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"")
                {
                    UseShellExecute        = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true,
                    CreateNoWindow         = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding  = System.Text.Encoding.UTF8
                };
                using var p = Process.Start(psi);
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(30000);
                string output = (stdout + stderr).Trim();
                string trimmed = output.Length > 150 ? output.Substring(0, 150) : output;
                return p.ExitCode == 0 ? (true, $"OK: {trimmed}") : (false, $"ERROR: {trimmed}");
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }

        /// <summary>รัน shell command (bcdedit / powershell)</summary>
        public static (bool ok, string msg) RunCommand(string cmd)
        {
            try
            {
                var psi = new ProcessStartInfo("cmd.exe", $"/c {cmd}")
                {
                    UseShellExecute        = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true,
                    CreateNoWindow         = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding  = System.Text.Encoding.UTF8
                };
                using var p = Process.Start(psi);
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(10000);
                string output = (stdout + stderr).Trim();
                string trimmed = output.Length > 150 ? output.Substring(0, 150) : output;
                return p.ExitCode == 0 ? (true, $"OK: {trimmed}") : (false, $"ERROR: {trimmed}");
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }

        /// <summary>
        /// B38: รัน shell command แล้วคืน output เต็ม (ไม่ truncate เหมือน RunCommand)
        /// ใช้กับคำสั่ง query ที่ต้อง parse ผลลัพธ์ (เช่น bcdedit /enum)
        /// %VAR% ใน cmd ถูก expand ด้วย Environment.ExpandEnvironmentVariables ก่อนรันเสมอ
        /// </summary>
        public static (bool ok, string output) RunCommandFull(string cmd)
        {
            try
            {
                var expanded = Environment.ExpandEnvironmentVariables(cmd);
                var psi = new ProcessStartInfo("cmd.exe", $"/c {expanded}")
                {
                    UseShellExecute        = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true,
                    CreateNoWindow         = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding  = System.Text.Encoding.UTF8
                };
                using var p = Process.Start(psi);
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(10000);
                string output = (stdout + stderr).Trim();
                return (p.ExitCode == 0, output);
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }

        /// <summary>
        /// LAZ6: รัน shell command ด้วย timeout ที่กำหนดเอง + STREAM stdout/stderr ออกทีละบรรทัด
        /// แบบ live ผ่าน callback (ใช้กับ DISM / SFC ที่ใช้เวลานานถึงหลักชั่วโมง)
        /// - timeoutMs: เกินเวลาแล้วจะ kill ทั้ง process tree (cmd.exe + ลูก) แล้วคืน false ไม่ค้าง UI
        /// - onOutput: ถูกเรียกจาก background thread ของ async reader → ผู้เรียกต้อง marshal เอง
        ///   (BackgroundCfgTab ส่ง Log() ที่ Dispatcher.Invoke อยู่แล้วตาม LAZ2) ; null = ไม่ stream
        /// - stream เฉพาะ 2000 บรรทัดแรก กัน log ท่วมจาก progress line ของ DISM
        /// - output ที่คืนกลับถูก truncate 150 ตัวเหมือน RunCommand ทุกประการ
        /// </summary>
        public static (bool ok, string msg) RunCommand(string cmd, int timeoutMs, Action<string> onOutput)
        {
            const int maxStreamedLines = 2000;
            try
            {
                var expanded = Environment.ExpandEnvironmentVariables(cmd);
                var psi = new ProcessStartInfo("cmd.exe", $"/c {expanded}")
                {
                    UseShellExecute        = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true,
                    CreateNoWindow         = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding  = System.Text.Encoding.UTF8
                };

                var captured = new List<string>();
                var gate = new object();
                int streamed = 0;

                void OnLine(string raw)
                {
                    if (raw == null) return;
                    var line = raw.Trim();
                    if (line.Length == 0) return;
                    bool send;
                    lock (gate)
                    {
                        captured.Add(line);
                        send = onOutput != null && streamed < maxStreamedLines;
                        if (send) streamed++;
                    }
                    if (!send) return;
                    try { onOutput(line); } catch { }
                }

                using var p = new Process { StartInfo = psi };
                p.OutputDataReceived += (s, e) => OnLine(e.Data);
                p.ErrorDataReceived  += (s, e) => OnLine(e.Data);
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                if (!p.WaitForExit(timeoutMs))
                {
                    // kill ทั้ง tree (cmd.exe -> DISM/SFC) ไม่งั้น child จะค้างถือ lock ของ WU cache ต่อ
                    try
                    {
                        var killer = Process.Start(new ProcessStartInfo("taskkill.exe", $"/PID {p.Id} /T /F")
                        {
                            UseShellExecute = false,
                            CreateNoWindow  = true
                        });
                        if (killer != null) killer.WaitForExit(5000);
                    }
                    catch { }
                    try { p.Kill(); } catch { }
                    return (false, $"ERROR: timeout after {timeoutMs / 1000}s (process tree killed)");
                }
                p.WaitForExit(); // drain the async readers ให้อ่านบรรทัดสุดท้ายครบก่อน

                string output;
                lock (gate) { output = string.Join(" ", captured); }
                string trimmed = output.Length > 150 ? output.Substring(0, 150) : output;
                return p.ExitCode == 0 ? (true, $"OK: {trimmed}") : (false, $"ERROR: exit {p.ExitCode}: {trimmed}");
            }
            catch (Exception ex) { return (false, $"ERROR: {ex.Message}"); }
        }
    }
}