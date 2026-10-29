using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace OneMoreClick.Core
{
    /// <summary>
    /// UI Automation สำหรับ installer ที่ ignore silent flag
    /// ใช้ Win32 API FindWindow/EnumChildWindows/SendMessage
    /// เพื่อหาและคลิกปุ่ม Next/Install/Finish/OK อัตโนมัติ
    /// </summary>
    public static class InstallerAutomation
    {
        // ── Win32 P/Invoke ────────────────────────────────────────────
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool EnumChildWindows(IntPtr hwndParent, EnumWindowProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool EnumWindows(EnumWindowProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr GetDlgItem(IntPtr hDlg, int nIDDlgItem);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        private delegate bool EnumWindowProc(IntPtr hWnd, IntPtr lParam);

        private const uint BM_CLICK    = 0x00F5;
        private const uint WM_CLOSE    = 0x0010;
        private const uint WM_GETTEXT  = 0x000D;
        private const uint BM_GETCHECK = 0x00F0;
        private const uint BM_SETCHECK = 0x00F1;
        private const uint BST_CHECKED = 1;
        private const uint BST_UNCHECKED = 0;

        // ── App-specific rules ───────────────────────────────────────

        /// <summary>
        /// กำหนด component checkbox ที่ต้องการติ๊ก/เอาออก ก่อนคลิก Next/Install
        /// key = baseName ของ installer, value = (checkThese, uncheckThese)
        /// </summary>
        private static readonly Dictionary<string, (string[] check, string[] uncheck)> AppRules = new()
        {
            ["open codec"] = (
                check:   new[] { "FFMPEG", "Intel H.264", "Intel H.264 MVC" },
                uncheck: new[] { "Restart" }
            ),
            ["asio4all"] = (
                check:   Array.Empty<string>(),
                uncheck: new[] { "Restart", "Restart now", "Restart Windows" }
            ),
            ["potplayer"] = (
                check:   new[] { "FFMPEG", "Intel H.264" },
                uncheck: new[] { "Restart" }
            ),
        };

        // ── Button labels (รองรับหลายภาษา) ────────────────────────────
        private static readonly string[] NextButtons = {
            "Next", "Next >", "&Next >", "ถัดไป", "ถัดไป >", "次へ", "下一步",
            "下一步 >", "Suivant", "Siguiente", "Weiter", "Avanti"
        };

        private static readonly string[] InstallButtons = {
            "Install", "&Install", "Installieren", "Installer", "Instalar",
            "ติดตั้ง", "安装", "インストール"
        };

        private static readonly string[] AcceptButtons = {
            "I &Agree", "I Agree", "&Agree", "Agree", "Accept",
            "ยอมรับ", "同意する", "接受", "Aceptar", "Accepter"
        };

        private static readonly string[] FinishButtons = {
            "Finish", "&Finish", "Fertigstellen", "Terminer", "Finalizar",
            "เสร็จสิ้น", "完成", "完了", "Finsh", "Close"
        };

        private static readonly string[] OkButtons = {
            "OK", "Ok", "確定", "ตกลง", "确认"
        };

        private static readonly string[] CancelButtons = {
            "Cancel", "&Cancel"
        };

        private static readonly string[] RestartCheckboxTexts = {
            "Restart", "Restart now", "Restart Windows", "Reboot",
            "รีสตาร์ท", "รีสตาร์ทตอนนี้", "再起動", "重启"
        };

        // ── Public API ────────────────────────────────────────────────

        /// <summary>
        /// เรียกใช้ UI automation สำหรับ installer ที่ระบุ
        /// วน loop ทุก 1.5 วิ หาหน้าต่าง installer → คลิก Next/Install/Finish/OK
        /// timeout สูงสุด 180 วิ (3 นาที)
        /// </summary>
        public static bool AutoInstall(string installerFileName, int timeoutSec = 180)
        {
            try
            {
                var baseName = Path.GetFileNameWithoutExtension(installerFileName).ToLowerInvariant();
                var sw = Stopwatch.StartNew();

                Log($"[AutoInstall] Starting automation for '{baseName}' (timeout {timeoutSec}s)");

                while (sw.Elapsed.TotalSeconds < timeoutSec)
                {
                    // หาหน้าต่าง installer ที่เกี่ยวข้อง
                    var installerWindows = FindInstallerWindows(baseName);

                    if (installerWindows.Count == 0)
                    {
                        // ไม่มีหน้าต่าง installer → installation เสร็จแล้วหรือยังไม่เริ่ม
                        Thread.Sleep(1500);
                        continue;
                    }

                    bool clickedAny = false;

                    foreach (var hWnd in installerWindows)
                    {
                        if (!IsWindow(hWnd)) continue;

                        // 🎯 จัดการ component checkboxes ตาม AppRules (Open Codec)
                        HandleAppRules(hWnd, baseName);

                        // 🎯 จัดการ restart checkbox ก่อน (ASIO4ALL)
                        HandleRestartCheckbox(hWnd);

                        // 🎯 คลิกปุ่มตามลำดับความสำคัญ — ถ้าเจอ Finish → return ทันที!
                        if (ClickButtonInWindow(hWnd, AcceptButtons, "Accept")) { clickedAny = true; }
                        if (ClickButtonInWindow(hWnd, NextButtons, "Next"))     { clickedAny = true; }
                        if (ClickButtonInWindow(hWnd, InstallButtons, "Install")) { clickedAny = true; }

                        // ⭐ Finish button = installation เสร็จสมบูรณ์ → Kill process ได้
                        if (ClickButtonInWindow(hWnd, FinishButtons, "Finish"))
                        {
                            Log($"[AutoInstall] ✅ Finish detected — install complete, returning early");
                            Thread.Sleep(1000); // รอ cleanup เล็กน้อย
                            return true;  // ← EARLY RETURN ไม่รอ timeout
                        }

                        if (ClickButtonInWindow(hWnd, OkButtons, "OK"))          { clickedAny = true; }

                        // ถ้าเจอปุ่ม Cancel → window นี้กำลังจะปิด ไม่ต้องทำอะไร
                    }

                    if (clickedAny)
                    {
                        Log($"[AutoInstall] Clicked a button — waiting for next window...");
                        Thread.Sleep(2000); // รอให้หน้าถัดไปโหลด
                    }
                    else
                    {
                        Thread.Sleep(1500);
                    }

                    // เช็คว่า process ที่เป็น installer ยังอยู่ไหม
                    if (!IsInstallerProcessAlive(baseName))
                    {
                        Log($"[AutoInstall] No installer process left — installation likely done");
                        return true;
                    }
                }

                Log($"[AutoInstall] Timeout after {timeoutSec}s");
                return false;
            }
            catch (Exception ex)
            {
                Log($"[AutoInstall] Error: {ex.Message}");
                return false;
            }
        }

        // ── Window finding ───────────────────────────────────────────

        /// <summary>
        /// ค้นหาหน้าต่าง installer ที่เปิดอยู่ (public สำหรับใช้จาก ProcessHelper)
        /// </summary>
        public static List<IntPtr> FindInstallerWindows(string baseName)
        {
            var results = new List<IntPtr>();
            var keywords = new[] { baseName, "setup", "install" };

            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd)) return true;

                var sb = new StringBuilder(512);
                GetWindowText(hWnd, sb, sb.Capacity);
                var title = sb.ToString().ToLowerInvariant();

                // ต้องมี keyword อย่างน้อย 1 อัน
                if (keywords.Any(k => title.Contains(k)))
                {
                    results.Add(hWnd);
                }

                return true;
            }, IntPtr.Zero);

            return results;
        }

        private static bool IsInstallerProcessAlive(string baseName)
        {
            var keywords = new[] { baseName, "setup", "install" };
            return Process.GetProcesses()
                .Any(p =>
                {
                    try
                    {
                        var name = p.ProcessName.ToLowerInvariant();
                        return keywords.Any(k => name.Contains(k));
                    }
                    catch { return false; }
                });
        }

        // ── App rules handling (component checkboxes) ────────────────

        /// <summary>
        /// จัดการ checkboxes ตาม AppRules (e.g. ติ๊ก FFMPEG / Intel H.264)
        /// </summary>
        private static void HandleAppRules(IntPtr hWnd, string baseName)
        {
            if (!AppRules.TryGetValue(baseName, out var rules)) return;

            EnumChildWindows(hWnd, (child, lp) =>
            {
                var text = GetControlText(child);
                if (string.IsNullOrEmpty(text)) return true;

                var className = GetControlClassName(child);
                bool isButton = className.IndexOf("button", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isButton) return true;

                uint state = (uint)SendMessage(child, BM_GETCHECK, IntPtr.Zero, IntPtr.Zero);

                // ✅ ติ๊ก checkbox ที่ควรจะถูกติ๊ก
                foreach (var checkItem in rules.check)
                {
                    if (text.IndexOf(checkItem, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (state == BST_UNCHECKED)
                        {
                            Log($"[AppRules] Checking '{text}'");
                            SendMessage(child, BM_SETCHECK, new IntPtr(BST_CHECKED), IntPtr.Zero);
                        }
                        break;
                    }
                }

                // ❌ เอาออกจาก checkbox ที่ไม่ต้องการ
                foreach (var uncheckItem in rules.uncheck)
                {
                    if (text.IndexOf(uncheckItem, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (state == BST_CHECKED)
                        {
                            Log($"[AppRules] Unchecking '{text}'");
                            SendMessage(child, BM_SETCHECK, new IntPtr(BST_UNCHECKED), IntPtr.Zero);
                        }
                        break;
                    }
                }

                return true;
            }, IntPtr.Zero);
        }

        // ── Button clicking ──────────────────────────────────────────

        private static bool ClickButtonInWindow(IntPtr hWnd, string[] buttonLabels, string label)
        {
            bool found = false;

            EnumChildWindows(hWnd, (child, lp) =>
            {
                var text = GetControlText(child);
                if (string.IsNullOrEmpty(text)) return true;

                // ตรวจสอบว่าตรงกับปุ่มที่ต้องการหรือไม่
                if (buttonLabels.Any(bl => string.Equals(text, bl, StringComparison.OrdinalIgnoreCase)))
                {
                // ตรวจสอบว่าเป็น button จริงๆ (class name = "Button")
                    var className = GetControlClassName(child);
                    if (className.IndexOf("button", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        className.IndexOf("btn", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Log($"[AutoInstall] Clicking '{text}' ({label})");
                        SendMessage(child, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
                        found = true;
                        return false; // stop enumeration
                    }
                }

                return true;
            }, IntPtr.Zero);

            return found;
        }

        // ── Restart checkbox handling (ASIO4ALL) ─────────────────────

        private static void HandleRestartCheckbox(IntPtr hWnd)
        {
            EnumChildWindows(hWnd, (child, lp) =>
            {
                var text = GetControlText(child);
                if (string.IsNullOrEmpty(text)) return true;

                var className = GetControlClassName(child);

                // เป็น checkbox หรือ button ที่มี style BS_AUTOCHECKBOX
                if (className.IndexOf("button", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // เช็คว่ามีข้อความเกี่ยวข้องกับ restart หรือไม่
                    bool isRestartRelated = RestartCheckboxTexts.Any(rt =>
                        text.IndexOf(rt, StringComparison.OrdinalIgnoreCase) >= 0);

                    if (isRestartRelated)
                    {
                        // เช็คสถานะ checkbox
                        uint state = (uint)SendMessage(child, BM_GETCHECK, IntPtr.Zero, IntPtr.Zero);
                        if (state == BST_CHECKED)
                        {
                            Log($"[AutoInstall] Unchecking restart checkbox: '{text}'");
                            SendMessage(child, BM_SETCHECK, new IntPtr(BST_UNCHECKED), IntPtr.Zero);
                        }
                    }
                }

                return true;
            }, IntPtr.Zero);
        }

        // ── Helpers ──────────────────────────────────────────────────

        private static string GetControlText(IntPtr hWnd)
        {
            int len = GetWindowTextLength(hWnd);
            if (len <= 0) return string.Empty;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString().Trim();
        }

        private static string GetControlClassName(IntPtr hWnd)
        {
            var sb = new StringBuilder(256);
            GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        [Conditional("DEBUG")]
        private static void Log(string msg)
        {
            Debug.WriteLine(msg);
        }
    }
}