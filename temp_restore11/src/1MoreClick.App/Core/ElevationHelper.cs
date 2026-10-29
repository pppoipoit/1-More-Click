using System.Security.Principal;

namespace OneMoreClick.Core
{
    public static class ElevationHelper
    {
        /// <summary>
        /// เช็คว่าแอปกำลังรันแบบ Administrator อยู่หรือไม่
        /// ปกติแล้วควรเป็น true เสมอเพราะ app.manifest บังคับ
        /// requireAdministrator ไว้แล้ว (Windows เด้ง UAC ก่อนแอปรันด้วยซ้ำ)
        /// ใช้เป็น defensive fallback check เผื่อ edge case เท่านั้น
        /// </summary>
        public static bool IsAdmin()
        {
            using var id = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(id);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
    }
}
