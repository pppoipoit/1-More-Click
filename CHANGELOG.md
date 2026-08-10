# CHANGELOG — 1MoreClick

### [Unreleased] — 2026-08-10

- BackgroundCfgTab: เปลี่ยนลำดับเมนู **Security & Maintenance Notification (`actctr_off`)** ให้อยู่ลำดับที่ 2 รองล่าสุดจาก UAC ในกลุ่ม System Settings
  - ผลกระทบ: เมนูปรากฏก่อน `System Restore Protection Setting` เมื่อเปิด Tab BackgroundCfgTab → Category System
  - ไฟล์แก้ไข: `src/1MoreClick.App/Models/RegistryCatalog.cs`
  - สาเหตุ: ปรับปรุงลำดับเมนูให้ตรงกับคำขอใหม่

### [1.1.0] (Build 5) - 2026-08-10

### � ฟีเจอร์ใหม่ (New Features)

- เพิ่มการควบคุม 11 ช่อง "Security & Maintenance" ผ่าน Registry โดยตรง
  - ยืนยัน path จริงด้วย Process Monitor
  - รูปแบบ: `HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{GUID}.check.NNN\CheckSetting`
  - ทดสอบ round-trip ผ่าน Control Panel

### �🛠️ การเปลี่ยนแปลงทางเทคนิค (Technical Changes)

- `RegistryHelper.cs`: เพิ่ม `RegistryValueKind.Binary` + helper `HexStringToByteArray`
- `BackgroundCfgTab.xaml.cs`: เพิ่ม `ApplySecurityMaintenanceToggle()` เขียน 11 keys พร้อม blob 262B แยกต่อ checkbox
- `CfgItemVm.cs`: เพิ่ม items ใหม่ 11 รายการ (`sec_internet`, `sec_firewall`, `sec_uac`, `sec_virus`, `maint_backup`, `maint_auto`, `maint_drive`, `maint_trouble`, `maint_filehistory`, `maint_storage`, `maint_workfolders`)
- Build System: `version.json` → v1.1.0 (Build 4) + Force Clean + Release build สำเร็จ

## v1.8 — 2026-08-08

- Fix UAC toggle: toggle now waits for APPLY before changing registry (System Settings)

## v1.7 — 2026-08-03

- Fix UAC toggle (System Settings)

## v1.6 — 2026-08-01

- Fix BackgroundCfgTab System Settings
- Build: 1MoreClick_v1.6_Portable Debug UAC.zip

## v1.5 — 2026-08-01

- Build: 1MoreClick_v1.5_Portable Debug UAC.zip

## v1.4 — 2026-08-01

- Build: 1MoreClick_v1.4_Portable Debug UAC.zip

## v1.3 — 2026-08-01

- Add Firewall toggle
- Build: 1MoreClick_v1.3_Portable Debug UAC, Firewall.zip

## v0.5 — 2026-07

- Move to Git, separate OneMoreClick.Core, recover source code