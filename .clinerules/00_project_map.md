# Project Map & Architecture — 1MoreClick

Read `.clinerules/` before starting any task.

## Key Paths

| Role | Path |
| --- | --- |
| Source Code | `src/` |
| WPF App | `src/1MoreClick.App/` |
| Services | `src/1MoreClick.App/Services/` |
| Views | `src/1MoreClick.App/Views/` |
| Core Library | `src/OneMoreClick.Core/` |
| Working Release | `Portable/` |
| Release Ready | `OUTPUT_READY/Portable/` |
| Backups | `backups/` |
| Scripts | `scripts/` |

## Build Commands

- **Debug:** `MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Debug`
- **Release:** `MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release /t:Rebuild`

## Forbidden Folders

Never create `ui/`, `api/`, `domain/`, `data/`, or `utils/` folders (per `AGENTS.md`). Use `Services/`, `Models/`, `Views/`, and `Core/`.

## OS Version Routing

- Target OS matrix: Windows 7, Windows 10, Windows 11 (22H2 / 24H2+).
- Always check `OSCapabilityService.Current` (`IsWin7`, `IsWin11OrNewer`).
- **Windows 11 Quick Settings Guard:** NEVER write `DisableNotificationCenter=1` on Windows 11 (it disables Wi-Fi/Volume Quick Settings). Delete `DisableNotificationCenter` if found on Win11.

## Communication & Execution

- Communicate concisely in Thai with clear evidence (file paths, build results, registry verification).
- Never push raw code snippets back on the user — apply edits, build, and verify directly.
