# Spec: actctr_off — Security & Maintenance Notification Toggle
> **⚠️ SUPERSEDED (2026-09-17 — PM override):** สเปกด้านล่าง (กลไก A = blob 11 checks ที่รอไฟล์ procmon + กลไก B = DisableNotificationCenter) **ถูก override แล้ว**
> ของจริงที่ implement อยู่ตอนนี้ (`v1.6.9 b89`) ใช้คีย์ที่พิสูจน์แล้วคีย์เดียว:
> `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` → **`HideSCAHealth`** (DWORD 32-bit: **1 = ปิด/ซ่อน**, **0 = เปิด**; ไม่มีค่า = factory = เปิด)
> โค้ดจริง: `RegistryCatalog.cs` (Id=`actctr_off`) + `ApplyActctrToggle()` / `ComputeActctrIsOn()` ใน `Views/BackgroundCfgTab.xaml.cs` (apply เฉพาะตอน APPLY ALL ตามกฎ 07) — ดู CHANGELOG `[1.6.9]`
> **ห้าม revert กลับไปใช้กลไก A (blob) หรือกลไก B เดิม**


## กลไกที่ใช้งาน (Plain DWORD Only — Cross-Machine Compatible)

**ใช้เฉพาะ Plain DWORD 3 กลุ่ม (GRP1, GRP2, GRP4) — ห้ามเขียน/อ่าน `CheckSetting` binary blobs (GRP3) เด็ดขาด เพราะเป็น DPAPI ที่ผูกกับเครื่อง ทำให้ UI ไม่อัปเดตบนเครื่องอื่น**

### GRP1 — Master Notification Channel (HKCU)
**Path:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance`
**Value:** `Enabled` (DWORD 32-bit)
- **1 = ON** (แจ้งเตือนเปิด)
- **0 = OFF** (แจ้งเตือนปิด)

### GRP2 — 11 Sub-Channels (HKCU)
**Base Path:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\{sub}`
**Value:** `Enabled` (DWORD 32-bit)
- **1 = ON** (แจ้งเตือนเปิด)
- **0 = OFF** (แจ้งเตือนปิด)

11 Sub-channels:
- Security\Internet Security
- Security\Network Firewall
- Security\User Account Control
- Security\Virus Protection
- Maintenance\Windows Backup
- Maintenance\Automatic Maintenance
- Maintenance\Drive Status
- Maintenance\Windows Troubleshooting
- Maintenance\File History
- Maintenance\Storage Spaces
- Maintenance\Work Folders

### GRP4 — Legacy HideSCAHealth (HKCU)
**Path:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer`
**Value:** `HideSCAHealth` (DWORD 32-bit)
- **1 = OFF** (ปิด/ซ่อนแจ้งเตือน)
- **0 = ON** (เปิดแจ้งเตือน)
- ไม่มีค่า = factory = ON (เปิด)

### ❌ ข้อห้ามเด็ดขาด: GRP3 CheckSetting Blobs
- **ห้ามเขียน** `CheckSetting` binary blobs ที่ `HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{GUID}.check.{N}`
- **ห้ามอ่าน** `CheckSetting` blobs สำหรับการตัดสินใจสถานะ ON/OFF
- เหตุผล: DPAPI encryption ผูกกับเครื่อง/ผู้ใช้ → ไม่ทำงาน cross-machine → Windows จะ fallback ให้ UI ค้างที่ "Checked" (ON) แม้ DWORD จะเขียนถูกต้อง

## ตรรกะ Toggle (Plain DWORD Only)

| Toggle ON (แจ้งเตือนเปิด) | Toggle OFF (แจ้งเตือนปิด) |
|--------------------------|--------------------------|
| GRP1: Enabled = 1 | GRP1: Enabled = 0 |
| GRP2: ทั้ง 11 sub-channels Enabled = 1 | GRP2: ทั้ง 11 sub-channels Enabled = 0 |
| GRP4: HideSCAHealth = 0 | GRP4: HideSCAHealth = 1 |

## การอ่านสถานะ (ComputeActctrIsOn) — 2-Tier Fallback

1. **Tier 1:** อ่าน GRP1 Master channel `Enabled` → ถ้ามีค่า return `value == 1`
2. **Tier 2:** อ่าน GRP4 `HideSCAHealth` → ถ้ามีค่า return `value == 0`
3. **Default:** ถ้าไม่มีค่าทั้งคู่ = factory = ON (return `true`)

## ต้องเข้ากลไก DeferredQueue ตาม 07_deferred_queue.md เท่านั้น

เขียนค่าจริงเฉพาะตอนกด Apply All ห้ามเขียนทันทีตอนกด toggle