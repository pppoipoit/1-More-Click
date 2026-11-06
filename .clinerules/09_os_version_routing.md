# Rule: OS Detection on Startup & OS-Version Command Routing

## หลักการ

แอปต้องตรวจจับ Windows version ทันทีตอน startup (ก่อน operation อื่นใด) ด้วย `OSCapabilityService`
และ cache ผลลัพธ์ไว้สำหรับ session นั้น ห้ามข้ามขั้นตอนนี้

## Rule 2 — OS Detection on Startup

1. ต้องเรียก `OSCapabilityService.Initialize()` / `OSCapabilityService.Current` บน startup path ก่อนเปิด MainWindow
2. ผลลัพธ์ต้องถูก cache สำหรับ session (ไม่ re-detect ระหว่าง session)
3. ต้อง log ผลลัพธ์ (tsundere style) ผ่าน `Logged` event / `StartupLogLines`
4. Tier ที่ได้ (FULL / SAFE / ...) ต้องถูกใช้เป็น gating สำหรับ UI และ registry writes ทั้งหมด

## Rule 3 — OS-Version Command Routing

1. เมนู/toggle เดียว อาจมีหลายชุดคำสั่ง (command set) สำหรับ Windows version ต่างกัน
2. แอปต้องตรวจ OS version แล้ว route ไปยัง command set ที่ถูกต้อง
3. หาก OS ปัจจุบันไม่รองรับ → toggle ต้องถูก disable (grayed out) ด้วยภาพ ห้าม execute คำสั่งผิด OS
4. ใช้ `OSCapabilityService.Current.Supports(item.SupportedOS)` เป็น gate
5. ใช้ `Win7RegistryAdapter` เป็น legacy mapping layer (fail-closed) สำหรับ mappings ที่รองรับ Win7:
   - `Win7RegistryAdapter` ไม่เขียน registry เอง และไม่เช็ค OS เอง — caller ต้องถาม `OSCapabilityService.Current.IsWin7` ก่อน
   - ถ้าไม่มี mapping → fail-closed (false) ห้ามเดา path
6. เมื่อ apply บน OS ที่ไม่รองรับ → drop write + log tsundere (ห้าม crash)

## Comment

​	 ตรวจสอบว่ากฎการ Routing ของ OS ในไฟล์ Markdown สอดคล้องกับ Logic การ Disable ปุ่มในหน้า View ของแต่ละ Tab หรือยัง หากพบว่าตัวไหนยังเปิดให้กดได้บน OS ที่ไม่รองรับ ให้ปรับปรุงเงื่อนไขการดักจับในโค้ดให้รัดกุมยิ่งขึ้น

## ตัวอย่าง

### wu_os (Windows Update)

- Win10/Win11: ใช้ `NoAutoUpdate` (HKLM\...\WindowsUpdate\AU)
- Win7: ใช้ legacy key `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update` + value `AUOptions` (4=auto ON, 1=disabled OFF) ผ่าน `Win7RegistryAdapter`
- ค่าเลขต่างกันระหว่าง OS → ต้อง remap ค่าด้วย

### actctr_off (Security & Maintenance Notification)

- Win10/Win11: ใช้ universal 3-key approach (ดู `08_notification_toggle_spec.md`)
- Win7: **disabled (grayed out)** — ไม่มี registry key ที่เขียนได้ → `Win7RegistryAdapter.HasWin7Support("actctr_off") == false`
- log tsundere message เช่น `[Win7] actctr_off บากะ! ไม่รองรับบน Windows 7`

## ห้ามทำ

- ห้าม execute command set ของ OS อื่นบน OS ปัจจุบัน
- ห้าม hardcode OS version ด้วย string เปรียบเทียบโดยตรง — ใช้ `OSCapabilityService`
- ห้ามสร้างกลไก detection คู่ขนาน — ใช้ `OSCapabilityService` เท่านั้น
- ห้ามปล่อย toggle ที่ไม่รองรับให้กดได้ (ต้อง grayed out)