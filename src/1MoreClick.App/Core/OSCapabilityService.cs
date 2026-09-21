using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace OneMoreClick.Core
{
    // ══════════════════════════════════════════════════════════════════════════════
    // Phase 1 — Win7 Safe-Mode UI + Legacy Compatibility Layer
    // ═════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// ระดับความสามารถของ OS ที่แอปรับได้ (Phase 1)
    /// <para>SafeMode = Win7 (6.1) และเก่ากว่า → fallback theme + ฟีเจอร์ที่พึ่ง API ใหม่ถูกปิด</para>
    /// <para>Functional = OS ระหว่างกลาง (Win8/8.1, Win10 ก่อน 20H1) → เกือบครบ แต่ไม่มี DWM coloring</para>
    /// <para>Full = Win10 20H1 (build 19041) ขึ้นไป หรือ Win11 → ครบทุกฟีเจอร์</para>
    /// </summary>
    public enum OsTier
    {
        SafeMode = 0,
        Functional = 1,
        Full = 2
    }

    /// <summary>
    /// Phase 1 — centralized runtime feature detection (singleton).
    /// ตรวจ OS version ครั้งเดียวตอน app start (<see cref="Initialize"/>) แล้ว cache ไว้ใน
    /// <see cref="Current"/> — โค้ดส่วนอื่นต้องถามค่าจากที่นี่เท่านั้น ห้ามเช็ค Environment.OSVersion ซ้ำเอง
    /// <para>ตัวเลข version มาจาก RtlGetVersion (ntdll) เป็นหลัก เพราะไม่โดน app-compat shim หลอก
    /// (สำคัญกับ legacy layer) และ fallback ไป Environment.OSVersion — app.manifest ประกาศ
    /// supportedOS ครบ Vista → Win10/11 แล้ว จึงคืน build จริง (กฎ 06 Fallback Strategy)</para>
    /// </summary>
    public sealed class OSCapabilityService
    {
        /// <summary>Win10 20H1 = build 19041 = รุ่นแรกที่ DWMWA_CAPTION_COLOR/BORDER/TEXT_COLOR ทำงานจริง</summary>
        public const int DwmColoringMinBuild = 19041;

        /// <summary>Win11 = build 22000 ขึ้นไป (ยังรายงาน major/minor เป็น 10.0)</summary>
        public const int Win11MinBuild = 22000;

        private static readonly object Gate = new object();
        private static readonly List<string> LogList = new List<string>();
        private static readonly IList<string> LogView = LogList.AsReadOnly();

        private static OSCapabilityService _current;
        private static bool _initialized;

        /// <summary>
        /// log ของการตรวจ OS — ยิงครั้งเดียวตอน <see cref="Initialize"/> (Phase 2 เอาข้อความนี้
        /// ไปแสดงใน terminal block; App ต่อ handler เขียนลง terminal ที่สั่งเปิดแอปอยู่แล้ว)
        /// </summary>
        public static event Action<string> Logged;

        // ── detected values (immutable หลังสร้าง) ───────────────────────────────
        public Version OsVersion { get; private set; }
        public int BuildNumber { get; private set; }
        public string OsName { get; private set; }
        public string DetectionSource { get; private set; }
        public string StartupMessage { get; private set; }
        public string DetailMessage { get; private set; }

        /// <summary>Windows 6.1 = Windows 7 (รวม 7601 SP1)</summary>
        public bool IsWin7 { get; private set; }

        /// <summary>Windows 10.0 ขึ้นไป (Win10 และ Win11 รายงานเป็น 10.0 เหมือนกัน)</summary>
        public bool IsWin10OrNewer { get; private set; }

        /// <summary>Windows 11 = 10.0.22000 ขึ้นไป</summary>
        public bool IsWin11OrNewer { get; private set; }

        /// <summary>DWMWA_CAPTION_COLOR / BORDER / TEXT_COLOR ใช้ได้ = Win10 20H1 (19041)+ หรือ Win11</summary>
        public bool SupportsDwmColoring { get; private set; }

        /// <summary>gpedit / GP policy infrastructure = Win10 ขึ้นไป (Win7 Home ไม่มีให้ใช้)</summary>
        public bool SupportsGpEditHome { get; private set; }

        /// <summary>Windows Pro/Enterprise/Education/Server (gpedit.msc native). Home = false.</summary>
        public bool IsWindowsProOrHigher { get; private set; }

        /// <summary>Full / Functional / SafeMode (ดูกฎใน <see cref="OsTier"/>)</summary>
        public OsTier Tier { get; private set; }

        /// <summary>"FULL" | "FUNCTIONAL" | "SAFE-MODE"</summary>
        public string TierLabel
        {
            get
            {
                switch (Tier)
                {
                    case OsTier.Full: return "FULL";
                    case OsTier.Functional: return "FUNCTIONAL";
                    default: return "SAFE-MODE";
                }
            }
        }

        /// <summary>log ที่ตรวจได้แล้วทั้งหมด (Phase 2 อ่านย้อนหลังได้แม้ subscribe หลัง Initialize)</summary>
        public static IList<string> StartupLogLines { get { return LogView; } }

        /// <summary>true หลังตรวจ OS ครั้งแรกเสร็จ (ไม่ว่าจะผ่าน Initialize() หรือ Current)</summary>
        public static bool IsInitialized { get { lock (Gate) { return _initialized; } } }

        // ── singleton ───────────────────────────────────────────────────────────
        /// <summary>
        /// เรียกครั้งเดียวจาก App.OnStartup ก่อน MainWindow ถูกสร้าง — ตรวจ OS, cache ผล,
        /// แล้ว log ข้อความ (idempotent: เรียกซ้ำไม่ตรวจ/log ซ้ำ)
        /// </summary>
        public static void Initialize()
        {
            lock (Gate)
            {
                if (_initialized) return;

                _current = Detect();
                _initialized = true;

                LogList.Add(_current.StartupMessage);
                LogList.Add(_current.DetailMessage);
                Raise(_current.StartupMessage);
                Raise(_current.DetailMessage);
            }
        }

        /// <summary>ค่าที่ตรวจได้ (ถ้า Initialize ยังไม่ถูกเรียก จะตรวจให้ทันทีแล้ว log เหมือนกัน)</summary>
        public static OSCapabilityService Current
        {
            get
            {
                Initialize();
                lock (Gate) { return _current; }
            }
        }

        // ── Phase 2 — Win7 Safe-Mode UI: per-feature real-OS gate ──────────────
        /// <summary>
        /// ข้อความ tsundere (กฎ 7.1) แสดงบน toggle ที่ OS จริงไม่รองรับ —
        /// source of truth เดียวกันทั้ง ConverterParameter ใน BackgroundCfgTab.xaml
        /// (อ้างผ่าน x:Static) และ ToolTip ของ WU accordion ที่สร้างใน code-behind
        /// (ไฟล์ code-behind เป็น UTF-16 BE จึงไม่ฝังสตริงไทยลงไปโดยตรง)
        /// </summary>
        public const string UnsupportedFeatureTooltip =
            "ฟีเจอร์นี้ไม่รองรับ OS นี้นะยะ! บะ... บากะ!";

        /// <summary>
        /// Phase 2 — ตรวจว่าฟีเจอร์ที่ประกาศ SupportedOS (tag "win7"/"win10"/"win11"
        /// ตาม RegistryCatalog) ใช้ได้จริงบน OS ที่รันอยู่หรือไม่ (Safe-Mode gate)
        /// <para>real Win11 → ต้องมี tag "win11"; real Win10 → ต้องมี tag "win10";
        /// Win8/8.1 และเก่ากว่า (SafeMode) → ต้องมี tag "win7" เท่านั้น</para>
        /// <para>null/ว่าง = ฟีเจอร์ไม่จำกัด OS → ใช้ได้ทุกเครื่อง (เช่น uac_off)</para>
        /// </summary>
        public bool Supports(string[] supportedOs)
        {
            if (supportedOs == null || supportedOs.Length == 0) return true;
            if (IsWin11OrNewer) return Array.IndexOf(supportedOs, "win11") >= 0;
            if (IsWin10OrNewer) return Array.IndexOf(supportedOs, "win10") >= 0;
            return Array.IndexOf(supportedOs, "win7") >= 0;
        }

        // ── detection ───────────────────────────────────────────────────────────
        private static OSCapabilityService Detect()
        {
            int major, minor, build;
            string source;

            if (TryRtlGetVersion(out major, out minor, out build))
            {
                source = "RtlGetVersion (ntdll)";
            }
            else
            {
                // fallback: manifest ประกาศ supportedOS ครบ → คืน build จริงของ Win7/10/11
                var v = Environment.OSVersion.Version;
                major = v.Major;
                minor = v.Minor;
                build = v.Build;
                source = "Environment.OSVersion (fallback)";
            }

            return new OSCapabilityService(major, minor, build, source);
        }

        private static bool TryRtlGetVersion(out int major, out int minor, out int build)
        {
            major = 0; minor = 0; build = 0;
            try
            {
                var info = new RtlOsVersionInfo();
                info.dwOSVersionInfoSize = Marshal.SizeOf(typeof(RtlOsVersionInfo));
                if (RtlGetVersion(ref info) != 0) return false;                        // STATUS_SUCCESS = 0
                if (info.dwMajorVersion < 5 || info.dwMajorVersion > 20) return false; // garbage guard
                major = info.dwMajorVersion;
                minor = info.dwMinorVersion;
                build = info.dwBuildNumber;
                return true;
            }
            catch
            {
                return false;   // ntdll เรียกไม่ได้ → ให้ fallback ทำงาน
            }
        }

        // ── ctor (private — สร้างผ่าน Initialize/Current เท่านั้น) ───────────────
        private OSCapabilityService(int major, int minor, int build, string source)
        {
            OsVersion = new Version(major, minor, build);
            BuildNumber = build;
            DetectionSource = source;

            IsWin7 = major == 6 && minor == 1;
            IsWin10OrNewer = major > 10 || (major == 10 && minor == 0);
            IsWin11OrNewer = IsWin10OrNewer && build >= Win11MinBuild;
            SupportsDwmColoring = IsWin10OrNewer && build >= DwmColoringMinBuild;
            SupportsGpEditHome = IsWin10OrNewer;
            IsWindowsProOrHigher = DetectIsWindowsProOrHigher();

            if (SupportsDwmColoring) Tier = OsTier.Full;
            else if (IsWin10OrNewer || major > 6 || (major == 6 && minor >= 2)) Tier = OsTier.Functional;
            else Tier = OsTier.SafeMode;   // 6.1 = Win7, 6.0 = Vista, 5.x = XP และเก่ากว่า

            OsName = BuildOsName(major, minor, build);
            StartupMessage = BuildStartupMessage();
            DetailMessage = BuildDetailMessage();
        }

        // ── edition detection (F1: gpedit_home — Pro+ has gpedit.msc natively) ──
        private static bool DetectIsWindowsProOrHigher()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    var edition = key?.GetValue("EditionID")?.ToString() ?? "";
                    if (string.IsNullOrEmpty(edition)) return false;
                    // Windows 10/11 Home reports "Core" — everything else on Win10+
                    // (Professional/Enterprise/Education/Server*) has gpedit.msc natively.
                    // Windows 7 Home editions (HomeBasic/HomePremium/Starter) have no gpedit.
                    var home = new[] { "Core", "CoreCountrySpecific", "CoreSingleLanguage", "CoreN",
                        "HomeBasic", "HomePremium", "Starter", "StarterN", "ProfessionalHome" };
                    foreach (var h in home)
                        if (edition.Equals(h, StringComparison.OrdinalIgnoreCase)) return false;
                    return true;
                }
            }
            catch
            {
                return false; // fail-safe: เปิด toggle ให้ user ลองติดตั้งได้
            }
        }

        // ── messages ────────────────────────────────────────────────────────────
        private static string BuildOsName(int major, int minor, int build)
        {
            if (major == 10 && minor == 0)
            {
                if (build >= Win11MinBuild) return "Windows 11";
                return "Windows 10";
            }
            if (major == 6 && minor == 1) return "Windows 7";
            if (major == 6 && minor == 2) return "Windows 8";
            if (major == 6 && minor == 3) return "Windows 8.1";
            if (major == 6 && minor == 0) return "Windows Vista";
            if (major == 5) return "Windows XP/2003 หรือเก่ากว่า";
            return "Windows " + major + "." + minor + " (ไม่รู้จัก)";
        }

        /// <summary>ข้อความ log สไตล์ tsundere (กฎ 7.1) — บอก version + Tier ของเครื่องที่รันอยู่</summary>
        private string BuildStartupMessage()
        {
            string head = "[OS] ตรวจเครื่องให้แล้วนะ: " + OsName + " (" + OsVersion + ") → Tier=" + TierLabel;

            if (Tier == OsTier.Full)
                return head + " ครบทุกฟีเจอร์ + DWM coloring ใช้ได้ ... ก็ไม่ได้จะชมแกหรอกนะ " +
                              "แค่เครื่องแกมันใหม่พอน่ะ";

            if (Tier == OsTier.Functional)
                return head + " เกือบครบทุกฟีเจอร์ แต่ DWM coloring ไม่มี ... อืม ยังพอรับได้อยู่ " +
                              "ไม่ต้องทำหน้าเศร้า";

            return head + " ธีม fallback + ฟีเจอร์บางตัวถูกปิด ... แก่มากเลยนะแก " +
                          "แต่อย่าห่วง ฉันยังไม่ทิ้งไปไหนหรอก";
        }

        private string BuildDetailMessage()
        {
            return "[OS] detail: " + DetectionSource + " → " + OsVersion +
                   " | Tier=" + TierLabel +
                   " | DWM=" + (SupportsDwmColoring ? "yes" : "no") +
                   " | gpedit=" + (SupportsGpEditHome ? "yes" : "no") +
                   " | flags: IsWin7=" + IsWin7 +
                   " IsWin10+=" + IsWin10OrNewer +
                   " IsWin11+=" + IsWin11OrNewer;
        }

        private static void Raise(string line)
        {
            var handler = Logged;
            if (handler == null) return;
            try { handler(line); }
            catch { /* log ต้องไม่ทำให้แอปล้ม */ }
        }

        // ── native ──────────────────────────────────────────────────────────────
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct RtlOsVersionInfo
        {
            public int dwOSVersionInfoSize;
            public int dwMajorVersion;
            public int dwMinorVersion;
            public int dwBuildNumber;
            public int dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
        }

        [DllImport("ntdll.dll")]
        private static extern int RtlGetVersion(ref RtlOsVersionInfo versionInfo);
    }
}