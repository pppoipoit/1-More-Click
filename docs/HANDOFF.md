# HANDOFF — 1MoreClick v0.5

> Project handoff document for switching AI planning agents.
> Working directory: `D:\Project\1 More Click\1 More Click v0.5`
> Branch: `feat/actctr-refactor-fix` | Version: v1.6.15 / build 103

---

## 1. Where we are (current snapshot)

| Item | Value |
| --- | --- |
| Git branch | `feat/actctr-refactor-fix` (HEAD) |
| Latest code commit | `f614afd fix(actctr): align ComputeIsOn with ToastEnabled and restart WpnUserService on apply` |
| Previous commits | `9a61e53` fix(actctr): read/write `PushNotifications\ToastEnabled`<br>`30a05e2` fix(actctr): DPAPI-encrypted unchecked CheckSetting blob + `HideSCAHealth` on Win10/11<br>`9f0fe41 docs:` update CHANGELOG.md and TODO.md<br>`64a8af8 docs(rules):` consolidate 16 `.clinerules/` into 5 core rule documents |
| Version / build | v1.6.15 / b103 |
| Build result | MSBuild Release Rebuild: **0 errors / 2 pre-existing CS0414 warnings**; deployed to `Portable/` and `OUTPUT_READY/Portable/` |
| Encoding | `scripts/check-encoding.ps1` PASSED (73/73 files, UTF-8 no BOM, CRLF) |
| Working tree | `src/` clean at `f614afd`; tracked binaries (`Portable/`, `OUTPUT_READY/`) left uncommitted until release; 4 `MAIN_OLDER` stray files moved to `_archive/stray_cwd_incident/` |
| Untracked items | `AUTOPILOT_BRANCH_PLAN.md`, `env/t2_map/`, `tests/1MoreClick.exe`, `tests/Newtonsoft.Json.dll`, `tests/OneMoreClick.Core.dll` (quarantined: `src/OneMoreClick.Core/{InstallerSafetyClassifier,SafetyRules}.cs`, `tests/unit/InstallerSafetyTests.*` in `_archive/stray_cwd_incident/`) |

---

## 2. What has been completed

### Action Center refactor (main body of work on this branch)
- Extracted monolithic `actctr_off` logic from `BackgroundCfgTab` into `Services/ActionCenter/` — 7 single-responsibility classes:
  - `ActionCenterService`, `ActionCenterOsRouter`, `ActionCenterPolicyStore`, `ActionCenterBlobStore`, `ActionCenterStateReader`, `ActionCenterShellNotifier`, `ActionCenterConstants`
- Removed dead/orphaned code: `ActionCenterHandler.cs`, `ActionCenterManager.cs`, `SecurityMaintenanceBlobs.cs`
- Fixed `StandardCheckSubkeys` backslash format and flat `Checks` subkey enumeration in `ActionCenterBlobStore`
- **Win11 Quick Settings guard preserved:** never writes `DisableNotificationCenter=1`; deletes it if present on Win11 (protects Wi-Fi/Volume Quick Settings)
- **Defender polarity fix:** OFF writes `DisableNotifications=1`, ON writes 0/delete; `ComputeActctrIsOn` treats absent/0 as ENABLED, 1 as DISABLED
- Sub-channel keys use leaf names only; assertion `"Windows.SystemToast.SecurityAndMaintenance"` appears exactly once per path
- DPAPI-encrypted unchecked `CheckSetting` blob + `HideSCAHealth` written across Win7/10/11 (`30a05e2`)
- Global `PushNotifications\ToastEnabled` (1=ON, 0=OFF) read/write in `ActionCenterConstants` / `ActionCenterPolicyStore` / `ActionCenterStateReader` for Settings > System > Notifications master toggle (`9a61e53`)
- `ComputeIsOn()` aligned with `PushNotifications\ToastEnabled` (and `DisableNotificationCenter` on Win10), running `WpnUserService*` instances restarted in `ActionCenterShellNotifier.RefreshNotificationEngine()`, and `item.IsOn = authoritativeIsOn` with partial sub-write warning logging (`f614afd`)

### BackgroundCfgTab modularization
- Split oversized partial files into focused modules: `BackgroundCfgTab.Apply.Explorer.cs`, `BackgroundCfgTab.Apply.Uac.cs`, `BackgroundCfgTab.BackupRestore.cs`, `BackgroundCfgTab.DefenderStorage.cs`

### Rules & hygiene consolidation
- Consolidated 16 `.clinerules/` files into 5 core documents (`00_project_map.md` .. `04_deferred_queue.md`)
- Normalized all 73 `src/` files to UTF-8 without BOM, repaired Thai mojibake
- Added `scripts/check-encoding.ps1` and `.gitattributes`
- Archived root junk into `_archive/root_junk/`, removed duplicate stale trees

### gpedit_home fixes
- Label changed to "Enable Group Policy Editor (Windows Home Edition)" via `RegistryCatalog.cs`
- Fixed `LoadRegistryStates()` dead-code branch (`gpedit_home` `IsCmdType=true` was skipped) and RenderList OS-gate edition check

### Auto_Pilot Core Library (docs-only, no build, no version bump)
- `PlistManager`: .txt/.md/.1mt parsing + saving (Round 2)
- `RootAnchorResolver`: path composition + drive-mismatch detection (Round 3)
- `InstallerDiscovery` + `SilentSwitchDB`: read-only folder scanning + status classification (Round 4)
- `ForegroundTab` Browse button wired to `InstallerDiscovery` scan + display (Round 5)
- All Core unit tests pass: PLIST 20/20, ANCHOR 20/20, DISCOVERY 21/21

### UI / polish (v1.6.x series)
- Popup messages translated to Thai (tsundere tone); CS8632 nullable warning eliminated (`string?` → `string`)
- Soft refresh: `ie4uinit` (Win10/11 `-show`, Win7 `-ClearIconCache`) + exit code + icon-cache clear
- Popup aggregator: single APPLY ALL dialog, no stacked popups
- UI sync: `lnk_arrow_off` ON↔IsOn via `UpdateToggleUI`
- Theme layout tweaks (T5g/T5h/T6): panel margins, gaps, START position, tone unclip
- Build: 0 errors / 4 pre-existing CS0414; version.json bumps b63→b65→b91→b103


---

## 3. What is currently in progress

| Item | Status | Notes |
| --- | --- | --- |
| `feat/actctr-refactor-fix` branch | **`src/` clean at `f614afd`** | All Action Center + `BackgroundCfgTab` refactor/fixes committed. **Do NOT `git stash`, `git checkout main`, `git reset`, or `git checkout -- .`** |
| Elevated UI smoke test | **Pending (last TODO item)** | Launch `Portable/1MoreClick.exe` as Administrator → click `actctr_off` → APPLY ALL → verify HKLM Defender write + `C:\ProgramData\1MoreClick\actctr_backup.json` write under UAC |
| `feature/auto-pilot` branch split | **Planned, not started** | See `AUTOPILOT_BRANCH_PLAN.md` (untracked). Split automation work off `feat/actctr-refactor-fix` without touching `main` (maintained by antigravity). |

---

## 4. Known bugs (pending fix)

| Patch | Category | Status |
| --- | --- | --- |
| Claude_Debug_1 | System Settings | pending |
| Claude_Debug_2 | Windows Update | pending |

---

## 5. Next immediate steps (in order)

1. **Complete the elevated UI smoke test** (TODO.md, last open checkbox):
   - Run `Portable/1MoreClick.exe` as Administrator
   - Click `actctr_off` toggle, then **APPLY ALL**
   - Verify HKLM Defender registry write and `C:\ProgramData\1MoreClick\actctr_backup.json` creation under UAC
   - Re-test `uac_off` alongside `actctr_off` per `04_deferred_queue.md`
2. **Update `CHANGELOG.md` and `TODO.md`** after the smoke test milestone
3. **Decide on `feature/auto-pilot` branch** per `AUTOPILOT_BRANCH_PLAN.md` — create it from a stable point, do not merge the dirty `feat/actctr-refactor-fix` tree into it blindly
4. **Fix Claude_Debug_1 (System Settings) and Claude_Debug_2 (Windows Update)** bugs

---

## 6. Critical rules (from AGENTS.md + .Codex/rules/cline.md)

- Always run `.\scripts\backup.ps1` before editing any file in `src/`
- Run `.\scripts\check-encoding.ps1` after edits; rebuild Release: `MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release /t:Rebuild /v:m`
- Use `git -c core.fsmonitor=false` for all git commands
- Never create `ui/`, `api/`, `domain/`, `data/`, `utils/` folders — use `Services/`, `Models/`, `Views/`, `Core/`
- Never write `DisableNotificationCenter=1` on Windows 11 (Quick Settings guard)
- Deferred Queue: toggles enqueue pending state in memory; registry writes run ONLY on APPLY ALL
- Wrap all OS/registry/WMI/File I/O in `try/catch` with `Log(...)` diagnostics
- `snapshot.json` = app state — do not overwrite accidentally
- All source files: UTF-8 without BOM, CRLF line endings
