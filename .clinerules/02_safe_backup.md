# Rule: Safe Backup & Undo (path-agnostic, drive-letter independent)

1. ก่อนแก้ไขฟังก์ชันหลักหรือลบไฟล์ใดๆ ใน `src/` คุณต้องรัน `.\scripts\backup.ps1` ก่อนทุกครั้ง
2. backup.ps1 resolves repo root from `$PSScriptRoot` — **never hardcode a drive letter** (E:, D:, etc.). Works on any drive after OS reinstall.
3. Backup output: `backups\vYYYYMMDD_HHMM\src_snapshot.zip` (existing naming convention preserved).
4. Snapshot contents: `src\`, `.clinerules\`, `scripts\`, `docs\`, `version.json`, `CHANGELOG.md`, `TODO.md`, `HANDOFF.md`, `*.csproj`, `*.sln`, `app.manifest`.
   Excludes: `obj\`, `bin\`, `.git`, `backups\`, `OUTPUT_READY\`, `Portable\` binaries.
5. Backup verification: zip must exist, size > 0, entry count > 0. On any failure → exit non-zero — **a failed backup blocks all edits**.
6. หากโค้ดพัง ให้ดึงไฟล์จาก `backups/` กลับมาแทนที่เพื่อ Undo ทันที.
7. 롤백ปลอดภัย: `.\scripts\restore_backup.ps1` (default = preview/non-destructive; `-Force` required to overwrite working tree, creates safety backup first).
8. Never delete existing backups. Never touch `.git`, `backups\`, `Portable\`, `OUTPUT_READY\` during restore.

## Restore Script (for non-coder owner)

- `.\scripts\restore_backup.ps1` — preview mode: extracts to a new temp folder, prints path, confirms working tree unchanged.
- `.\scripts\restore_backup.ps1 -Force` — destructive: creates safety backup first, then overwrites working tree from selected zip.
- Default zip = newest `src_snapshot.zip` under `backups\`. Use `-Backup <path>` to select a specific zip.