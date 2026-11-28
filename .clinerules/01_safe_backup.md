# Safe Backup & Version Control

## Mandatory Pre-Edit Backup

1. Before modifying any file in `src/`, run `.\scripts\backup.ps1`.
2. Verify `backups\vYYYYMMDD_HHMM\src_snapshot.zip` exists with size > 0.
3. Never delete existing backups in `backups/`.
4. For safe rollback: `.\scripts\restore_backup.ps1` (preview) or `-Force` (restore after safety backup).

## Version Control (Git)

- Always run git commands with `git -c core.fsmonitor=false` to avoid fsmonitor lock issues in this workspace.
- Keep commits small, atomic, and revertible (Conventional Commits: `feat:`, `fix:`, `refactor:`, `chore:`, `docs:`).
- Do not commit `Portable/`, `OUTPUT_READY/`, `_archive/`, or `*.binlog` build artifacts.
- Never overwrite `snapshot.json` accidentally — it tracks live user/app state.
