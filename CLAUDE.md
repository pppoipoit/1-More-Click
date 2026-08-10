## 1MoreClick — AI Project Context

> Last Updated: 2026-08-10
> Version: v0.5 (Build v1.6 — Aug 1, 2026)
> For: Codex · Cline · Gemini — read this before every task

## Quick Context

- Windows Desktop app for technicians/repair shops
- Combines frequently-used Windows tools in one place
- Must always run as Administrator (UAC auto-prompt)
- Source code is in src/ — active development

## Tech Stack (confirmed)

- Language: C#
- UI: WPF (.NET Framework 4.8)
- JSON: Newtonsoft.Json
- Permission: requireAdministrator (app.manifest)
- VCS: Git

## Project Structure

root/
 ├── src/
 │   ├── 1MoreClick.App/      ← WPF app (Views, Core, Models, Converters, Resources)
 │   └── OneMoreClick.Core/   ← Auto-installer library
 ├── OUTPUT_READY/Portable/   ← Release build
 ├── Portable/                ← Working build + zip history
 ├── net48/                   ← Debug build output
 ├── backups/                 ← Version snapshots
 ├── docs/                    ← Documentation
 ├── tests/                   ← Test files
 ├── scripts/                 ← PowerShell scripts
 └── .clinerules/             ← Cline governance rules (auto-loaded)

## 5 Tabs

| Tab  | Class            | File                           | Status |
| ---- | ---------------- | ------------------------------ | ------ |
| 0    | StartupTab       | Views/StartupTab.xaml.cs       | OK     |
| 1    | UtilitiesTab     | Views/UtilitiesTab.xaml.cs     | OK     |
| 2    | LocationsTab     | Views/LocationsTab.xaml.cs     | OK     |
| 3    | BackgroundCfgTab | Views/BackgroundCfgTab.xaml.cs | BUG    |
| 4    | ForegroundTab    | Views/ForegroundTab.xaml.cs    | OK     |

## BackgroundCfgTab Categories

| Key      | Name             | snapshot.json keys                                           |
| -------- | ---------------- | ------------------------------------------------------------ |
| explorer | File Explorer    | show_hidden, show_ext, show_sysfiles                         |
| system   | System Settings  | uac_off, actctr_off, sys_protect, no_remote, best_appear, no_autoreboot, no_logevent, autoplay_off |
| wu       | Windows Update   | wu_never, wu_store_off, wu_ci_off, wu_driver_off, wu_msprod_off |
| defender | Windows Security | defender_off, tamper_off, smartscreen_off, enc_off           |

## Build Paths

- Debug output: net48/
- Working release: Portable/
- Release ready: OUTPUT_READY/Portable/

## Critical Rules for AI

1. Never modify files without explicit user instruction
2. Always run scripts/backup.ps1 before editing src/
3. Never create ui/, api/, domain/, data/, utils/ folders
4. Read CHANGELOG.md before starting any task
5. snapshot.json = app state — do not overwrite accidentally
6. Reference .clinerules/00_project_map.md for full governance

## Known Bugs (pending fix)

| Patch          | Category        | Status  |
| -------------- | --------------- | ------- |
| Claude_Debug_1 | System Settings | pending |
| Claude_Debug_2 | Windows Update  | pending |

## Related Docs

- docs/architecture.md — project architecture detail
- CHANGELOG.md — version history
- TODO.md — pending tasks
- .clinerules/00_project_map.md — project map & workflows
- backups/BACKUP_POLICY.md — backup rules