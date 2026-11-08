using System;
using System.Collections.Generic;

namespace OneMoreClick.Core
{
    // ============================================================================
    // Phase 3 - Win7RegistryAdapter (Legacy Registry Fallback Layer)
    // ============================================================================
    // หน้าที่: เป็น "ล่ามพาธรีจิสทรี" ให้ Windows 7 เท่านั้น - ไม่เขียนรีจิสทรีเอง
    // ไม่แตะ UI, ไม่แตะ OSCapabilityService (Phase 1), ไม่แตะ visual gating (Phase 2).
    //
    // วิธีใช้ (ใน BackgroundCfgTab เท่านั้น):
    //   1) ถาม OSCapabilityService.Current.IsWin7 ก่อนเสมอ - ถ้าไม่ใช่ Win7
    //      ห้ามเรียก adapter นี้เลย ให้ใช้ path เดิม (Win10/11) เหมือนเดิม 100%
    //   2) ถ้าเป็น Win7: เรียก TryGetWin7Equivalent(featureKey, out win7Path, out win7Value)
    //      - คืน true  = มีทางเขียนบน Win7 -> ให้ใช้ win7Path/win7Value แทนค่าเดิม
    //      - คืน false = ไม่มีทางบน Win7 -> toggle นั้นต้องถูก disable โดย Phase 2
    //        อยู่แล้ว ห้ามเขียนรีจิสทรีเด็ดขาด ให้ log แล้ว return ทันที
    //
    // หมายเหตุเรื่องภาษาในไฟล์นี้: คอมเมนต์ใช้ภาษาไทยล้วนแบบไม่มีสระบนล่าง
    // ผสมโทน tsundere ตามกฎ 7.1 (ไฟล์นี้เป็น UTF-8 no BOM จะได้ไม่พังแบบ
    // BackgroundCfgTab.xaml.cs ที่เป็น UTF-16 LE - อ่านด้วย read_files แล้วเพี้ยน)
    // ============================================================================

    /// <summary>
    /// ตาราง map พาธรีจิสทรีจาก Win10/11 ไปเป็นพาธที่ใช้ได้บน Windows 7.
    /// เป็น pure mapping - ไม่มีผลข้างเคียง ไม่แตะรีจิสทรี ไม่ถาม OS เอง
    /// คนเรียกต้องเช็ค IsWin7 จาก OSCapabilityService.Current มาก่อนแล้ว
    /// </summary>
    public static class Win7RegistryAdapter
    {
        // -- คีย์ UAC: เหมือนกันทุก Windows ตั้งแต่ Vista ถึง Win11 --
        // ไม่ต้องแปลงอะไรเลย แค่ยืนยันว่า path เดิมใช้ได้บน Win7
        private const string UacKeyPath =
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";

        private const string UacValueName = "EnableLUA";

        // -- System Restore (sys_protect): Windows 7 uses the same DisableSR key
        // Win10/11 = HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore\DisableSR
        // Win7     = Same key path, but per-drive control via Enable/Disable-ComputerRestore cmdlet
        // Value: 0 = ON (factory), 1 = OFF (global disable)
        private const string SysProtectWin7KeyPath =
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";

        private const string SysProtectWin7ValueName = "DisableSR";

        // -- กลุ่ม Windows Update บน Win7: ใช้ Auto Update เก่า --
        // Win10/11 ใช้ Policies\...\WindowsUpdate\AU (NoAutoUpdate)
        // Win7 ใช้ Auto Update ตรงๆ (AUOptions = ว่าจะอัปเดตแบบไหน)
        private const string WuOsWin7KeyPath =
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update";

        private const string WuOsWin7ValueName = "AUOptions";

        /// <summary>
        /// หาพาธ Win7 ที่ใช้แทน featureKey ได้ ถ้ามี
        /// </summary>
        /// <param name="featureKey">รหัส toggle เช่น uac_off, wu_os, actctr_off</param>
        /// <param name="win7Path">พาธรีจิสทรีที่ใช้บน Win7 (relative ไม่รวม hive)</param>
        /// <param name="win7ValueName">ชื่อ value บน Win7</param>
        /// <returns>
        /// true = มีทางเขียนบน Win7 ให้ใช้ค่าที่คืนมาแทน,
        /// false = ไม่มีทางบน Win7 (toggle ควรถูกปิดโดย Phase 2 แล้ว)
        /// </returns>
        public static bool TryGetWin7Equivalent(
            string featureKey,
            out string win7Path,
            out string win7ValueName)
        {
            win7Path = null;
            win7ValueName = null;

            // กันค่าว่างมาก่อนเลย จะได้ไม่ต้องไปเทียบ string เปล่าๆ ให้เสียเวลา
            // ใครส่ง null/ว่างมา ก็คือไม่มีทางบน Win7 นั่นแหละ กลับไปเลยนะ
            if (string.IsNullOrEmpty(featureKey))
                return false;

            // --- uac_off: UAC ปิดเปิดด้วย EnableLUA เหมือนกันหมด ---
            // ตั้งแต่ Vista ยัน Win11 ก็คีย์นี้แหละ ไม่ต้องแปลงสักตัว
            // แค่บอกว่าใช้ของเดิมได้เลย ไม่ต้องกลัวนะ
            if (string.Equals(featureKey, "uac_off", StringComparison.OrdinalIgnoreCase))
            {
                win7Path = UacKeyPath;
                win7ValueName = UacValueName;
                return true;
            }

            // --- wu_os: สวิตช์ OS Update มีทั้งสองฝั่งแต่คนละคีย์กัน ---
            // Win10/11 = NoAutoUpdate (0 = เปิดอัปเดต, 1 = ปิด)
            // Win7     = AUOptions   (2 = แจ้งก่อนโหลด, 4 = อัตโนมัติ)
            // ค่าเลขไม่ตรงกันนะ คนเรียกต้องแปลงค่าเอง ห้ามเอาค่าเดิมไปเขียนดื้อๆ
            if (string.Equals(featureKey, "wu_os", StringComparison.OrdinalIgnoreCase))
            {
                win7Path = WuOsWin7KeyPath;
                win7ValueName = WuOsWin7ValueName;
                return true;
            }

            // --- actctr_off: Action Center — Win7 ใช้ wscsvc service control แทน registry ---
            // Owner directive: ไม่เขียน Checks registry แล้ว ใช้ sc config + net start/stop wscsvc แทน
            // Win7RegistryAdapter.HasWin7Support("actctr_off") ยังคงคืน true ตาม spec
            // แต่ไม่ได้ใช้ค่าที่คืนมาในการเขียน registry อีกต่อไป (ใช้ wscsvc service path แทน)
            if (string.Equals(featureKey, "actctr_off", StringComparison.OrdinalIgnoreCase))
            {
                win7Path = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Action Center\Checks";
                win7ValueName = "CheckFiles";
                return true;
            }

            // --- sys_protect: System Restore Protection ---
            // Win7: System Restore uses DisableSR (same key as Win10/11) but per-drive
            // control is via Enable-ComputerRestore / Disable-ComputerRestore cmdlets.
            // HasWin7Support = true so the button stays enabled (not grayed out).
            // Caller on Win7 should use cmdlet route, not registry write.
            if (string.Equals(featureKey, "sys_protect", StringComparison.OrdinalIgnoreCase))
            {
                // Return the registry path for reference only.
                // On Win7, the actual write route is cmdlet-based (per-drive).
                win7Path = SysProtectWin7KeyPath;
                win7ValueName = SysProtectWin7ValueName;
                return true;
            }

            // นอกนั้นยังไม่มี mapping - ตอบว่าไม่มีไว้ก่อน ปลอดภัยสุด
            // อยากรองรับตัวไหนเพิ่ม ค่อยมาเติม mapping พร้อมเทสต์บน Win7 จริงนะ
            // อย่าเดา path เองเด็ดขาด (กฎ 06 ห้ามคาดเดาผลลัพธ์)
            return false;
        }

        /// <summary>
        /// เช็คว่า featureKey นี้มีทางเขียนบน Win7 หรือไม่ (ไม่ต้องสน out ค่า)
        /// ใช้ตอนอยากถามเฉยๆ ว่าปุ่มนี้รอดบน Win7 ไหม
        /// </summary>
        public static bool HasWin7Support(string featureKey)
        {
            return TryGetWin7Equivalent(featureKey, out _, out _);
        }
    }
}
