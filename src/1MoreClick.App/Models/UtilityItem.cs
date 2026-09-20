using System.ComponentModel;

namespace OneMoreClick.Models
{
    public class UtilityItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string Name        { get; set; }
        public string IconChar    { get; set; }
        public string Command     { get; set; }
        public string Description { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
        }

        public static UtilityItem[] All() => new[]
        {
            new UtilityItem { Name="Registry Edit",       IconChar="🗂️", Command="regedit.exe",
                Description="ไม่ใช่ว่าฉันอยากช่วยหรอกนะ... แต่ถ้าจะแก้ Registry ก็ใช้ตัวนี้ซะ แก้ผิดอย่ามาโทษฉัน 💢" },
            new UtilityItem { Name="DirectX Diagnostic",  IconChar="📺", Command="dxdiag.exe",
                Description="บอกแล้วว่าจอมีปัญหาเพราะ driver ลอง dxdiag ดูก่อนได้ไหม ฉันช่วยเพราะจำเป็นนะ" },
            new UtilityItem { Name="System Config",       IconChar="🎛️", Command="msconfig.exe",
                Description="จัดการ boot service เองได้แล้ว... ฉันบอกให้เพราะไม่อยากให้เสียเวลา ไม่ใช่เพราะอยากสอน" },
            new UtilityItem { Name="Windows Version",     IconChar="🪟", Command="winver.exe",
                Description="อยากรู้ build number ก็ดูเองสิ ฉันแค่เปิดทางให้ ไม่ได้อยากบอกด้วยนะ!" },
            new UtilityItem { Name="System Services",     IconChar="⚙️", Command="services.msc",
                Description="service ไหนรบกวน stop มันซะ ฉันไม่ได้อยู่บริการ 24 ชม. หรอกนะ" },
            new UtilityItem { Name="Group Policy",        IconChar="🛡️", Command="gpedit.msc",
                Description="นโยบายระบบขั้นสูง... แตะระวังๆ ด้วย ฉันแค่ห่วงเครื่อง ไม่ใช่ห่วงเจ้านายนะ!" },
            new UtilityItem { Name="Task Manager",        IconChar="📊", Command="taskmgr.exe",
                Description="process ไหนกิน RAM? เปิดดูซะ! จะรอให้เครื่องแฮงค์ก่อนเหรอ ฉันบอกเพราะจำเป็น" },
            new UtilityItem { Name="Disk Management",     IconChar="💾", Command="diskmgmt.msc",
                Description="แบ่ง partition ฟอร์แมต Drive ทำเองได้ ฉันแค่เปิดทางให้ ไม่ได้อยากช่วยมากขนาดนั้น" },
            new UtilityItem { Name="System Properties",   IconChar="🖥️", Command="sysdm.cpl",
                Description="Environment Variables อยู่ที่นี่ด้วยนะ... บอกให้เพราะต้องบอก ไม่ใช่เพราะอยากบอก" },
            new UtilityItem { Name="Device Manager",      IconChar="🔌", Command="devmgmt.msc",
                Description="driver เจ๊ง update ได้เองนะ อย่ามาให้ฉันจัดการทุกอย่าง... ฉันแค่บอกที่ให้เท่านั้น" },
            new UtilityItem { Name="Resource Monitor",    IconChar="📈", Command="resmon.exe",
                Description="ลงลึกกว่า Task Manager เยอะ CPU/RAM/Network/Disk ดูได้หมด ใช้มันซะ ไม่ต้องมาถามฉัน" },
            new UtilityItem { Name="Event Viewer",        IconChar="📋", Command="eventvwr.msc",
                Description="เจอ error ดู log ที่นี่ก่อน อย่าเดาสาเหตุเอง ฉันต้องบอกเพราะจำเป็น ไม่ได้อยากสอน" },
            new UtilityItem { Name="Reliability Monitor", IconChar="💓", Command="perfmon /rel",
                Description="เครื่องพังบ่อยใช่ไหม? ดูประวัติเสถียรภาพที่นี่... ฉันเป็นห่วงเครื่อง ไม่ใช่เจ้านายนะ!" },
            new UtilityItem { Name="Advanced Firewall",   IconChar="🔥", Command="wf.msc",
                Description="กฎ Firewall ขั้นสูง อย่าบล็อก port สุ่มสี่สุ่มห้า... ฉันบอกเพราะจำเป็นต้องบอก 🔥" },
            new UtilityItem { Name="Microsoft System Info", IconChar="🖥️", Command="msinfo32.exe",
                Description="System Info เปิดเองได้นะ ฉันไม่ใช่เพราะอยากช่วย แต่เพราะเครื่องมันควรจะมีนะ!" },
        };

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}