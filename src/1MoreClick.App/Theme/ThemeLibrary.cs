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

        // --- MOOD smooth ---
        private const string SmoothLightBg = "#F7F3EC";
        private const string SmoothDarkBg  = "#2B2B33";
        private const string SmoothTone0   = "#A8D5BA";
        private const string SmoothTone1   = "#E6A4A4";
        private const string SmoothTone2   = "#C3AED6";
        private const string SmoothTone3   = "#EFD58E";

        // --- MOOD neon ---
        private const string NeonLightBg   = "#F2F2F5";
        private const string NeonDarkBg    = "#0D0F1A";
        private const string NeonTone0     = "#39FF14";
        private const string NeonTone1     = "#00E5FF";
        private const string NeonTone2     = "#FF4FD8";
        private const string NeonTone3     = "#B026FF";

        // --- MOOD earth ---
        private const string EarthLightBg  = "#F3EAD9";
        private const string EarthDarkBg   = "#2E2419";
        private const string EarthTone0    = "#6B4A2F";
        private const string EarthTone1    = "#B08968";
        private const string EarthTone2    = "#F2E8CF";
        private const string EarthTone3    = "#E07A2F";

        // --- MOOD ocean ---
        private const string OceanLightBg  = "#EAF4F4";
        private const string OceanDarkBg   = "#0E2A33";
        private const string OceanTone0    = "#2E8B74";
        private const string OceanTone1    = "#F4A261";
        private const string OceanTone2    = "#FFF3E0";
        private const string OceanTone3    = "#1D5C8F";

        // ================================================================
        // ===== END EDITABLE COLOR TABLE =====
        // ================================================================

        /// <summary>ชื่อ mood ที่รองรับทั้งหมด</summary>
        public static readonly string[] Moods = { "smooth", "neon", "earth", "ocean" };

        private sealed class MoodPalette
        {
            public readonly string LightBg;
            public readonly string DarkBg;
            public readonly string[] Tones;

            public MoodPalette(string lightBg, string darkBg, string[] tones)
            {
                LightBg = lightBg;
                DarkBg = darkBg;
                Tones = tones;
            }
        }

        private static readonly MoodPalette Smooth = new MoodPalette(
            SmoothLightBg, SmoothDarkBg,
            new[] { SmoothTone0, SmoothTone1, SmoothTone2, SmoothTone3 });

        private static readonly MoodPalette Neon = new MoodPalette(
            NeonLightBg, NeonDarkBg,
            new[] { NeonTone0, NeonTone1, NeonTone2, NeonTone3 });

        private static readonly MoodPalette Earth = new MoodPalette(
            EarthLightBg, EarthDarkBg,
            new[] { EarthTone0, EarthTone1, EarthTone2, EarthTone3 });

        private static readonly MoodPalette Ocean = new MoodPalette(
            OceanLightBg, OceanDarkBg,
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
        }

        /// <summary>
        /// ดึง palette ตาม mood + tone + mode
        ///
        /// กฎการ derive (คงที่ทั้งหมด — Mix() ผสมสี 2 สีตามน้ำหนัก):
        ///
        /// [Light mode]
        ///   BgMain        = LightBg
        ///   BgSurface     = Mix(LightBg, #FFFFFF, 0.50)   (พื้นรองสว่างขึ้นครึ่งสเต็ป)
        ///   TextPrimary   = DarkBg                        (ตัวหนังสือเข้มสุด = สีพื้นมืดของ mood)
        ///   TextSecondary = Mix(DarkBg, LightBg, 0.50)    (ตัวหนังสือรอง = จางลง)
        ///   Accent        = tone
        ///   AccentSoft    = Mix(tone, LightBg, 0.50)      (accent ฉายบนพื้นสว่าง)
        ///
        /// [Dark mode]
        ///   BgMain        = DarkBg
        ///   BgSurface     = Mix(DarkBg, #FFFFFF, 0.88)    (DarkBg 88% + ขาว 12% = สว่างขึ้นเล็กน้อย)
        ///   TextPrimary   = LightBg
        ///   TextSecondary = Mix(LightBg, DarkBg, 0.50)
        ///   Accent        = tone
        ///   AccentSoft    = Mix(tone, DarkBg, 0.65)       (accent ฉายบนพื้นมืด)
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
                textPrimary = m.LightBg;
                textSecondary = Mix(m.LightBg, m.DarkBg, 0.50);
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
                AccentSoft = accentSoft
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
