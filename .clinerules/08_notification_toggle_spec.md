# Spec: actctr_off — Security & Maintenance Notification Toggle
> **⚠️ SUPERSEDED (2026-09-17 — PM override):** สเปกด้านล่าง (กลไก A = blob 11 checks ที่รอไฟล์ procmon + กลไก B = DisableNotificationCenter) **ถูก override แล้ว**
> ของจริงที่ implement อยู่ตอนนี้ (`v1.6.9 b89`) ใช้คีย์ที่พิสูจน์แล้วคีย์เดียว:
> `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` → **`HideSCAHealth`** (DWORD 32-bit: **1 = ปิด/ซ่อน**, **0 = เปิด**; ไม่มีค่า = factory = เปิด)
> โค้ดจริง: `RegistryCatalog.cs` (Id=`actctr_off`) + `ApplyActctrToggle()` / `ComputeActctrIsOn()` ใน `Views/BackgroundCfgTab.xaml.cs` (apply เฉพาะตอน APPLY ALL ตามกฎ 07) — ดู CHANGELOG `[1.6.9]`
> **ห้าม revert กลับไปใช้กลไก A (blob) หรือกลไก B เดิม**


## กลไกที่ต้องมีผล (2 กลไก ทำงานพร้อมกันเสมอ)

### กลไก A — Security and Maintenance Checks (11 รายการ)

Path: HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{GUID}.check.XXX
ค่า binary "checked"/"unchecked" ของทั้ง 11 รายการ มาจากไฟล์ที่ผู้ใช้ (PM/เจ้าของโปรเจกต์)
capture ด้วย procmon เองโดยตรง ห้ามเดาค่า ห้ามคำนวณเอง ต้องรอไฟล์นี้ก่อนเริ่ม implement

### กลไก B — DisableNotificationCenter (Windows Notification Center ทั้งระบบ)

Path: HKCU\SOFTWARE\Policies\Microsoft\Windows\Explorer
Value: DisableNotificationCenter (DWORD 32-bit)
หมายเหตุ: กลไกนี้กว้างกว่าแค่ 11 checkbox — จะปิด Notification Center
ทั้งระบบ (รวมแจ้งเตือนแอปอื่น/ปฏิทิน) เป็นการตัดสินใจที่ PM รับทราบและอนุมัติแล้ว

## ตรรกะ Toggle

| Toggle ON (แจ้งเตือนเปิด)                            | Toggle OFF (แจ้งเตือนปิด)                                       |
| ------------------------------------------------- | ------------------------------------------------------------ |
| กลไก A: เขียนค่า "checked" ทั้ง 11 ตาม ref file       | กลไก A: เขียนค่า "unchecked" ทั้ง 11 ตาม ref file                |
| กลไก B: DisableNotificationCenter = 0 (หรือลบค่าทิ้ง) | กลไก B: DisableNotificationCenter = 1 (สร้าง key Explorer ถ้ายังไม่มี) |

## ต้องเข้ากลไก DeferredQueue ตาม 07_deferred_queue.md เท่านั้น

เขียนค่าจริงเฉพาะตอนกด Apply All ห้ามเขียนทันทีตอนกด toggle