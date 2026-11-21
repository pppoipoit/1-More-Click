หากต้องการสร้างแอปทำปุ่ม **Toggle เปิด-ปิด** การแจ้งเตือนของ Action Center (Windows 7) และ Security and Maintenance (Windows 10/11) แอปของคุณต้องส่งคำสั่งไปแก้ไขค่าใน **Windows Registry** โดยแบ่งออกเป็น 2 ระดับ คือ **ระดับปิดทั้งหมด (Global Policy)** และ **ระดับปิดรายหัวข้อ (Per-Check Settings)** ซึ่งมีรายละเอียดดังนี้ครับ [[1](https://www.ninjaone.com/blog/enable-or-disable-the-action-center-in-windows/), [2](https://winaero.com/registry-tweak-to-disable-action-center-notifications-in-windows-7/)]

------

1. คำสั่งปิดภาพรวมทั้งหมด (แนะนำสำหรับปุ่ม Toggle หลัก)

การปรับค่า Policy นี้จะซ่อนไอคอนรูปธง (Action Center) และบล็อกการแจ้งเตือนของระบบตรงมุมขวาล่างทั้งหมดโดยไม่ต้องไล่แก้ทีละหัวข้อ

- **สำหรับ Windows 7 (ซ่อนไอคอนและปิด Action Center)**
  - **Path:** `HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` (หรือเปลี่ยนเป็น `HKEY_CURRENT_USER` หากต้องการแก้เฉพาะผู้ใช้ปัจจุบัน)
  - **Value Name:** `HideSCAHealth` (ชนิด `REG_DWORD`)
  - **ค่าที่ส่ง:** `1` = ปิดแจ้งเตือน / `0` (หรือลบคีย์ทิ้ง) = เปิดแจ้งเตือน [[1](https://quisitive.com/disable-windows-7-action-center/)]
- **สำหรับ Windows 10 และ 11 (ปิด Action Center และ Toast Notifications)**
  - **Path 1 (ปิด Action Center มุมจอ):** `HKEY_CURRENT_USER\SOFTWARE\Policies\Microsoft\Windows\Explorer`
    - **Value Name:** `DisableNotificationCenter` (ชนิด `REG_DWORD`)
    - **ค่าที่ส่ง:** `1` = ปิด / `0` = เปิด
  - **Path 2 (ปิดแจ้งเตือนของ Security and Maintenance โดยเฉพาะ):** `HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance`
    - **Value Name:** `Enabled` (ชนิด `REG_DWORD`)
    - **ค่าที่ส่ง:** `0` = ปิด / `1` = เปิด
  - **Path 3 (ปิดแจ้งเตือนจาก Windows Security / Defender):** `HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Notifications`
    - **Value Name:** `DisableNotifications` (ชนิด `REG_DWORD`)
    - **ค่าที่ส่ง:** `1` = ปิด / `0` = เปิด [[1](https://www.ninjaone.com/blog/restore-security-and-maintenance-settings-for-messages/), [2](https://learn.microsoft.com/en-us/windows/security/operating-system-security/system-security/windows-defender-security-center/wdsc-hide-notifications), [3](https://www.ninjaone.com/blog/enable-or-disable-notification-center-in-windows-11/), [4](https://superuser.com/questions/961101/turn-off-messages-for-security-and-maintenance-action-center-items-in-windows)]

------

2. คำสั่งปิดรายหัวข้อ (เหมือนติ๊กออกทีละช่องตามในรูป)

หากต้องการให้แอปเข้าไปติ๊กถูก/ติ๊กออกในหน้าต่าง Control Panel ตามรูปที่ส่งมาโดยตรง แอปจะต้องวนลูป (Loop) แก้ไขค่า Registry ในโฟลเดอร์ย่อยทั้งหมดภายใต้ Path ต่อไปนี้

- **สำหรับ Windows 7**
  - **Root Path:** `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Action Center\Checks`
  - **โครงสร้างภายใน:** จะมี Subkey ที่ลงท้ายด้วย `.check.0` หรือ `.check.100` (เช่น `{E8433B72-5842-4d43-8645-BC2C35960837}.check.100`)
  - **Value Name:** `CheckSetting` (ชนิด `REG_BINARY`)
  - **ค่าที่ส่ง:** แก้ไขค่า Binary เป็น `23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00` เพื่อปิดการแจ้งเตือนหัวข้อนั้น (แนะนำให้ Export ค่าเดิมจากเครื่องเก็บไว้เป็น Backup สำหรับสลับกลับตอนกดเปิด) [[1](https://winaero.com/registry-tweak-to-disable-action-center-notifications-in-windows-7/)]
- **สำหรับ Windows 10 และ 11**
  - **Root Path:** `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks`
  - **โครงสร้างภายใน:** มี Subkey ที่มี GUID ตามด้วย `.check.100` เหมือนกับ Windows 7 เช่นกัน
  - **Value Name:** `CheckSetting` (ชนิด `REG_BINARY`)
  - **วิธีการเขียนโค้ด:** ให้โปรแกรมอ่านรายชื่อ Subkey ทั้งหมดใน `Checks` แล้วเขียนทับค่า `CheckSetting` ด้วยชุด Binary ที่ปิดการแจ้งเตือน (สามารถทดลองติ๊กออก 1 ช่องในหน้า Control Panel แล้วเข้าไปดูค่า Binary ใน Registry ของหัวข้อนั้นเพื่อนำมาเป็นต้นแบบได้เลยครับ) [[1](https://learn.microsoft.com/en-us/answers/questions/3977669/disable-security-and-maintenance-settings-messages)]

------

ข้อควรรู้ในการเขียนแอป (Implementation Tips)

- **สิทธิ์ผู้ดูแลระบบ (Admin Privileges):** การเขียนค่าลง `HKEY_LOCAL_MACHINE` แอปของคุณจำเป็นต้องรันด้วยสิทธิ์ **Run as Administrator** (ตั้งค่า `requireAdministrator` ในไฟล์ Manifest)
- **การรีเฟรชผลลัพธ์ทันที:** การแก้ Registry ในหมวด Explorer Policy บางตัว (เช่น `DisableNotificationCenter` หรือ `HideSCAHealth`) อาจต้องสั่ง Restart `explorer.exe` หรือส่งคำสั่ง `SendMessageTimeout` (`WM_SETTINGCHANGE`) เพื่อให้การตั้งค่ามีผลทันทีโดยไม่ต้องรีสตาร์ทเครื่อง [[1](https://www.ninjaone.com/blog/enable-or-disable-notification-center-in-windows-11/)]
- **รองรับทั้ง 32-bit และ 64-bit:** หากเขียนด้วย C# หรือ C++ ให้ระบุ `RegistryView.Registry64` ตอนเปิด Registry เพื่อป้องกันปัญหา Windows Redirect ค่าไปลง `WOW6432Node` แทนตำแหน่งจริง



1. ข้อมูลยืนยันมาตรฐานจาก Microsoft (Official Specifications)

- **คำสั่ง Policy (`HideSCAHealth` และ `DisableNotificationCenter`)** เป็นค่า Registry มาตรฐานที่ระบบ **Group Policy (GPO)** และ **MDM (Mobile Device Management)** ของ Microsoft ใช้งานจริงในการควบคุมเครื่องลูกข่ายทั่วโลกตามเอกสาร [Microsoft Learn Policy CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-taskbar) จึงการันตีได้ว่าทำงานได้บน Windows 7, 10 และ 11 ทุกเครื่อง [[1](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-taskbar), [2](https://gpedit.tplant.com.au/en-us/policy/Microsoft.Policies.TaskBar2/HideSCAHealth/)]
- **รองรับทุก Edition (รวมถึงรุ่น Home)** แม้ใน Windows รุ่น Home จะไม่มีหน้าต่าง `gpedit.msc` ให้กดตั้งค่า แต่ตัวระบบปฏิบัติการยังคงอ่านค่าจาก Registry Path เหล่านี้ตามปกติ การเขียนค่าลง Registry โดยตรงผ่านแอปจึงใช้ได้ผลทั้งรุ่น Home, Pro และ Enterprise [[1](https://www.youtube.com/watch?v=jD07eSwgieQ), [2](https://superuser.com/questions/883745/windows-completely-remove-action-center-icon)]
- **โครงสร้าง GUID ของ `Checks` เป็นค่าคงที่** รหัส Subkey ของหัวข้อแจ้งเตือน (เช่น Windows Update, Firewall, UAC) ในโฟลเดอร์ `Action Center\Checks` และ `Security and Maintenance\Checks` เป็นรหัสมาตรฐานของระบบปฏิบัติการ Windows ซึ่งเหมือนกันทุกเครื่องในรุ่นเดียวกัน [[1](https://learn.microsoft.com/en-us/answers/questions/3977669/disable-security-and-maintenance-settings-messages), [2](https://winaero.com/registry-tweak-to-disable-action-center-notifications-in-windows-7/)]

------

2. เงื่อนไขและข้อยกเว้นที่อาจทำให้ "ไม่ได้ผล" ในบางเครื่อง

เพื่อให้แอปของคุณครอบคลุมทุกเคสและไม่เกิด Error เมื่อนำไปรันบนเครื่องอื่น ควรจัดการกับเงื่อนไขเหล่านี้ครับ

- **เครื่องที่อยู่ในระบบ Domain / องค์กร (Enterprise Managed)**

  - หากเครื่องเป้าหมายเชื่อมต่อกับ Server ของบริษัทและมีการบังคับใช้ **Group Policy** จากส่วนกลาง ค่า Registry ที่แอปแก้ไปจะถูกระบบของบริษัทเขียนทับกลับคืนทุกครั้งที่มีการอัปเดตนโยบาย (หรือทุกๆ 90 นาที)

  

- **สิทธิ์การเข้าถึง (UAC / Administrator)**

  - การแก้ไขคีย์ภายใต้ `HKEY_LOCAL_MACHINE` (HKLM) จะล้มเหลวทันทีหากผู้ใช้รันแอปแบบ User ธรรมดา แอปต้องบังคับขอสิทธิ์ Admin เสมอ

  

- **ความแตกต่างของ Windows 11 รุ่นใหม่ (22H2 / 23H2 / 24H2)**

  - ใน Windows 11 รุ่นใหม่ๆ การตั้งค่า `DisableNotificationCenter = 1` จะปิดการแจ้งเตือนและซ่อนไอคอนมุมขวาได้สมบูรณ์ แต่ในบางอัปเดตอาจส่งผลให้เมนู **Quick Settings** (แถบปรับเสียง/Wi-Fi มุมขวาล่าง) เปิดไม่ได้ไปด้วย
  - **วิธีแก้สำหรับ Win 11** หากต้องการปิดเฉพาะการแจ้งเตือนโดยไม่ให้กระทบเมนู Wi-Fi/เสียง ให้เน้นใช้การแก้ค่า `Enabled = 0` ใน `Notifications\Settings` และค่า `Checks` รายหัวข้อเป็นหลักแทนครับ [[1](https://www.ninjaone.com/blog/restore-security-and-maintenance-settings-for-messages/), [2](https://www.youtube.com/watch?v=jD07eSwgieQ)]

  

- **Subkey ใน `Checks` ยังไม่ถูกสร้าง (เครื่องลง Windows ใหม่)**

  - ในเครื่องที่เพิ่งลง Windows ใหม่และยังไม่เคยเข้าไปกดตั้งค่าในหน้า Control Panel บาง Subkey ในโฟลเดอร์ `Checks` อาจยังไม่มีอยู่จริง
  - **วิธีแก้ในโค้ด** หากแอปหา Subkey ไม่เจอ ให้เขียนโค้ดสั่ง **สร้าง Key (`CreateSubKey`)** ขึ้นมาใหม่พร้อมยัดค่า `CheckSetting` ลงไปได้เลย ระบบจะอ่านค่านั้นทันทีครับ