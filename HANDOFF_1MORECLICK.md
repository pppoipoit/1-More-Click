# HANDOFF — 1MoreClick: refactor + fix Action Center toggle

> Written: 2026-11-23 (Asia/Bangkok) by agent `lead` in a session whose sandbox was still
> `workspace-write`, so no project write was possible. Continue in a new session with
> workspace = `D:\Project\1 More Click\1 More Click v0.5` and permission preset = Full access.

## Project

- Path: `D:\Project\1 More Click\1 More Click v0.5`
- Git: branch `work/2026-10-30-stabilize`, tree clean at commit `793e8ad` ("chore(release): deploy version.json b103 to Portable and OUTPUT_READY")
- GitHub: https://github.com/pppoipoit/1-More-Click
- Stack: C# / WPF / .NET Framework 4.8, Newtonsoft.Json, `requireAdministrator` manifest
- Build: MSBuild from `C:\Program Files\Microsoft Visual Studio\18\Enterprise\MSBuild\Current\Bin\MSBuild.exe` (VS 2026 Enterprise). `dotnet build` also available (MSBuild 18.12).
- Test machine: Windows 11 24H2 build 26100, UAC disabled by the user.
- Git quirk: `fsmonitor` daemon is broken → always run git as `git -c core.fsmonitor=false ...`.
- PowerShell quirk: some paths contain `[`/`]` → always use `-LiteralPath`.

## User's request (translated intent)

1. The Security & Maintenance / Action Center notification toggle (`actctr_off`) must actually work, on **Windows 7, 10, 11 and every build**.
2. Do not break Quick Settings on Win11 builds where `DisableNotificationCenter=1` causes it.
   → Chosen strategy: **silence as much as possible without breaking Quick Settings**:
   - Win7: `HideSCAHealth` + per-check `Checks` blobs
   - Win10: add `DisableNotificationCenter`
   - Win11 22H2+: toast `Settings` + per-check `Checks` + Defender notification policy only; never set `DisableNotificationCenter=1` (and delete it if a previous run left it)
3. Code must be split into small single-responsibility files, "the way real devs do it" — the oversized files are why agents keep making mistakes. Existing big files: `BackgroundCfgTab.Handlers.cs` 83 KB, `BackgroundCfgTab.Apply.Security.cs` 77 KB, `BackgroundCfgTab.Apply.System.cs` 56 KB, `RegistryCatalog.cs` 46 KB, `BackgroundCfgTab.xaml.cs` 37 KB, `StartupTab.xaml.cs` 37 KB, `ProcessHelper.cs` 36 KB.
4. Start with low-risk work (cleanup, encoding), then behavior changes.
5. The user is not a developer: verification must be evidence-based (screenshots via Computer Use, real registry dumps before/after, build/test output, small revertible commits), not code review by the user.

## Agreed working rules

- Small commits, one concern each, on a feature branch; `git revert` must always be possible.
- Backup `src/` before edits (repo rule `.clinerules/02_safe_backup.md`, script `scripts/backup.ps1`; `backups/` must never be deleted).
- Do not create `ui/ api/ domain/ data/ utils/` folders (repo rule) — use `Services/`, `Models/`, `Views/` conventions instead.
- Regression: toggling must not break the already-verified `uac_off` toggle (repo rule `.clinerules/07_deferred_queue.md`).
- All toggles must stay on the existing deferred-queue → "Apply All" mechanism (no parallel write mechanism).

## Findings so far (needs confirmation from the two audit reports below)

- `actctr_off` has 3 overlapping implementations: `Core/ActionCenterHandler.cs`,
  `Views/BackgroundCfgTab.Apply.Security.cs` (`ApplyActctrToggle`, `ComputeActctrIsOn`),
  and a legacy copy `Views/BackgroundCfgTab.xaml.cs.corrupted7`.
- Encoding is mixed: `Views/BackgroundCfgTab.xaml.cs` is UTF-16LE with a doubled BOM (`FF FE FF FE`)
  and ~60 U+FEFF characters in the body; `App.xaml.cs` is also UTF-16; `Apply.Security.cs` is UTF-8
  but its Thai strings are double-encoded mojibake, so user-facing messages render as garbage.
- Registry state on the test machine (Win11 26100) after a previous OFF apply:
  - `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled = 0`
  - `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Notifications\DisableNotifications = 1`
  - `HKCU\SOFTWARE\Policies\Microsoft\Windows\Explorer\DisableNotificationCenter` absent
  - `HKCU\SOFTWARE\Policies\Explorer\HideSCAHealth` absent
- Suspected defects: (a) `ComputeActctrIsOn` aggregates values that the Win11 write path deliberately
  skips, so read-back can never equal the requested state and the toggle shows BLOCKED / flips back;
  (b) the "D4 junk cleanup" block deletes subkeys under a path the write path may have just written.
- Repo hygiene: duplicated source trees (`src/src`, `src/src/src`, `src_restore`, `src_restored`,
  `temp_restore2..16`), ~150 throwaway scripts/bats/logs/pngs at the repo root, `.tmp_*.cs` up to 550 KB,
  stray root entries `%f`, `-p`, `in`, `for`, `do`, `0`, `2850`, `IsOn`, `OK`, `Building`, `Cleaning`.

## Plan (phases)

0. Branch + backup (branch creation failed earlier only because of the read-only sandbox).
1. Cleanup, reversible: move authoring junk to `_archive/`, remove stale duplicate trees, update `.gitignore`. Separate commit.
2. Encoding: convert `.cs`/`.xaml` to UTF-8 (no BOM), repair mojibake Thai strings, add `.gitattributes` + `scripts/check-encoding.ps1`.
3. Split the Action Center feature into small files under `Services/ActionCenter/` (OS routing, policy store,
   per-check blob store, state reader, shell notifier, queue integration); keep behavior identical, verify build + manual toggle test.
4. Fix cross-OS behavior per the strategy above; verify on Win11 26100 with registry dumps + screenshots (Computer Use is available and working on this machine).
5. Split remaining oversized tab files (`Handlers`/`Apply.*`/`RegistryCatalog`) into per-category services.
6. Rewrite `.clinerules` (15 files → ~5): project map, safety/backup, build+test gate (drop "build+deploy on every task"), encoding gate, deferred-queue spec.
7. UI/UX review per tab (screenshots + list of things that make no sense) and ask the user to choose changes.
8. Ship: PR to GitHub, CHANGELOG/TODO updates, Thai summary for the user.

## Open items

- Two audit reports were in flight when this handoff was written (Action Center call graph/defects, repo structure).
  If their content is not appended here, re-run the analysis first.
- User still needs to confirm: nothing blocking; Full access + this workspace is the only requirement.

## Session-carry-over

A new session does not inherit this conversation. It should read this file first, then verify the
findings against the code before acting.
