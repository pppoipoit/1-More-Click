# Deferred Queue & Notification Spec (BackgroundCfgTab)

## Core Rule: Deferred Queue Integrity

- Every toggle in `BackgroundCfgTab` MUST enqueue its pending state in memory when clicked — NEVER write directly to the Registry on toggle click.
- Actual registry writes, WMI/CLI commands, and read-back verification run ONLY when the user clicks **APPLY ALL**.
- `uac_off` and `actctr_off` follow this exact deferred queue pattern (`_hasUacPending` / `_hasActctrPending`). Never create parallel write paths.

## `actctr_off` (Action Center / Security & Maintenance)

- Implementation lives in `src/1MoreClick.App/Services/ActionCenter/` (`ActionCenterService` + focused stores).
- **Win7:** `HKCU\...\Policies\Explorer\HideSCAHealth` (0 = ON, 1 = OFF) + `Action Center\Checks` blobs.
- **Win10:** `DisableNotificationCenter` (0 = ON, 1 = OFF) + Toast `Enabled` (1 = ON, 0 = OFF) + 11 sub-channels + Defender `DisableNotifications` (0 = ON, 1 = OFF) + `Security and Maintenance\Checks` blobs.
- **Win11:** Same as Win10 EXCEPT **never write `DisableNotificationCenter=1`** (delete if present) to protect Quick Settings.
- Always verify read-back after Apply and re-test `uac_off` alongside `actctr_off`.
