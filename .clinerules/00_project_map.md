# Project Map — 1MoreClick

อ่านไฟล์นี้ + ทุกไฟล์ใน .clinerules/ ก่อนทำงานทุก task (auto-loaded)

## Path สำคัญ

| ประเภท             | Path (local)           |
| ------------------ | ---------------------- |
| Source Code        | src/                   |
| WPF App            | src/1MoreClick.App/    |
| Core Library       | src/OneMoreClick.Core/ |
| Debug Build Output | net48/                 |
| Working Release    | Portable/              |
| Release Ready      | OUTPUT_READY/Portable/ |
| Backup             | backups/               |
| Scripts            | scripts/               |

## Build

Debug:   MSBuild src/1MoreClick.App/1MoreClick.App.csproj /p:Configuration=Debug
Release: MSBuild src/1MoreClick.App/1MoreClick.App.csproj /p:Configuration=Release

## ขั้นตอนก่อนแก้โค้ดทุกครั้ง

1. รัน .\scripts\backup.ps1
2. ยืนยันว่า backup สำเร็จ (ดูใน backups/)
3. แล้วค่อยแก้โค้ด

## ขั้นตอนหลัง patch เสร็จทุกครั้ง

1. Build และรัน Portable/1MoreClick.exe เพื่อทดสอบจริง
2. ถ้าทดสอบผ่าน → copy ไป OUTPUT_READY/Portable/
3. อัปเดต CHANGELOG.md — เพิ่ม entry ใหม่บรรทัดบนสุด
4. อัปเดต TODO.md — tick งานที่เสร็จ
5. Commit ด้วย Git (message ต้องระบุ: ไฟล์ที่แก้ / เหตุผล / ผลทดสอบ)

## ห้ามทำโดยเด็ดขาด

| ห้าม                                           | เหตุผล                   |
| --------------------------------------------- | ----------------------- |
| สร้างโฟลเดอร์ ui/, api/, domain/, data/, utils/ | ไม่ใช่ Web App            |
| แก้ snapshot.json โดยตรง                       | ต้องแก้ผ่าน UI หรือโค้ดเท่านั้น |
| ลบไฟล์ใน backups/                              | ห้ามลบ backup เด็ดขาด     |
| แก้โค้ด OneMoreClick.Core โดยไม่ build test      | มีผลต่อทุก Tab             |
| ปล่อย working tree ค้าง uncommitted ข้าม session | เสี่ยง rollback ไม่ได้      |

## Bug Patches สถานะ (อัพเดทล่าสุด)

| ลำดับ | เรื่อง                                             | Tab              | สถานะ                                       |
| ---- | ------------------------------------------------ | ---------------- | ------------------------------------------- |
| 1a   | uac_off toggle                                   | BackgroundCfgTab | ✅ ผ่านแล้ว                                    |
| 1b   | Newtonsoft.Json.dll dependency                   | ทุก Tab           | ✅ ผ่านแล้ว                                    |
| 1c   | actctr_off (Security & Maintenance Notification) | BackgroundCfgTab | ✅ ผ่านแล้ว — HideSCAHealth (HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer) 1=ปิด 0=เปิด |
| 2    | Windows Update category items                    | BackgroundCfgTab | ✅ ผ่านแล้ว — wu_os เติม win11 + wu_latest/wu_msprod MicrosoftDefault=null |

Patch reference มาจาก PM โดยตรงในแชท ไม่มีโฟลเดอร์ docs/patches/ ในโปรเจกต์นี้

## 5 Tabs — Reference

| Index | Class            | ไฟล์                            | หน้าที่               |
| ----- | ---------------- | ------------------------------ | ------------------ |
| 0     | StartupTab       | Views/StartupTab.xaml.cs       | Theme + Entry      |
| 1     | UtilitiesTab     | Views/UtilitiesTab.xaml.cs     | System Tools       |
| 2     | LocationsTab     | Views/LocationsTab.xaml.cs     | File/Folder Opener |
| 3     | BackgroundCfgTab | Views/BackgroundCfgTab.xaml.cs | Registry Tweaks    |
| 4     | ForegroundTab    | Views/ForegroundTab.xaml.cs    | Auto-Installer     |

## snapshot.json Keys (BackgroundCfgTab State)

explorer: show_hidden, show_ext, show_sysfiles
system:   uac_off, actctr_off, sys_protect, no_remote, best_appear, no_autoreboot, no_logevent, autoplay_off
wu:       wu_never, wu_store_off, wu_ci_off, wu_driver_off, wu_msprod_off

defender: defender_off, tamper_off, smartscreen_off, enc_off

