# 04_DECISIONS — Key Design & Logic Choices

> Records key design and logic decisions made during the 1MoreClick v0.5 / `feat/actctr-refactor-fix` work.
> Companion to `docs/HANDOFF.md` and `docs/architecture.md`.

---

## 1. Deferred Queue (toggle → APPLY ALL)

**Rule:** Every toggle in `BackgroundCfgTab` MUST enqueue its pending state in memory when clicked. Never write directly to the Registry on toggle click. Actual registry writes, WMI/CLI commands, and read-back verification run ONLY when the user clicks **APPLY ALL**.

- Pattern: `_hasUacPending` / `_hasActctrPending` flags + pending-state stores
- Never create parallel write paths that bypass the queue
- `uac_off` and `actctr_off` follow this exact deferred queue pattern

**Why:** Prevents partial/apply-race state; lets user review all changes before committing; enables single read-back verification pass after Apply.

---

## 2. Action Center (`actctr_off`) service split

Logic lives in `src/1MoreClick.App/Services/ActionCenter/`:

| Class | Responsibility |
| --- | --- |
| `ActionCenterService` | Orchestration / public entry point |
| `ActionCenterOsRouter` | OS-version routing (Win7 vs Win10 vs Win11) |
| `ActionCenterPolicyStore` | Registry policy key reads/writes |
| `ActionCenterBlobStore` | Action Center `Checks` blob enumeration/writes |
| `ActionCenterStateReader` | Read-back / `ComputeActctrIsOn` verification |
| `ActionCenterShellNotifier` | Shell notify / icon refresh |
| `ActionCenterConstants` | Key paths, value names, leaf names |

Removed: `ActionCenterHandler.cs`, `ActionCenterManager.cs`, `SecurityMaintenanceBlobs.cs` (orphaned/dead).

---

## 3. OS-specific registry behavior

### Windows 11
- Same as Win10 **EXCEPT** never write `DisableNotificationCenter=1` (disables Wi-Fi/Volume Quick Settings). Delete `DisableNotificationCenter` if present on Win11.
- Toast `Enabled`, 11 sub-channels, Defender `DisableNotifications`, `Security and Maintenance\Checks` blobs all still apply.

### Windows 10
- `DisableNotificationCenter` (0 = ON, 1 = OFF)
- Toast `Enabled` (1 = ON, 0 = OFF) + 11 sub-channels
- Defender `DisableNotifications` (0 = ON, 1 = OFF)
- `Security and Maintenance\Checks` blobs

### Windows 7
- `HKCU\...\Policies\Explorer\HideSCAHealth` (0 = ON, 1 = OFF)
- `Action Center\Checks` blobs

---

## 4. Defender polarity

- **OFF** → `DisableNotifications = 1`
- **ON** → `DisableNotifications = 0` or delete value
- `ComputeActctrIsOn`: absent / 0 = ENABLED; 1 = DISABLED

**Why:** Earlier draft had polarity inverted (OFF wrote 0); corrected in `b102` fix.

---

## 5. Sub-channel path construction

- Sub-channel keys use **leaf names only** (e.g., `"Internet Security"`), not full `Windows.SystemToast.SecurityAndMaintenance\...` prefixes.
- Final path = `ActctrNotifBaseKey + "\" + leafName`.
- Assertion: `"Windows.SystemToast.SecurityAndMaintenance"` appears **EXACTLY ONCE** per path.
- Logs full path for every write.

---

## 6. CheckSetting blob storage & HideSCAHealth (`30a05e2`)

- `CheckSetting` blob uses DPAPI-encrypted unchecked payload on Win10/11 via `GetDisableBlob()` (with 36-byte plaintext unchecked fallback at `0x18 = 0x00`), not batched/corrupted checked bytes.
- Per-check `CheckSetting` writes execute individually across discovered flat `Checks` subkeys (`ActionCenterBlobStore`).
- `HideSCAHealth` under `HKCU\...\Policies\Explorer` is written across Win7, Win10, and Win11 (0 = show/ON, 1 = hide/OFF) so tray-icon visibility stays aligned.

---

## 6.1 Global Windows Notifications Master (`9a61e53` & `f614afd`)

- **Authoritative switch (`9a61e53`):** `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\PushNotifications\ToastEnabled` (DWORD: `1` = ON, `0` = OFF) is read and written alongside `SecurityAndMaintenance\Enabled`, 11 sub-channels, and Defender `DisableNotifications`. Without `ToastEnabled`, **Settings > System > Notifications** does not change state.
- **State alignment (`f614afd`):** `ActionCenterStateReader.ComputeIsOn()` uses `ToastEnabled` on Win11 (and `ToastEnabled && DisableNotificationCenter` on Win10) so opening the app never falsely reports `OFF` when Settings > Notifications is `ON` due to leftover sub-keys (still reads/logs `toast`, `defender`, `hide` for diagnostics).
- **Immediate OS reload (`f614afd`):** `ActionCenterShellNotifier.RefreshNotificationEngine()` restarts running `WpnUserService*` instances on Win10/11 before `SHChangeNotify` + `WM_SETTINGCHANGE`, because `WpnUserService` caches `ToastEnabled` in memory and ignores `WM_SETTINGCHANGE`.
- **Truthful UI read-back (`f614afd`):** `ActionCenterService.ApplyToggle()` sets `item.IsOn = authoritativeIsOn` and logs partial sub-write warnings when `authoritativeIsOn == turnOn`, rather than flipping `item.IsOn = !turnOn`.

---

## 7. Encoding standard

- All `src/` files (`.cs`, `.xaml`, `.csproj`): **UTF-8 without BOM**, **CRLF** line endings.
- Enforced by `.gitattributes` + `scripts/check-encoding.ps1` (0 BOMs, 0 stray `U+FEFF`, 0 mojibake).
- Thai mojibake repaired during normalization pass.

---

## 8. Version control conventions

- Git: always `git -c core.fsmonitor=false`
- Commits: small, atomic, Conventional Commits (`feat:`, `fix:`, `refactor:`, `chore:`, `docs:`)
- Commit body must include `Files:`, `Reason:`, `Test:` fields
- Never commit `Portable/`, `OUTPUT_READY/`, `_archive/`, or `*.binlog`
- Never overwrite `snapshot.json` accidentally
- No `git push --force`; no rebase after push

---

## 9. Folder / namespace rules

- OS/registry logic isolated in `Services/` (e.g., `Services/ActionCenter/`)
- `Views/` focused on UI and bindings only
- Forbidden folder names: `ui/`, `api/`, `domain/`, `data/`, `utils/`
- Use `Services/`, `Models/`, `Views/`, `Core/` per project map

---

## 10. Error handling & diagnostics

- All OS/Registry/WMI/File I/O calls wrapped in `try/catch` with structured `Log(...)` diagnostics.
- Always verify registry read-back and `ComputeIsOn()` state after any toggle change.

---

## 11. App permissions

- `requireAdministrator` in `app.manifest` — app must always run as Administrator (UAC auto-prompt).

---

## 12. snapshot.json schema

State file for `BackgroundCfgTab`, saved on every toggle. Keys:

| Category | Keys |
| --- | --- |
| explorer | `show_hidden`, `show_ext`, `show_sysfiles` |
| system | `uac_off`, `actctr_off`, `sys_protect`, `no_remote`, `best_appear`, `no_autoreboot`, `no_logevent`, `autoplay_off` |
| wu | `wu_never`, `wu_store_off`, `wu_ci_off`, `wu_driver_off`, `wu_msprod_off` |
| defender | `defender_off`, `tamper_off`, `smartscreen_off`, `enc_off` |

Values: `0` | `1` | `null` (null = not yet applied)
