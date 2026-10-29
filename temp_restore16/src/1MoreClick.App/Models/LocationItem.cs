using System.ComponentModel;

namespace OneMoreClick.Models
{
    public class LocationItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string Name        { get; set; }
        public string IconChar    { get; set; }
        public string Path        { get; set; }
        public string Description { get; set; }
        public string Command     { get; set; }   // "folder", "notepad", "bitlocker" or null

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
        }

        public static LocationItem[] All() => new[]
        {
            new LocationItem { Name="System Hosts",        IconChar="📂",
                Path=@"C:\Windows\System32\drivers\etc\",
                Command="folder",
                Description="ไฟล์ redirect domain อยู่ที่นี่... ใช้ให้ถูกนะเจ้านาย อย่าแบน Google ล่ะ ฉันไม่รับผิดชอบนะ" },
            new LocationItem { Name="Hosts File",          IconChar="📝",
                Path=@"C:\Windows\System32\drivers\etc\hosts",
                Command="notepad",
                Description="แก้ไข hosts โดยตรงใน Notepad — รintendent เท่านั้น อย่าแปลงเป็นไฟล์ññ" },
            new LocationItem { Name="Device Encryption",   IconChar="🔐",
                Path="Export BitLocker 48-digit Recovery Key",
                Command="bitlocker",
                Description="Export BitLocker 48-digit Recovery Key เป็นไฟล์ text... ต้องรันเป็น Administrator นะ" },
            new LocationItem { Name="Roaming AppData",     IconChar="📁",
                Path="%appdata%",
                Description="config ของแอปต่างๆ อยู่ที่นี่ ลบผิดแอปพัง อย่ามาร้องขอความช่วยเหลือนะ ฉันเตือนแล้ว" },
            new LocationItem { Name="Local AppData",       IconChar="📦",
                Path="%localappdata%",
                Description="แคชและ log ของแอปอยู่ที่นี่ ลบแคชได้ แต่ระวังหน่อย... ฉันแค่เตือน ไม่ได้อยากเตือนนะ" },
            new LocationItem { Name="Temporary Cache",     IconChar="🗑️",
                Path="%temp%",
                Description="ไฟล์ชั่วคราวทั้งนั้น ลบทิ้งได้เลย 100%... ฉันช่วยเพราะจำเป็น ไม่ได้อยากเคลียร์ให้นะ" },
            new LocationItem { Name="ProgramData",         IconChar="🗄️",
                Path=@"C:\ProgramData",
                Description="ข้อมูลโปรแกรมสำหรับทุก user อยู่ที่นี่ อย่าลบสุ่มๆ นะ... บอกให้เพราะห่วงเครื่อง ไม่ใช่เจ้านาย" },
            new LocationItem { Name="User Startup Folder", IconChar="▶️",
                Path="shell:startup",
                Description="เปิดเครื่องช้า? มาดูที่นี่ก่อน อาจมีตัวแปลกปลอม... ฉันแค่เตือน อย่าคิดว่าฉันห่วงนะ" },
            new LocationItem { Name="SendTo Menu",         IconChar="↗️",
                Path="shell:sendto",
                Description="เมนูคลิกขวา Send To มาจากที่นี่ เพิ่ม shortcut เองได้เลย ง่ายมาก ฉันบอกเพราะจำเป็น" },
            new LocationItem { Name="Windows Fonts",       IconChar="🔤",
                Path=@"C:\Windows\Fonts",
                Description="Font ทั้งหมดอยู่ที่นี่ copy ไฟล์มาวางได้เลย... ฉันไม่ได้ช่วยเพราะอยากช่วยนะ 🖋️" },
        };

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}