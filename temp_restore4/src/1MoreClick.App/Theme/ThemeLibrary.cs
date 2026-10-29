using System;
using System.Globalization;

namespace OneMoreClick.Theme
{
    /// <summary>
    /// T1 — Theme palette data library (ข้อมูลล้วน ไม่มี UI logic)
    ///
    /// แหล่งความจริงเดียว (single source of truth) ของสีทั้งหมด:
    /// แก้สีได้ที่ "EDITABLE COLOR TABLE" ด้านล่างเท่านั้น
    /// สีอื่นๆ (BgSurface / Text* / AccentSoft) ถูก derive จากตารางนี้
    /// ด้วยกฎคงที่ที่ระบุไว้ใน GetPalette()
    ///
    /// ไฟล์นี้ห้ามอ้างอิง System.Windows (แยก data ออกจาก UI ตามกฎ 05_strict_testing)
    /// </summary>
    public static class ThemeLibrary
    {
        // ================================================================
        // ===== EDITABLE COLOR TABLE (แก้สีที่นี่ที่เดียว) =====
        // MOOD smooth / neon / earth / ocean — LightBg, DarkBg, Tones[4]
        // ================================================================

        // ================================================================
        // ===== FINAL COLOR TABLE (owner-verified — ห้ามแก้ค่า ห้ามเดา) =====
        // TONES ตรงตาม PM / BASE = swatch ครึ่งซ้าย + วงแหวน ring
        // BG: LightBg ค่าเดิม T1 / DarkBg ทุก mood = #363636
        // TEXT: light theme = ตัวหนังสือเข้ม (DarkBg) / dark theme TextPrimary = #898989
        // ================================================================

        // --- MOOD smooth ---
        private const string SmoothLightBg = "#F7F3EC";
        private const string SmoothBase    = "#F2EBDD";
        private const string SmoothTone0   = "#98D8C8";
        private const string SmoothTone1   = "#FFB5A7";
        private const string SmoothTone2   = "#C9B2FF";
        private const string SmoothTone3   = "#F7DC6F";

        // --- MOOD neon ---
        private const string NeonLightBg   = "#F2F2F5";
        private const string NeonBase      = "#363636";
        private const string NeonTone0     = "#39FF14";
        private const string NeonTone1     = "#00FFFF";
        private const string NeonTone2     = "#FF1493";
        private const string NeonTone3     = "#FF6D00";

        // --- MOOD earth ---
        private const string EarthLightBg  = "#F3EAD9";
        private const string EarthBase     = "#C9C5BD";
        private const string EarthTone0    = "#8B7355";
        private const string EarthTone1    = "#D4A574";
        private const string EarthTone2    = "#F5EBE0";
        private const string EarthTone3    = "#E6B89C";

        // --- MOOD ocean ---
        private const string OceanLightBg  = "#EAF4F4";
        private const string OceanBase     = "#7FA3B8";
        private const string OceanTone0    = "#006080";
        private const string OceanTone1    = "#FF6B6B";
        private const string OceanTone2    = "#F4D4A8";
        private const string OceanTone3    = "#2C3E50";

        // DarkBg ทุก mood = #363636 (owner-verified)
        private const string DarkBgShared  = "#363636";
        // TextPrimary ของ dark theme (owner-verified)
        private const string DarkTextPrimary = "#898989";

        // --- T3e — TEXTMUTED (muted text token — owner values) ---
        // set1 light / smooth = คง muted hex เดิม (LightMode TextSecondaryBrush)
        // set1 dark  / neon  = คง muted hex เดิม (DarkMode  TextSecondaryBrush)
        // earth / ocean = เข้มขึ้นเพื่อให้อ่านง่ายบนพื้น Base ของ 2 mood นี้
        private const string LightMutedText = "#475569";
        private const string DarkMutedText  = "#94A3B8";
        private const string EarthMutedText = "#4E5A64";
        private const string OceanMutedText = "#2E4356";
        // --- LAZ1 — DANGER (danger-zone token — owner values) ---
        // DangerBrush  = สีแดง danger zone (icon/border/RUN button)
        // DangerBgBrush = พื้นปุ่ม LAZARUS PIT ใน sidebar
        private const string LightDanger    = "#C4373C";
        private const string DarkDanger     = "#E06C75";
        private const string LightDangerBg  = "#F6D5D6";
        private const string DarkDangerBg   = "#4A2B2C";


        // ================================================================
        // ===== T3a — SURFACE TOKENS (owner-verified — ห้ามแก้ค่า ห้ามเดา) =====
        // ================================================================

        // --- ON ACCENT — T3a2 HARD-CODED TABLE (no formula — ห้ามคำนวณเอง) ---
        // สีตัวหนังสือ/ไอคอนที่วางบนพื้นสี accent — ต่อ mood ต่อ tone (index 0..3)
        private static readonly string[] SmoothOnAccent =
            { "#0F766E", "#9F1239", "#5B21B6", "#78350F" };
        private static readonly string[] NeonOnAccent   = { "#363636", "#363636", "#FFFFFF", "#363636" };
        private static readonly string[] EarthOnAccent  = { "#FFFFFF", "#363636", "#363636", "#363636" };
        private static readonly string[] OceanOnAccent  = { "#FFFFFF", "#363636", "#363636", "#FFFFFF" };

        // SET1 — on-accent คงที่ = #FFFFFF ทุกตำแหน่ง (expose ผ่าน GetSet1Palette หรือ OnAccent)
        private const string Set1OnAccent = "#FFFFFF";

        // --- SET1 — surface tokens คงที่ (ไม่ผูก mood) light/dark คู่เดียว ---
        private const string Set1LightBgMain = "#E9ECF0";
        private const string Set1LightBgBar  = "#F5F7F9";
        private const string Set1LightBgLog  = "#F8FAFB";
        private const string Set1DarkBgMain  = "#363636";
        private const string Set1DarkBgBar   = "#404040";
        private const string Set1DarkBgLog   = "#2A2A2A";

        // --- SET2 — surface tokens ต่อ mood (BgMain = mood Base) ---
        private const string SmoothBgBar = "#F8F2E6";
        private const string SmoothBgLog = "#FAF7F0";
        private const string NeonBgBar   = "#454545";
        private const string NeonBgLog   = "#2E2E2E";
        private const string EarthBgBar  = "#D6D3CC";
        private const string EarthBgLog  = "#EFEAE2";
        private const string OceanBgBar  = "#8FB0C2";
        private const string OceanBgLog  = "#EAF2F6";

        // ================================================================
        // ===== END EDITABLE COLOR TABLE =====
        // ================================================================

        /// <summary>ชื่อ mood ที่รองรับทั้งหมด</summary>
        public static readonly string[] Moods = { "smooth", "neon", "earth", "ocean" };

        private sealed class MoodPalette
        {
            public readonly string LightBg;
            public readonly string DarkBg;
            public readonly string Base;
            public readonly string[] Tones;
            public readonly string BgBar;   // SET2 surface (owner-verified)
            public readonly string BgLog;   // SET2 surface (owner-verified)

            public MoodPalette(string lightBg, string darkBg, string baseColor,
                               string[] tones, string bgBar, string bgLog)
            {
                LightBg = lightBg;
                DarkBg = darkBg;
                Base = baseColor;
                Tones = tones;
                BgBar = bgBar;
                BgLog = bgLog;
            }
        }

        private static readonly MoodPalette Smooth = new MoodPalette(
            SmoothLightBg, DarkBgShared,
            SmoothBase,
            new[] { SmoothTone0, SmoothTone1, SmoothTone2, SmoothTone3 },
            SmoothBgBar, SmoothBgLog);

        private static readonly MoodPalette Neon = new MoodPalette(
            NeonLightBg, DarkBgShared,
            NeonBase,
            new[] { NeonTone0, NeonTone1, NeonTone2, NeonTone3 },
            NeonBgBar, NeonBgLog);

        private static readonly MoodPalette Earth = new MoodPalette(
            EarthLightBg, DarkBgShared,
            EarthBase,
            new[] { EarthTone0, EarthTone1, EarthTone2, EarthTone3 },
            EarthBgBar, EarthBgLog);

        private static readonly MoodPalette Ocean = new MoodPalette(
            OceanLightBg, DarkBgShared,
            OceanBase,
            new[] { OceanTone0, OceanTone1, OceanTone2, OceanTone3 },
            OceanBgBar, OceanBgLog);

        /// <summary>
        /// ผลลัพธ์ palette หนึ่งชุด — ทุกค่าเป็น hex string แบบ #RRGGBB
        /// </summary>
        public sealed class Palette
        {
            public string BgMain { get; internal set; }
            public string BgBar { get; internal set; }      // T3a SET2 surface
            public string BgLog { get; internal set; }      // T3a SET2 surface
            public string BgSurface { get; internal set; }
            public string TextPrimary { get; internal set; }
            public string TextSecondary { get; internal set; }
            public string TextMuted { get; internal set; }   // T3e — muted text token (per mood)
            public string Accent { get; internal set; }
            public string AccentSoft { get; internal set; }
            public string OnAccent { get; internal set; }   // T3a per-tone on-accent text
            public string Base { get; internal set; }
            public string Danger { get; internal set; }     // LAZ1 — danger-zone token
            public string DangerBg { get; internal set; }   // LAZ1 — danger-zone surface token
        }

        /// <summary>
        /// ผลลัพธ์ SET1 surface palette — คงที่ ไม่ผูก mood (T3a)
        /// BgMain / BgBar / BgLog / TextPrimary เป็น hex string แบบ #RRGGBB
        /// </summary>
        public sealed class Set1Palette
        {
            public string BgMain { get; internal set; }
            public string BgBar { get; internal set; }
            public string BgLog { get; internal set; }
            public string TextPrimary { get; internal set; }
            public string TextMuted { get; internal set; }   // T3e — muted text token (set1 light/dark)
            public string OnAccent { get; internal set; }  // T3a2: SET1 on-accent = #FFFFFF คงที่
            public string Danger { get; internal set; }      // LAZ1 — danger-zone token
            public string DangerBg { get; internal set; }    // LAZ1 — danger-zone surface token
        }

        /// <summary>
        /// ดึง palette ตาม mood + tone + mode (FINAL table + T3a surface tokens)
        ///
        /// กฎการ derive (คงที่ทั้งหมด — Mix() ผสมสี 2 สีตามน้ำหนัก):
        ///
        /// [ทั้งสอง mode — SET2 surfaces]
        ///   BgMain        = mood Base (T3a: SET2 กำหนด BgMain = Base)
        ///   BgBar         = SET2 BgBar ต่อ mood
        ///   BgLog         = SET2 BgLog ต่อ mood
        ///   Accent        = Tones[toneIndex]
        ///   OnAccent      = ค่า on-accent ต่อ tone จากตาราง hard-coded (T3a2 — no formula)
        ///   Base          = mood Base (swatch ครึ่งซ้าย + ring)
        ///
        /// [Light mode]
        ///   BgSurface     = Mix(LightBg, #FFFFFF, 0.50)
        ///   TextPrimary   = DarkBg (#363636 — ตัวหนังสือเข้ม)
        ///   TextSecondary = Mix(DarkBg, LightBg, 0.50)
        ///   AccentSoft    = Mix(tone, LightBg, 0.50)
        ///
        /// [Dark mode]
        ///   BgSurface     = Mix(DarkBg, #FFFFFF, 0.88)
        ///   TextPrimary   = #898989 (owner-verified)
        ///   TextSecondary = Mix(#898989, DarkBg, 0.50)
        ///   AccentSoft    = Mix(tone, DarkBg, 0.65)
        ///
        /// Fallback: mood ไม่รู้จัก -> smooth, toneIndex เกินช่วง -> clamp 0..3
        /// </summary>
        public static Palette GetPalette(string mood, int toneIndex, bool isDark)
        {
            MoodPalette m = ResolveMood(mood);
            string tone = m.Tones[ClampTone(toneIndex)];

            string bgSurface, textPrimary, textSecondary, accentSoft;

            // T3e — muted text token per mood (SET2 RULE: mood defines its own luminance)
            string textMuted;
            switch ((mood ?? "").Trim().ToLowerInvariant())
            {
                case "neon":  textMuted = DarkMutedText;  break;
                case "earth": textMuted = EarthMutedText; break;
                case "ocean": textMuted = OceanMutedText; break;
                default:      textMuted = LightMutedText; break; // smooth (fallback)
            }

            // LAZ1 — danger tokens (light/dark pair — independent of accent/mood)
            string danger     = isDark ? DarkDanger    : LightDanger;
            string dangerBg   = isDark ? DarkDangerBg  : LightDangerBg;

            if (isDark)
            {
                bgSurface = Mix(m.DarkBg, "#FFFFFF", 0.88); // DarkBg 88% + ขาว 12%
                textPrimary = DarkTextPrimary;
                textSecondary = Mix(DarkTextPrimary, m.DarkBg, 0.50);
                accentSoft = Mix(tone, m.DarkBg, 0.65);
            }
            else
            {
                bgSurface = Mix(m.LightBg, "#FFFFFF", 0.50);
                textPrimary = m.DarkBg;
                textSecondary = Mix(m.DarkBg, m.LightBg, 0.50);
                accentSoft = Mix(tone, m.LightBg, 0.50);
            }

            return new Palette
            {
                BgMain = m.Base,          // T3a SET2: BgMain = Base
                BgBar = m.BgBar,          // T3a SET2 per-mood
                BgLog = m.BgLog,          // T3a SET2 per-mood
                BgSurface = bgSurface,
                TextPrimary = textPrimary,
                TextSecondary = textSecondary,
                TextMuted = textMuted,        // T3e per-mood muted text
                Accent = tone,
                AccentSoft = accentSoft,
                OnAccent = GetOnAccent(mood, toneIndex), // T3a per-tone
                Base = m.Base,
                Danger = danger,       // LAZ1
                DangerBg = dangerBg    // LAZ1
            };
        }

        /// <summary>
        /// T3a — SET1 surface palette (คงที่ ไม่ผูก mood):
        /// light: BgMain #E9ECF0 / BgBar #F5F7F9 / BgLog #F8FAFB / TextPrimary = ตัวหนังสือเข้มเดิม (#363636)
        /// dark:  BgMain #363636 / BgBar #404040 / BgLog #2A2A2A / TextPrimary = #898989
        /// T3a2: OnAccent = #FFFFFF (คงที่ทุกตำแหน่ง — hard-coded)
        /// </summary>
        public static Set1Palette GetSet1Palette(bool isDark)
        {
            return isDark
                ? new Set1Palette
                {
                    BgMain = Set1DarkBgMain,
                    BgBar = Set1DarkBgBar,
                    BgLog = Set1DarkBgLog,
                    TextPrimary = DarkTextPrimary,
                    TextMuted = DarkMutedText,   // T3e set1 dark — keep current dark muted hex
                    OnAccent = Set1OnAccent,
                    Danger = DarkDanger,         // LAZ1 set1 dark
                    DangerBg = DarkDangerBg      // LAZ1 set1 dark
                }
                : new Set1Palette
                {
                    BgMain = Set1LightBgMain,
                    BgBar = Set1LightBgBar,
                    BgLog = Set1LightBgLog,
                    TextPrimary = DarkBgShared,
                    TextMuted = LightMutedText,  // T3e set1 light — keep current light muted hex
                    OnAccent = Set1OnAccent,
                    Danger = LightDanger,        // LAZ1 set1 light
                    DangerBg = LightDangerBg     // LAZ1 set1 light
                };
        }

        /// <summary>ตรวจว่า mood ใช้ได้หรือไม่ (case-insensitive)</summary>
        public static bool IsValidMood(string mood)
        {
            return ResolveMood(mood) != null;
        }

        // ----------------------------------------------------------------
        // Internal helpers
        // ----------------------------------------------------------------

        private static MoodPalette ResolveMood(string mood)
        {
            switch ((mood ?? "").Trim().ToLowerInvariant())
            {
                case "smooth": return Smooth;
                case "neon":   return Neon;
                case "earth":  return Earth;
                case "ocean":  return Ocean;
                default:       return Smooth; // fallback (กฎ 06)
            }
        }

        private static int ClampTone(int toneIndex)
        {
            if (toneIndex < 0) return 0;
            if (toneIndex > 3) return 3;
            return toneIndex;
        }

        /// <summary>
        /// T3a2 — สี OnAccent ต่อ tone จากตาราง hard-coded (no formula)
        /// smooth: #0F766E #9F1239 #5B21B6 #78350F
        /// neon:   #363636 #363636 #FFFFFF #363636
        /// earth:  #FFFFFF #363636 #363636 #363636
        /// ocean:  #FFFFFF #363636 #363636 #FFFFFF
        /// </summary>
        private static string GetOnAccent(string mood, int toneIndex)
        {
            int t = ClampTone(toneIndex);
            switch ((mood ?? "").Trim().ToLowerInvariant())
            {
                case "neon":   return NeonOnAccent[t];
                case "earth":  return EarthOnAccent[t];
                case "ocean":  return OceanOnAccent[t];
                case "smooth": return SmoothOnAccent[t];
                default:       return SmoothOnAccent[t]; // fallback (กฎ 06)
            }
        }

        /// <summary>
        /// ผสมสี hex 2 ตัว: weightA = สัดส่วนของ a (0.0..1.0), ที่เหลือเป็น b
        /// คืนค่า #RRGGBB เสมอ
        /// </summary>
        private static string Mix(string hexA, string hexB, double weightA)
        {
            int a = ParseHex(hexA);
            int b = ParseHex(hexB);

            double wa = weightA < 0.0 ? 0.0 : (weightA > 1.0 ? 1.0 : weightA);
            double wb = 1.0 - wa;

            int r = (int)Math.Round(((a >> 16) & 0xFF) * wa + ((b >> 16) & 0xFF) * wb);
            int g = (int)Math.Round(((a >> 8) & 0xFF) * wa + ((b >> 8) & 0xFF) * wb);
            int bl = (int)Math.Round((a & 0xFF) * wa + (b & 0xFF) * wb);

            return string.Format(CultureInfo.InvariantCulture,
                "#{0:X2}{1:X2}{2:X2}", r, g, bl);
        }

        private static int ParseHex(string hex)
        {
            string s = (hex ?? "").TrimStart('#');
            if (s.Length != 6) return 0;
            return int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

    }
}
