TODO — 1MoreClick

> Last Updated: 2026-08-10

## Priority 1 — Bug Fix (Cline)

- [x] Fix BackgroundCfgTab — System Settings (Claude_Debug_1)
  - [x] UAC toggle
  - [x] Security & Maintenance Notification
  - [x] System Restore Protection
  - [ ] Remote Assistance
  - [x] Performance → rename "Adjust for Appearance"
  - [x] Startup/Restart → rename "Reboot on Failure"
  - [x] System Startup Delay (merge 2 menus)
  - [x] Sleep Mode (merge 2 menus)
  - [ ] AutoPlay (Control Panel + gpedit.msc)
  - [ ] Scrollbar direction + size +20%
- [ ] Fix BackgroundCfgTab — Windows Update (Claude_Debug_2)
- [x] Global Deferred Queue: ทุก toggle ทุก category (explorer/system/wu/defender) ใช้ pending queue + ◉ PENDING marker — APPLY ALL commit แบบรวม
- [x] Fix uac_off / actctr_off ไม่แสดง ◉ PENDING marker — ให้ไหลผ่าน deferred path เดียวกับแถวอื่น


## Priority 2 — Infrastructure (Cline)

- [ ] Create scripts/backup.ps1 (functional)
- [ ] Create tests/unit/ test files
- [ ] Create tests/integration/ test files
- [ ] Update version.json to match actual build version

## Done

- [x] Recover source code (C# WPF)
- [x] Separate OneMoreClick.Core as library
- [x] Set up Git repository
- [x] Update project documentation