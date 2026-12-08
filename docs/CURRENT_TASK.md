# CURRENT_TASK — Active Task State

> Reflects the state of the active task on `feat/actctr-refactor-fix`.

---

## Active task

**Elevated UI smoke test for `actctr_off` (Action Center / Security & Maintenance).**

This is the last open checkbox on `TODO.md` for the `feat/actctr-refactor-fix` milestone.

---

## What was done leading up to this task

- Action Center logic extracted into `Services/ActionCenter/` (7 single-responsibility classes)
- Dead `ActionCenterHandler`/`ActionCenterManager`/`SecurityMaintenanceBlobs` removed
- `StandardCheckSubkeys` backslash format + flat `Checks` subkey enumeration fixed
- Win11 Quick Settings guard verified (never writes `DisableNotificationCenter=1`, deletes if present)
- Defender polarity corrected (OFF=1, ON=0/delete; `ComputeActctrIsOn`: absent/0=ENABLED, 1=DISABLED)
- Sub-channel leaf-name path rule + "appears exactly once" assertion enforced
- DPAPI-encrypted unchecked `CheckSetting` blob implemented + `HideSCAHealth` written across Win7/10/11 (`30a05e2`)
- Global `PushNotifications\ToastEnabled` (1=ON, 0=OFF) read/write added (`9a61e53`)
- `ComputeIsOn()` aligned with `PushNotifications\ToastEnabled` (and `DisableNotificationCenter` on Win10) + `WpnUserService*` restart added in `ActionCenterShellNotifier` + `item.IsOn = authoritativeIsOn` with partial warning logging (`f614afd`)
- `BackgroundCfgTab` partial files split into `Apply.Explorer`, `Apply.Uac`, `BackupRestore`, `DefenderStorage` (`e67ea0d`)
- Stray `wt-auto-pilot` `MAIN_OLDER` files quarantined to `_archive/stray_cwd_incident/`
- Release build: 0 errors / 2 pre-existing CS0414 warnings (`_hasAppliedHEADSHOT`, `_isCustom`); deployed to `Portable/` and `OUTPUT_READY/Portable/`
- `check-encoding.ps1`: PASSED (73/73 files)

---

## What remains (the actual task)

**Step 1 — Elevated UI smoke test:**

1. Launch `Portable/1MoreClick.exe` **as Administrator** (UAC required).
2. Navigate to Tab 3 (`BackgroundCfgTab`), System Settings category.
3. Click `actctr_off` toggle → sets pending state in memory (deferred queue — no registry write yet).
4. Click **APPLY ALL** → triggers registry writes + WMI/CLI + read-back verification.
5. Verify:
   - HKLM Defender `DisableNotifications` written correctly (OFF → 1).
   - `C:\ProgramData\1MoreClick\actctr_backup.json` created under UAC.
   - `uac_off` re-tested alongside `actctr_off` (per `04_deferred_queue.md`).
   - Read-back verification passes (`ComputeActctrIsOn` state matches).

**Step 2 — Documentation sync:**

- Update `CHANGELOG.md` with smoke-test result.
- Update `TODO.md` (check off smoke test).
- Update `docs/HANDOFF.md`, `docs/04_DECISIONS.md`, `docs/CURRENT_TASK.md`.

---

## Branch / tree state

| Item | State |
| --- | --- |
| Branch | `feat/actctr-refactor-fix` (`src/` clean at `f614afd`) |
| Working tree | `src/` clean (`Portable/`/`OUTPUT_READY/` tracked binaries left dirty until M4 release commit; quarantined/untracked wt-side files preserved outside `src/`) |
| Do NOT | `git stash`, `git checkout main`, `git reset`, `git checkout -- .` |
| Related untracked plan | `AUTOPILOT_BRANCH_PLAN.md` (splits automation work to `feature/auto-pilot` — not started) |

---

## Known bugs to fix after this task

| Patch | Category | Status |
| --- | --- | --- |
| Claude_Debug_1 | System Settings | pending |
| Claude_Debug_2 | Windows Update | pending |
