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
        private const string NeonTone3     = "#9D00FF";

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

            public MoodPalette(string lightBg, string darkBg, string baseColor, string[] tones)
            {
                LightBg = lightBg;
                DarkBg = darkBg;
                Base = baseColor;
                Tones = tones;
            }
        }

        private static readonly MoodPalette Smooth = new MoodPalette(
            SmoothLightBg, DarkBgShared,
            SmoothBase,
            new[] { SmoothTone0, SmoothTone1, SmoothTone2, SmoothTone3 });

        private static readonly MoodPalette Neon = new MoodPalette(
            NeonLightBg, DarkBgShared,
            NeonBase,
            new[] { NeonTone0, NeonTone1, NeonTone2, NeonTone3 });

        private static readonly MoodPalette Earth = new MoodPalette(
            EarthLightBg, DarkBgShared,
            EarthBase,
            new[] { EarthTone0, EarthTone1, EarthTone2, EarthTone3 });

        private static readonly MoodPalette Ocean = new MoodPalette(
            OceanLightBg, DarkBgShared,
            OceanBase,
            new[] { OceanTone0, OceanTone1, OceanTone2, OceanTone3 });

        /// <summary>
        /// ผลลัพธ์ palette หนึ่งชุด — ทุกค่าเป็น hex string แบบ #RRGGBB
        /// </summary>
        public sealed class Palette
        {
            public string BgMain { get; internal set; }
            public string BgSurface { get; internal set; }
            public string TextPrimary { get; internal set; }
            public string TextSecondary { get; internal set; }
            public string Accent { get; internal set; }
            public string AccentSoft { get; internal set; }
            public string Base { get; internal set; }
        }

        /// <summary>
        /// ดึง palette ตาม mood + tone + mode (FINAL table)
        ///
        /// กฎการ derive (คงที่ทั้งหมด — Mix() ผสมสี 2 สีตามน้ำหนัก):
        ///
        /// [Light mode]
        ///   BgMain        = LightBg
        ///   BgSurface     = Mix(LightBg, #FFFFFF, 0.50)
        ///   TextPrimary   = DarkBg (#363636 — ตัวหนังสือเข้ม)
        ///   TextSecondary = Mix(DarkBg, LightBg, 0.50)
        ///   Accent        = Tones[toneIndex]
        ///   AccentSoft    = Mix(tone, LightBg, 0.50)
        ///   Base          = mood Base (swatch ครึ่งซ้าย + ring)
        ///
        /// [Dark mode]
        ///   BgMain        = DarkBg (#363636 ทุก mood)
        ///   BgSurface     = Mix(DarkBg, #FFFFFF, 0.88)
        ///   TextPrimary   = #898989 (owner-verified)
        ///   TextSecondary = Mix(#898989, DarkBg, 0.50)
        ///   Accent        = Tones[toneIndex]
        ///   AccentSoft    = Mix(tone, DarkBg, 0.65)
        ///   Base          = mood Base
        ///
        /// Fallback: mood ไม่รู้จัก -> smooth, toneIndex เกินช่วง -> clamp 0..3
        /// </summary>
        public static Palette GetPalette(string mood, int toneIndex, bool isDark)
        {
            MoodPalette m = ResolveMood(mood);
            string tone = m.Tones[ClampTone(toneIndex)];

            string bgMain, bgSurface, textPrimary, textSecondary, accentSoft;

            if (isDark)
            {
                bgMain = m.DarkBg;
                bgSurface = Mix(m.DarkBg, "#FFFFFF", 0.88); // DarkBg 88% + ขาว 12%
                textPrimary = DarkTextPrimary;
                textSecondary = Mix(DarkTextPrimary, m.DarkBg, 0.50);
                accentSoft = Mix(tone, m.DarkBg, 0.65);
            }
            else
            {
                bgMain = m.LightBg;
                bgSurface = Mix(m.LightBg, "#FFFFFF", 0.50);
                textPrimary = m.DarkBg;
                textSecondary = Mix(m.DarkBg, m.LightBg, 0.50);
                accentSoft = Mix(tone, m.LightBg, 0.50);
            }

            return new Palette
            {
                BgMain = bgMain,
                BgSurface = bgSurface,
                TextPrimary = textPrimary,
                TextSecondary = textSecondary,
                Accent = tone,
                AccentSoft = accentSoft,
                Base = m.Base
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
