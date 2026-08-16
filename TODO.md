TODO — 1MoreClick

> Last Updated: 2026-08-16

## Priority 1 — Bug Fix (Cline)

- [x] Fix BackgroundCfgTab — System Settings (Claude_Debug_1)
  - [x] UAC toggle
  - [x] Security & Maintenance Notification
  - [x] System Restore Protection
  - [x] Remote Assistance
  - [x] Performance → rename "Adjust for Appearance"
  - [x] Startup/Restart → rename "Reboot on Failure"
  - [x] System Startup Delay (merge 2 menus)
  - [x] Sleep Mode (merge 2 menus)
  - [x] AutoPlay (Control Panel + gpedit.msc)
  - [ ] Scrollbar direction + size +20%
- [x] Fix BackgroundCfgTab — Windows Update (Claude_Debug_2) — SET B-2b
  - [x] `wu_latest` — path → `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, OnValue=1, MissingMeansOn=false
  - [x] `wu_driver_off` → `wu_driver` — OnValue=0, MissingMeansOn=true
  - [x] `wu_msprod_off` → `wu_msprod` — path → `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, OnValue=1, MissingMeansOn=false
  - [x] ComputeIsOn ใช้ OnValue/MissingMeansOn (missing → MissingMeansOn)
  - [x] GetValueToApply ON → OnValue / OFF → DefaultValue
  - [x] Backward-compat NormalizeWuSnapshotKeys (old keys → new keys) + snapshot.json อัปเดต
- [ ] SET B-2c — Windows Update SERVICES (wu_service / wu_medic / wu_uso) + ACL bypass — CODE+BUILD OK, runtime verify pending on Win11
  - [x] 3 service items in RegistryCatalog (ON=3/3/2, OFF=4, MissingMeansOn=true, ValueName=Start)
  - [x] RegistryHelper.WriteValueWithAclBypass: SeTakeOwnershipPrivilege P/Invoke → take ownership → grant Admins FullControl → retry
  - [x] Deferred queue: toggle=queue only, write via ApplyAll; SysDef=snapshot, OriDef=factory (3/3/2), Export/Import include 3 new ids
  - [x] No live start/stop (Start DWORD only) + "[APPLY] Service ... Reboot required" log
  - [x] Build 0 warnings / 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/; stale snapshot removed
  - [ ] LIVE Win11 ACL-bypass verify (pending — no elevated session available here)
- [x] Global Deferred Queue: ทุก toggle ทุก category (explorer/system/wu/defender) ใช้ pending queue + ◉ PENDING marker — APPLY ALL commit แบบรวม
- [x] Fix uac_off / actctr_off ไม่แสดง ◉ PENDING marker — ให้ไหลผ่าน deferred path เดียวกับแถวอื่น
- [x] SET B-1 — File Explorer (explorer): Execute + Read logic ครบ 3 ids
  - [x] show_hidden — Hidden DWORD (ON=1, OFF=2)
  - [x] show_ext — HideFileExt DWORD inverted (ON=0, OFF=1)
  - [x] show_sysfiles — ShowSuperHidden DWORD (ON=1, OFF=0)
  - [x] READ on load: missing value = Windows default → OFF (แก้ ComputeIsOn ที่อ่านกลับด้าน)
  - [x] Explorer refresh หลัง APPLY: WM_SETTINGCHANGE broadcast → fallback restart explorer.exe
  - [x] Deferred queue คงเดิม — ไม่เขียน registry ตอนกด toggle
- [x] [SET B-1.5] Snapshot Immutability — Remove all post-apply UpdateSnapshotValue calls (10 sites)
- [x] [SET B-1.5] SysDef_Click — Full coverage (sys_protect, monitor/sleep, bcd_timeout, autoplay_off) + confirm dialog
- [x] [SET B-1.5] OriDef_Click — Full coverage (sys_protect, monitor/sleep, bcd_timeout, autoplay_off) + confirm dialog
- [x] [SET B-1.5] Apply All Coverage Audit — Verified all categories/special/cmd items
- [x] [SET B-1.5] Export — Full coverage (all items) + appVersion + timestamp
- [x] [SET B-1.5] Import — Full coverage + deferred queue + confirmation + counters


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