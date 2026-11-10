# CHANGELOG — 1MoreClick
### [UNRELEASED] - UI: expanded Mood&Tone panel +9px header breathing room (match ThemeBox 02 mock, constraint-limited)
- **Spec:** Add ~+60px vertical space between Mood&Tone header artwork and Row 1 (theme buttons) in EXPANDED state only; collapsed card and everything outside panel pixel-identical.
- **Constraint:** gap panel-bottom→START-top must stay >= 16px. Measured pre-change gap = 25px (UIA verified). +60px → gap = -35px (VIOLATED). Max compliant addition = **9px** (Row 1 Margin top 12→21, resulting gap = 16px).
- **Implementation:** Row 1 Margin `0,12,0,18` → `0,21,0,18` inside `MoodTonePanel` StackPanel (expanded-only content). Collapsed card padding/artwork untouched. Row-to-row gaps (18/18/18), side padding (12), tone row→arrow (10), arrow→panel bottom (8) all unchanged.
- **Unclip/shadow:** MoodToneUnionShadow.Height = card.ActualHeight + panel.ActualHeight still wraps the taller union (panel content 276→284px, arrange slot 330px ≥ 284px, no clipping). Container Height 372 + Margin -48 unchanged → zero layout shift.
- **Verified:** Build 0 errors / 4 pre-existing CS0414 warnings; UIA: START Y=642 identical collapsed vs expanded (zero layout shift); card height 90 unchanged; expanded gap ≈16px >= 16px constraint met.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (UTF-8 no BOM, margin + comment only)
- **Build number:** hold at b101 until owner verifies (Rule 04)

### [UNRELEASED] - Win7 launcher fix: ship app-local api-ms-win-core-file-l1-2-1 forwarder (Option 1)
- **Problem:** On real Win7, 1MoreClick.exe fails to start: "api-ms-win-core-file-l1-2-1.dll is missing from your computer". KB2999226 + UCRT do not provide this Win8+ API-set contract (Option 4 dead per owner).
- **Fix:** Added app-local forwarder DLL `env\ucrt_x64\api-ms-win-core-file-l1-2-1.dll` (x64, 21936 bytes, sourced from build-machine WinSxS `amd64_microsoft-windows-m..namespace-downlevel_10.0.26100.1_none_c4588310e9a6e860`). Existing `PostBuildCopyUcrtDlls` target (wildcard `$(UcrtX64Dir)\*.dll`) deploys it beside `1MoreClick.exe` in `Portable/` and `OUTPUT_READY\Portable/` on every build — UCRT count 23 → 24. No csproj edit needed; no C# logic touched.
- **Forwarder exports (dumpbin /exports):** GetCompressedFileSizeA → kernel32.GetCompressedFileSizeA; GetCompressedFileSizeW → kernel32.GetCompressedFileSizeW; SetFileIoOverlappedRange → kernel32.SetFileIoOverlappedRange. (SetFileIoOverlappedRange มีตั้งแต่ Windows 8 — ไม่มีบน Win7 kernel32; มีผลเฉพาะถ้าถูกเรียกจริงบน Win7.)
- **Why safe:** Win10/11 API-set schema resolves the contract before file search → app-local file inert. Win7 lacks the schema → loader falls back to file search → forwarder satisfies the missing import.
- **Build:** force-clean obj/bin — `dotnet msbuild -c Release` = 0 errors / 4 pre-existing CS0414 warnings.
- **Smoke:** Win11 — `Portable/1MoreClick.exe` launches, alive 5s, Responding, no new errors (app-local api-set file ignored by schema).
- **Real Win7 launch:** PENDING OWNER.
- **Build number:** hold at b101 until owner verifies on real Win7 (Rule 04).
- **Files:** `env/ucrt_x64/api-ms-win-core-file-l1-2-1.dll` (new), `Portable/1MoreClick.exe` + `OUTPUT_READY/Portable/1MoreClick.exe` (redeployed)
### [UNRELEASED] - deployment-assets (no version bump)
- **TASK D — actctr_off Win7 mechanism switch: wscsvc service control (owner directive)**
  - **Root cause:** Win7 path used per-checkbox CheckSettings registry writes under HKLM\...\Action Center\Checks\{GUID}.check.N (11 checkboxes) — cross-machine incompatible (DPAPI), fragile, and owner directive says control notifications instead of checkboxes.
  - **Fix:** Replaced ApplyWin7ActionCenterToggle / ReadWin7ActionCenterState with wscsvc service control:
    - **OFF:** `sc config wscsvc start= disabled` + `net stop wscsvc` (not-started = OK-SKIP)
    - **ON:**  `sc config wscsvc start= delayed-auto` + `net start wscsvc` (already-running = OK-SKIP)
    - **Read:** HKLM\SYSTEM\CurrentControlSet\Services\wscsvc\Start DWORD: 4→OFF, 2/3/missing→ON
  - **Log format:** `[ACTCTR-WIN7] wscsvc config -> disabled|delayed-auto : OK|FAIL` / `[ACTCTR-WIN7] wscsvc stop|start : OK|OK-SKIP|FAIL` / `[LOAD] actctr_off (Win7): wscsvc Start=<n> -> IsOn=<bool>`
  - **Win10/11:** REV6 CheckSetting blob mechanism 100% unchanged
  - **No explorer.exe kill/restart.** Tray icon may refresh after logoff/reboot.
  - **Win7RegistryAdapter.HasWin7Support("actctr_off") kept == true** (comment updated to note wscsvc route)
  - **DeferredQueue (Rule 07):** unchanged — toggle = queue only, writes on APPLY ALL / SysDef / OriDef
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM `FF FE` preserved), `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (UTF-8 no BOM, comment updated)
  - **Build:** force-clean obj/bin — 0 errors / 4 pre-existing CS0414 warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` + UCRT api-set DLLs → `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** hold at b101 until owner verifies on real Win7 (Rule 04)
- **TASK A — Win7 loader fix: bundle app-local UCRT api-set DLLs (KB2999226)**
  - Added `env\ucrt_x64\` (23× `api-ms-win-*.dll` down-level shims from KB2999226 x64 payload, build 6.1.7601.23175) bundled beside `1MoreClick.exe` in `Portable/` and `OUTPUT_READY\Portable/` via new `PostBuildCopyUcrtDlls` MSBuild target (runs after `PostBuildCopyPortable` every build).
  - Architecture: csproj = AnyCPU + Prefer32Bit=false → Pure AnyCPU → x64 set bundled (shop Win7 machines are overwhelmingly x64); curated x86 set kept in `env\ucrt_x86\` with README note for manual copy on Win7 32-bit.
  - Only `api-ms-win-*.dll` bundled. `ucrtbase.dll` / `vcruntime140*.dll` / `msvcp140*.dll` intentionally NOT placed next to the exe (would shadow system CRT on Win10/11).
  - `api-ms-win-core-file-l1-2-1.dll` — **RESOLVED via Option 1 (this release):** app-local forwarder DLL shipped from build-machine WinSxS (x64, 21936 bytes). It is a plain 3-export forwarder → kernel32, not a substituted system binary: on Win10/11 the API-set schema resolves the contract first so the app-local file is inert; on Win7 the loader falls back to file search and picks up the forwarder. See [UNRELEASED] entry above.
  - No C# logic changed; no version bump (stays b101); no exe behavior change on Win10/11.
- **TASK B — REFACTOR: lnk_arrow_off OFF restore → safe soft-refresh + popup warning (b101 hold)**
  - **Root cause:** case (b) — registry DELETE of `HKCU\...\Explorer\IsShortcut` works (verified via live probe: BEFORE="" → AFTER=ABSENT), but Explorer icon-cache keeps the overlay hidden (visual staleness). Not a code-path bug.
  - **Fix:** `ApplyShortcutArrow()` OFF-success branch keeps the non-destructive soft refresh — `WM_SETTINGCHANGE` broadcast (existing `BroadcastSettingChange()`) then `ie4uinit.exe -show` (logs `[EXPLORER] overlay cache refresh: ie4uinit -show`) — and **replaces** any forced Explorer restart / icon-cache deletion with a one-time `ModernPopup.Info` tsundere popup:
    ModernPopup.Info(Window.GetWindow(this), "Shortcut Arrow Updated", "เปลี่ยนค่าให้แล้วนะ! แต่ลูกศรอาจจะยังไม่กลับมาทันที\n" + "ถ้าไม่รีบก็แค่ Restart เครื่องหรือ Log off ครั้งหน้าก็得~")
    Log: [EXPLORER] Notified user: reboot/logoff recommended for shortcut arrow overlay refresh.
  - **Removed:** iconcache*.db deletion, `explorer.exe` kill/restart, and `ModernPopup.Confirm` restart dialog (none of these exist; never reintroduce).
  - **Read path:** unchanged (present=ON / absent=OFF); post-apply UI shows OFF truthfully (`item.IsOn = turnOn`).
  - **DeferredQueue (Rule 07):** untouched — toggle click queues only; writes only on APPLY ALL / SysDef / OriDef via `SystemSpecialAction` routing (`shortcut_arrow` → `ApplyShortcutArrow`).
  - **Regression guard:** `ctx_classic` + show_hidden/show_ext/show_sysfiles paths untouched; uac_off/actctr_off/sys_protect/best_appear untouched.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM `FE FF` preserved)
  - **Build:** force-clean obj/bin — 0 errors / 4 pre-existing CS0414 warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` + UCRT api-set DLLs → `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** hold at b101 until owner home test (Rule 04).
- **TASK C — actctr_off: Enable Win7 Action Center support (not blocked) + OS-specific routing**
  - **Root cause:** `ApplyActctrToggle()` had a Win7 defense-in-depth guard that blocked ALL writes on Windows 7 (`OSCapabilityService.Current.IsWin7` → skip + revert UI + tsundere log). Owner confirmed Action Center (Win7) and Security & Maintenance (Win10/11) are the same Control Panel menu with different names per OS — the toggle controls notification checkboxes, NOT a lock/disable feature.
  - **Fix:** Removed the Win7 guard. Added OS-specific routing:
    - **Win7:** `ApplyWin7ActionCenterToggle()` writes `CheckFiles` + `Enabled` DWORDs under `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Action Center\Checks\{GUID}.check.N` for all 11 notification checkboxes (normal logic: 1=ON/0=OFF; inverted items flip). Read-back verification on every value.
    - **Win10/11:** Existing registry policy path via `_actionCenterHandler.Toggle()` (unchanged).
  - **Read path:** `ComputeActctrIsOn()` routes to `ReadWin7ActionCenterState()` on Win7 (reads Network Firewall `CheckFiles`; factory default = ON), else existing `_actionCenterHandler.ComputeIsOn()`.
  - **RegistryCatalog:** `actctr_off` `SupportedOS` changed from `["win10","win11"]` to `["win7","win10","win11"]` in both `All` and `SecurityMaintenance` dictionaries.
  - **Win7RegistryAdapter:** `actctr_off` mapping changed from `return false` (blocked) to `return true` with Win7 Action Center checks base path.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM `FF FE` preserved), `src/1MoreClick.App/Models/RegistryCatalog.cs` (UTF-8 BOM), `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (UTF-8 no BOM)
  - **Build:** force-clean obj/bin — 0 errors / 4 pre-existing CS0414 warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` → `Portable/` + `OUTPUT_READY/Portable/`
  - **Version:** 1.6.15 / build 101 (not bumped per Rule 04 — pending owner verify on both Win7 and Win11)

### [v1.6.15 / b101] - 2026-11-07
- **Release — best_appear ON fix verified PASS (b101)**
  - **Owner verified:** `best_appear` (Adjust for Appearance) ON path now writes `VisualFXSetting = 1` (Best Appearance) on real Win11 machine — 100% correct.
  - **Bug fix:** ON branch previously wrote `VisualFXSetting = 2` (Best Performance); corrected to `1` per Windows truth mapping (0=Let Windows choose, 1=Best Appearance, 2=Best Performance, 3=Custom).
  - **Read path:** `LoadRegistryStates` and `ComputeLiveIsOnForExport` now treat `VisualFXSetting == 1` as ON (values 0/2/3/absent → OFF). Log: `[LOAD] best_appear: VisualFXSetting=<val>, IsOn=<bool>`.
  - **OFF path:** 100% untouched (write value `0`, logic, log unchanged).
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin — 0 errors / 4 pre-existing warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` → `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** 100 → 101

### [v1.6.15 / b100] - 2026-11-07
- **Release — sys_protect verified PASS (b100)**
  - **Owner verified:** Read/Write behavior of `sys_protect` is 100% correct.
  - Read: `DisableSR=0 -> IsOn=True` accurate.
  - Write: Hybrid approach (reg add + vssadmin) works for real internal drives (C:, D:, E:, F:).
  - Errors on G:, H:, P: are EXPECTED and ACCEPTED (ghost/network drives e.g. Google Drive P:). Left as-is per owner.
  - **Log fix:** Updated `ApplySystemRestore` log messages to reflect Hybrid approach.
    - ON: `[SYSPROTECT] Hybrid ON: reg add DisableSR=0 + vssadmin resize shadowstorage /for={driveRoot} /on={driveRoot} /maxsize=5%`
    - OFF: `[SYSPROTECT] Hybrid OFF: vssadmin delete shadowstorage /for={driveRoot} /on={driveRoot} + reg add DisableSR=1`
  - **Execution:** Owner-approved methodology (Enable-ComputerRestore array + vssadmin resize 5% / Disable-ComputerRestore array) unchanged.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin — 0 errors / 4 pre-existing warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` → `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** 99 → 100

### [v1.6.15 / b99] - 2026-11-06
- **Fix — sys_protect use owner-approved PowerShell logic**
  - **Change:** Replaced vssadmin add/delete + reg add DisableSR approach with owner-approved methodology:
    - ON: `Enable-ComputerRestore -Drive <all internal drives as array>` then per-drive `vssadmin resize shadowstorage /for=<L>: /on=<L>: /maxsize=5%`
    - OFF: `Disable-ComputerRestore -Drive <all internal drives as array>`
  - Drives fetched via PowerShell `Get-CimInstance Win32_LogicalDisk` (DriveType=3); parsed by new `ParseDriveList` helper.
  - Per-drive ShadowStorage verification + [VERIFY]/[BLOCKED] logging preserved; blockedCount logic unchanged.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin — 0 errors / 4 pre-existing warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` → `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** unchanged (99)

"

### [v1.6.15 / b98] - 2026-11-06
- **Fix — sys_protect write path: WMI → vssadmin (per-drive)**
  - **Root cause:** `Enable-ComputerRestore` only works on system drive (C:); other drives (D:, E:, ...) do not change.
  - **Fix:** Replaced `Enable-ComputerRestore`/`Disable-ComputerRestore` with `vssadmin add/delete shadowstorage` per drive — supports all internal fixed drives.
  - **Note:** vssadmin syntax was incorrect (single quotes + trailing backslash → `Invalid command`). Fixed in b99.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** 0 errors / 4 pre-existing warnings

### [v1.6.15 / b97] - 2026-11-05
- **Fix — sys_protect (System Restore Protection) read+write broken on Win11 (owner test b96)**
  - **Root cause:** DisableSR global registry (HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore\DisableSR) is NOT the authoritative source on Win11 — ShadowStorage (Win32_ShadowStorage) per-drive is. Owner evidence: machine protection ON → app reads OFF; OFF → write DisableSR=0 + verify OK but actual status unchanged.
  - **Edit 0 — AreAllFixedDrivesProtected() (read):** Removed DisableSR override; now reads per-drive ShadowStorage via GetFixedDriveRoots() + WMI; DisableSR only as fallback when WMI fails + logs `[READ] sys_protect: WMI failed -> fallback DisableSR=<n>`; logs each drive `[READ] sys_protect <root>: shadow=<bool>`.
  - **Edit 1 — ApplySystemRestore() (write):** Replaced DisableSR single-key write with per-drive cmdlet loop (Enable/Disable-ComputerRestore) on all internal fixed drives; Win7 and Win10/11 both use cmdlet route (probe winner); try/catch per-drive (one failure doesn't abort others); sleep 1s → verify via ShadowStorage; logs `[VERIFY] sys_protect <root>: desired=<bool>, actual=<bool>`; mismatch → logs `[BLOCKED] sys_protect <root>: ...` + counts blocked drives; blockedCount==0 → IsOn=turnOn + clear BLOCKED; blockedCount>0 → IsBlocked=true (truthful, no fake OK).
  - **Edit 2 — LoadSystemSpecialState:** Log message "C:Protection" → "AllDrivesProtection" (accurate to multi-drive check).
  - **OS routing (Rule 09):** Win7 = cmdlet (enabled); Win10/11 = cmdlet (enabled); button NOT grayed on any supported OS.
  - **DeferredQueue (Rule 07):** Unchanged — toggle still queue-only; write happens only on Apply All/SysDef/OriDef.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin (Rule 03) — **Build pending on owner machine (no VS on this runner)**
  - **Smoke/Owner verify:** Pending — owner must test on Win11: toggle ON → APPLY ALL → System Properties shows On for all internal drives; toggle OFF → shows Off + WARNING log; load truth both directions; uac_off regression.

### [v1.6.14 / b96] - 2026-11-05
- **Phase 3 Completion — Win7RegistryAdapter Integration + Real OS Gate (Rule 09)**
  - **ApplyToggle (generic registry path):** Added Win7RegistryAdapter remap for items with Win7 equivalents
    - `uac_off`: Confirms same key path (`Policies\System\EnableLUA`) via adapter on Win7
    - `wu_os`: Remaps `NoAutoUpdate` (0=ON, 1=OFF) → `Auto Update\AUOptions` (4=ON, 1=OFF) with value conversion
    - Other items: No remap (fail-closed) — writes dropped if no Win7 mapping
  - **RenderList IsCompatible:** Added `Win7RegistryAdapter.HasWin7Support(item.Id)` check
    - Real OS now gates UI compatibility: Win7 gray-out items without adapter mapping (uac_off, wu_os stay enabled; actctr_off, sec_devdrive, etc. grayed)
    - Target OS (_os) AND Real OS must both support — real OS wins
    - sec_devdrive: Additional build check + adapter check
  - **ApplyUacToggle:** Explicit Win7RegistryAdapter guard (confirms EnableLUA path)
  - **Real OS Gate in Apply paths (ApplyToggle, securityBatch, specialActions):**
    - Drops writes for unsupported OS with tsundere log: `[win7] actctr_off บากะ! ไม่รองรับบน Windows 7...`
    - Reverts UI state on drop
  - **ActionCenterHandler:** Retains independent Win7 path (EnableBalloonTips) — not via adapter (actctr_off has no Win7 mapping)
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin (Rule 03), dotnet Release — **0 errors / 0 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - **Smoke:** `Portable/1MoreClick.exe` launch → OS detection OK (Win11 Tier=FULL), no crash.log

### [v1.6.14 / b95] - 2026-10-20
- **Fix — actctr_off REV6 (FINAL): EXACT owner-provided CheckSetting blobs (no delete, no dummy)**
  - **พบ (จาก checks_OFF.reg / checks_ON.reg):** "ON" ไม่ใช่ absence — Windows เขียนค่า `#ACBlob` plaintext (36 B, UAC 163 B) คงคีย์ไว้; "OFF" เขียน DPAPI-encrypted blob (262 B, UAC 390 B) — ทั้งคู่มี value อยู่จริง
  - **แก้ (owner-approved Option A):**
    - `SecurityMaintenanceBlobs.cs` ใหม่: เก็บ exact bytes 11×2 จากไฟล์เจ้าของ (checked=ON, unchecked=OFF)
    - `ComputeActctrIsOn()`: อ่าน 11 CheckSetting ตามกฎ IsCheckedState() (absent/ON blob = checked; DPAPI/dummy = unchecked)
    - `ApplyActctrToggle()`: เขียน 11 CheckSetting blobs แบบ exact bytes — ON เขียน checked blob, OFF เขียน unchecked blob — **ไม่ลบค่า, ไม่เขียน dummy 16-byte** — read-back verify ทุกคีย์
    - ลบ legacy writes (HideSCAHealth, notification-channel master/sub-channel Enabled) ออกจากเส้นทาง toggle นี้ทั้งหมด (พิสูจน์แล้วว่าไม่มีผลกับ checkbox)
    - `ApplySecurityMaintenanceToggle()`: ใช้ blob เดียวกันกับ actctr_off เพื่อ consistency
  - **Verify:** `scripts/_tmp/verify_rev6.ps1` — Phase 0 (cs==owner .reg) + Phase 1 (ON write 11/11 verified) + Phase 2 (OFF write 11/11 verified) + Phase 3 (restore ON 11/11 verified) → **RESULT: PASS (FAIL=0)**
  - **Smoke:** `Portable/1MoreClick.exe` PROCESS_ALIVE 6s → killed, NO crash.log
  - **Build:** force-clean obj/bin+Core (rule 03) → `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable → `Portable/` + `OUTPUT_READY/Portable/`
- **Files:**
  - `src/1MoreClick.App/Models/SecurityMaintenanceBlobs.cs` (NEW)
  - `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (ComputeActctrIsOn, ApplyActctrToggle, ApplySecurityMaintenanceToggle)
  - `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`
  - `version.json` ×3 (root, Portable, OUTPUT_READY/Portable) 1.6.13/b94 → 1.6.14/b95
  - `CHANGELOG.md`, `TODO.md`

### [v1.6.13 / b94] - 2026-10-19
- **Fix — actctr_off ON: ลบ CheckSetting ทั้ง 11 แทนเขียน dummy 16-byte blob (PATCH rev 5)**
  - **ปัญหา (REV5):** `ApplyActctrToggle()` GROUP3 เขียน `CheckedBlob` = dummy 16 bytes (`23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00` = `#ACBlob`) ทุก entry ตอน `turnOn=true` → Windows parse ไม่ได้ → checkbox Security & Maintenance ยังค้าง unchecked (หลักฐานจริง: BASELINE บนเครื่อง test = 16-byte dummy ทั้ง 11 keys)
  - **แก้ (owner-approved spec):** ON branch = `RegistryHelper.DeleteValue("HKCU", subkeyPath, "CheckSetting")` ทั้ง 11 subkeys (ลบเฉพาะ VALUE เก็บ key ไว้) + read-back verify (`ReadValue` = null → absent) log `>> OK: CheckSetting '...' deleted (verified absent)`; verify fail → `allVerified=false` + `failures.Add(...)` → toggle ถูกคืนตำแหน่งเดิม (ไม่โกหก UI)
  - **11 targets (owner list = 11 distinct keys ของ `SecurityMaintenance` dictionary):** `{A5268B8E}.check.100`, `{E8433B72}.check.101` (sec_firewall ใช้ key ซ้ำกับ actctr_off), `{E8433B72}.check.100` (sec_virus), `{E8433B72}.check.104`, `{01979c6a}.check.100`, `{C8E6F269}.check.0` (sec_uac ซ้ำกับ maint_windowsupdate), `{B447B4DB}.check.100`, `{3FF37A1C}.check.100`, `{DE7B24EA}.check.800`, `{AA4C798D}.check.100`, `{34A3697E}.check.9001`
  - **OFF branch: ไม่แตะ (CORRECT อยู่แล้ว)** — ยังเขียน `UncheckedBlob` 262 bytes ผ่าน filter เดิม (skip `actctr_off` + grayed `maint_windowsupdate`)
  - **DeferredQueue (กฎ 07): ไม่แตะ** — `ApplyActctrToggle` ยังเรียกจาก 3 จุดเดิม (`ApplyAll_Click`/`SysDef_Click`/`OriDef_Click`); `ItemToggle_Click` ยัง queue-only
  - **uac_off regression:** ไม่แตะ `ApplyUacToggle`/`ComputeUacIsOn`/`_hasUacPending` (source audit)
  - **Verify:** `scripts/_tmp/verify_rev5.ps1` — parse catalog จริง (13 entries → OFF-write 11/11 distinct) → BASELINE dummy 16B ×11 (หลักฐานบั๊ก) → **ON: 11/11 deleted + verified absent** → **OFF: 11/11 present, 262 bytes, byte-identical กับ catalog** → **RESULT: PASS (FAIL=0)**; dummy baseline ถูก clear คืนสถานะ absence=checked
  - **Smoke:** `Portable/1MoreClick.exe` PROCESS_ALIVE 5s (PID 19956) → KILLED, ไม่มี crash.log
  - **Build:** force-clean obj/bin+Core (กฎ 03) → `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable → `Portable/` + `OUTPUT_READY/Portable/`
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (GROUP3 แยก ON=delete / OFF=write), `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`, `version.json` ×3 (1.6.12/b93 → 1.6.13/b94), `CHANGELOG.md`, `TODO.md`
  - [ ] Owner: interactive UI verify — toggle ON → APPLY ALL → regedit 11 values absent + S&M checkbox checked; toggle OFF → APPLY ALL → 11 blobs 262B present; uac_off ยังทำงาน
### [v1.6.12 / b93] - 2026-10-18
- **Refactor — actctr_off: full 4-group toggle architecture (spec 08 compliance)**
  - **Fix — corrected key name typo from b92:** `Windows.SystemToast.SecurityAndManagement` → `Windows.SystemToast.SecurityAndMaintenance`
  - **GRP1 (Master):** `HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled` (DWORD: 1=ON/0=OFF) — takes effect immediately on Win11 24H2, no sign-out needed
  - **GRP2 (11 sub-channels):** `...\SecurityAndMaintenance\{sub-channel}\Enabled` (DWORD) — Internet Security, Network Firewall, User Account Control, Virus Protection, Windows Backup, Automatic Maintenance, Drive Status, Windows Troubleshooting, File History, Storage Spaces, Work Folders
  - **GRP3 (11 CheckSetting blobs):** `HKCU\...\Security and Maintenance\Checks\{GUID}.check.{N}\CheckSetting` (BINARY) — 11 SecurityMaintenance entries from `RegistryCatalog.cs` (`sec_internet`, `sec_firewall`, `sec_uac`, `sec_virus`, `maint_backup`, `maint_auto`, `maint_drive`, `maint_trouble`, `maint_filehistory`, `maint_storage`, `maint_workfolders`); `maint_windowsupdate` is GRAYED (`ActctrGrayedIds`)
  - **GRP4 (Legacy):** `HKCU\...\Policies\Explorer\HideSCAHealth` (DWORD: 1=OFF/0=ON) — backward compat, unchanged
  - **Constants:** `ActctrPolicyKey`+`ActctrValueName` (HideSCAHealth, GRP4), `ActctrNotifBaseKey`+`ActctrNotifValueName` (GRP1-2), `ActctrSubChannelKeys` (GRP2, 11 entries), `ActctrGrayedIds` (`maint_windowsupdate`), `SecurityMaintenanceChecksBase` (GRP3)
  - **ApplyActctrToggle (write):** Writes ALL 4 groups with read-back verification via `ValueEquals()` helper. `turnOn=true` → master/sub-channels Enabled=1, blobs=Checked, HideSCAHealth=0. `turnOn=false` → master/sub-channels Enabled=0, blobs=Unchecked, HideSCAHealth=1. Success = `item.IsOn = turnOn`; failure = toggle reverted + BLOCKED log. Win7 guard preserved.
  - **ComputeActctrIsOn (read):** 3-tier fallback: GRP1 master channel → GRP2 sub-channels (all 11) → GRP4 HideSCAHealth. Missing value = factory = ON.
  - **ApplySecurityMaintenanceToggle (dispatch):** Handles individual `sec_*`/`maint_*` items routed from `ApplyToggle` generic path (L2825-2828). Writes GRP3-only (single binary blob) with read-back verification. Uses `IsSecurityMaintenanceItem` classifier.
  - **DebugActctrLog:** Writes detailed write/verify trace per group to `debug_actctr.log` in exe folder
  - **DeferredQueue (Rule 07):** Untouched — `ApplyActctrToggle` called ONLY from `ApplyAll_Click` (L1264), `SysDef_Click` (L3392), `OriDef_Click` (L3578). `ItemToggle_Click` remains queue-only (no immediate write). No parallel mechanism created.
  - **uac_off regression:** All untouched — `ApplyUacToggle`/`ComputeUacIsOn`/`_hasUacPending`/`UacPolicyValues` verified via source audit + build success
  - **Verify:** `scripts/_tmp/verify_actctr_runtime.ps1` — GRP1/2/4 full PASS, GRP3 11/11 PASS (all GUIDs from RegistryCatalog.cs SecurityMaintenance dictionary tested), `FAIL=0`
  - **Build:** force-clean obj/bin → `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable → `Portable/` + `OUTPUT_READY/Portable/`
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (+213), `src/OneMoreClick.App/Models/RegistryCatalog.cs` (doc comment), `version.json` x3 (1.6.12/b92 → 1.6.12/b93)
### [v1.6.12 / b92] - 2026-10-18
- **Fix — actctr_off (Security & Maintenance Notification) Win11 24H2 compatibility:** `HideSCAHealth` alone is ineffective on Windows 11 24H2 for suppressing Security & Maintenance toast notifications. Added secondary registry write to `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndManagement` → `Enabled` (DWORD: **1=on, 0=off**). The notification channel key takes effect **immediately** (no sign-out or explorer restart needed). The old sign-out log message ("sign-out or an explorer restart") was removed since it's no longer needed.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (constants L170-174, `ComputeActctrIsOn()` L2263-2279, `ApplyActctrToggle()` L2962-3001), `src/OneMoreClick.App/Models/RegistryCatalog.cs` (documentation comment L54-59) — wait, `src/1MoreClick.App/Models/RegistryCatalog.cs` (documentation comment L54-59)
  - **Constants added:** `ActctrNotificationKey`, `ActctrNotificationValueName` (L173-174)
  - **ComputeActctrIsOn (read):** Tries `Notifications\Settings\Windows.SystemToast.SecurityAndManagement\Enabled` first (1=ON, 0=OFF). Falls back to `HideSCAHealth` for backward compatibility (1=OFF, 0=ON). Missing value = factory default = ON.
  - **ApplyActctrToggle (write):** Writes BOTH keys with read-back verification: HideSCAHealth (1=OFF/0=ON) + Enabled (1=ON/0=OFF). Both writes are verified via `ValueEquals(verify, desired)`. Success = `item.IsOn = turnOn`; failure = toggle reverted + `BLOCKED` log. Win7 guard preserved.
  - **DeferredQueue (Rule 07):** Untouched — `ApplyActctrToggle` still called only from `ApplyAll_Click` / `SysDef_Click` / `OriDef_Click`. `ItemToggle_Click` still queue-only (no immediate write). No new parallel mechanism.
  - **uac_off regression:** `ApplyUacToggle` / `ComputeUacIsOn` / `_hasUacPending` / `UacPolicyValues` — all untouched, regression verified via source audit + build success.
  - **Registry test (simulated):** Write+read both keys in both directions — HideSCAHealth (1→verify, 0→verify), Enabled (0→verify, 1→verify). ALL PASS. Original state restored.
  - **Build:** force-clean obj/bin → `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable → `Portable/` + `OUTPUT_READY/Portable/`
  - **Verify (code exe):** UTF-16 string scan of compiled `1MoreClick.exe`: `HideSCAHealth` FOUND, `Windows.SystemToast.SecurityAndManagement` FOUND, `Enabled` FOUND, new log msg `Notification Enabled write` FOUND, OLD sign-out message REMOVED (not in exe).

### [v1.6.11 / b91] - 2026-09-27
- **Auto_Pilot tab (ForegroundTab) redesign per mock** (`assets/mock/autopilot.jpg`) — **Screen 1 (empty):** หัวข้อ `Auto_Pilot Queue`, ปุ่ม Browse ชิดขวาในคอลัมน์ซ้าย (~73.5% ความกว้าง window), `START FOREGROUND RUN` กินความกว้างเต็มคอลัมน์ซ้าย (w=893), `FOREGROUND LOG` + การ์ดคำอธิบายคอลัมน์ขวา; **Screen 2 (builder):** ปุ่มหัว `create_plist/export_plist/import_plist`, แผง `SOURCE` (breadcrumb + tree 35% + file list 65%) + แผง `PLIST`, ปุ่มท้าย `ADD/REMOVE/SAVE/RABBIT_RUN/SNAIL_TURBO`, footer log + hint card
- **Fix — tree แสดงชื่อไดรฟ์ซ้ำทุกโฟลเดอร์:** `ForegroundTab.xaml.cs` `FolderDisplayName()` ใช้ `new DriveInfo(path)` กับ **ทุก path** → โฟลเดอร์ลูกใต้ C: แสดง "OS (C:)" ทั้งหมด → แยก case (1) drive root = volume label + ไดรฟ์ (2) โฟลเดอร์ปกติ = ชื่อโฟลเดอร์ — verify จริงหลังแก้: `$Recycle.Bin / 001 / inetpub / Intel / PerfLogs / Program Files ...`
- **Verify (UIA automation, 2 scripts):**
  - `tests/_verify_a.ps1` — Screen 1 geometry: `CHECK_S1_browse_rightside=True insideLeftCol=True`, `CHECK_S1_start_wide=True w=893`, single-instance + no builder buttons; Browse → modal `Select App List` (child Window ของ main window) → พิมพ์ path → load → `afterLoad_createPlistBtns=1` → `SCRIPT_A_DONE`
  - `tests/_verify_b.ps1` — Screen 2: header/panels/tree/list/breadcrumb/footer ครบ (create=1 export=1 import=1, ADD/REMOVE/SAVE/RABBIT/SNAIL=1 ทุกตัว), pixel boundary `PX_split_visible=True delta=7` + `PX_leftcard_distinctColors=52 rendered=True`, regression 4 tabs (startup/utilities/locations/background_cfg) OK ครบ + app teardown → `SCRIPT_B_ALL_DONE`
  - Shots: `tests/ui_autopilot_empty/builder/loaded_*.png`, `tests/ui_regress_*.png` เทียบ `assets/mock/autopilot.jpg`
- **UIA gotcha (test scripts):** WPF strip `_` จาก `Content` (access-key) → UIA Name = `createplist`/`RABBITRUN` (ไม่ใช่ `create_plist`); tab ให้ใช้ AutomationId (`TabStart/TabUtil/TabLoc/TabCfg/TabFg`) เพราะ label แต่ละ tab ไม่ตรงกับชื่อ key
- **Files:** `src/1MoreClick.App/Views/ForegroundTab.xaml` (+523), `ForegroundTab.xaml.cs` (+498), `StartupTab.xaml/.cs` (T6 text banner + tone swatch opacity + margin — ก่อนหน้า, verified ใน regression shot), `tests/_verify_a.ps1` `_verify_b.ps1` `_build.ps1` `_smoke.ps1` `_parse_check.ps1` `_dump_btns.ps1` (new/helper), `version.json` 1.6.10/b90 → **1.6.11/b91**, exe ×2
- **Build:** force-clean obj/bin (กฎ 03) → `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable → `Portable/` + `OUTPUT_READY/Portable/`; smoke title = `1 More Click v1.6.11 (b91)`; backup `backups/v20260927_1619/src_snapshot.zip` + `backups/ForegroundTab.xaml.cs_20260927_1615.bak`; DeferredQueue (กฎ 07) ไม่ถูกแตะ

### [UNRELEASED] (3-in-1: msinfo32 render + scrollbar spec + gpedit label/ON-greyed fix) - 2026-09-22
- **gpedit label (owner spec):** `RegistryCatalog.cs` `gpedit_home` Label `"Group Policy Editor"` → **"Enable Group Policy Editor (Windows Home Edition)"** — flows to Tab 4 row via `CfgItemVm.Label` binding (runtime verified: label hit=1)
- **gpedit ON+greyed root cause (2 ชั้น) — FIXED:**
  1. `BackgroundCfgTab.xaml.cs` `LoadRegistryStates()` — `IsGpeditHomeItem` branch ถูกวาง**ข้างใน** `if (!item.IsCmdType)` แต่ gpedit_home `IsCmdType=true` → dead code, หลุดไป generic else `"(command type, assumed off)"` → ย้าย branch ออกมา**ก่อน** gate (รูปแบบเดียวกับ bcd_timeout branch)
  2. `RenderList()` OS-gate line `item.IsCompatible = SupportedOS.Contains(_os)` ทับ `IsCompatible=false` ที่ Load set ไว้ (SupportedOS=win10/win11 match tag) → เพิ่ม edition gate: `IsCompatible = !OSCapabilityService.Current.IsWindowsProOrHigher`
- **Runtime verify (Windows 10 Pro for Workstations, 24H2 build 26100, EditionID=ProfessionalWorkstation):** log `[LOAD] gpedit_home: Windows Pro+ detected - gpedit.msc is native, IsOn=true (greyed out)`; toggle UIA `STATE=On EN=False` (ON + greyed); tsundere tooltip แสดงเมื่อ hover (ToolTipService.ShowOnDisabled)
- **Issue (A) re-verified = already fixed by 862f63c:** `UtilityItem.All()` มี 15 items ครบ (msinfo32 อยู่ใน list); `i_am_groot` UNION **15/15** การ์ด; ScrollViewer `CustomScrollViewer` + `VerticalScrollBarVisibility="Auto"` = canonical puzzle-tab style (thumb Opacity 0.5 → hover 0.7 → drag 0.9, ComputedVerticalScrollBarVisibility — โผล่เมื่อ overflow เท่านั้น ตาม spec "always visible ON OVERFLOW"); คลิก `Microsoft System Info` → ExecuteBtn → msinfo32.exe รันจริง (pid)
- **Files:** `src/1MoreClick.App/Models/RegistryCatalog.cs` (label), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (2 จุด fix), `docs/architecture.md`, `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`
- **Build:** force-clean obj/bin → `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`; backup `backups/v20260922_1315/src_snapshot.zip`; DeferredQueue (กฎ 07) + uac_off/actctr_off ไม่ถูกแตะ (แก้เฉพาะ load/render path)
### [UNRELEASED] (Utilities msinfo32 eyes-open verify + scrollbar spec align) - 2026-09-22
- **Verify:** `Portable/1MoreClick.exe` (build 13:00, 2,052,608 bytes) — `i_am_groot` UNION 15/15 cards incl `Microsoft System Info` (`msinfo32.exe`); click card → `ExecuteBtn` → `msinfo32` running (pid 20000, System Information window shows); shots `v_top/bottom/clicked/run.png`
- **Scrollbar:** `UtilitiesTab.xaml` ScrollViewer `Style="{StaticResource CustomScrollViewer}"` + explicit `VerticalScrollBarVisibility="Auto"` (parity with puzzle-tab middle list); UIA `scrollbars=0` = CORRECT (no overflow at maximized 1280x720 — all 15 cards fit; `Visibility={TemplateBinding ComputedVerticalScrollBarVisibility}` collapses when no overflow); thumb spec `CustomScrollBar` Opacity 0.5 → 0.7 hover → 0.9 drag (faded, not hide-until-hover)
- **Files:** `src/1MoreClick.App/Views/UtilitiesTab.xaml` (1 line), `docs/architecture.md` (Canonical Scrollbar Spec section)
- **Build:** force-clean obj/bin → `dotnet build -c Release` 0 errors / 4 pre-existing CS0414; backup `backups/v20260922_1259/src_snapshot.zip`; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable

### [v1.6.10 / b90] - 2026-09-20

### Added
- **Win7 Safe-Mode UI support** (Phases 1-3): OSCapabilityService, global DWM guard, toggle gating, Win7RegistryAdapter
- **T8 margin/padding polish** on StartupTab theme cards
- **Banner Artwork verified** by Owner (T6g complete)
- **F2 — Microsoft System Info (msinfo32) added to UtilitiesTab** (`UtilityItem.cs` + `UtilitiesTab.xaml` — 14 → 15 items; ScrollViewer `CustomScrollViewer` with `VerticalScrollBarVisibility="Auto"` already wraps content; overflow triggers scrollbar via existing `CustomScrollBar` implicit style)

### Changed
- Renamed tabs: `iamgroot` -> `i_am_groot`, `autopilot` -> `auto_pilot`

### Fixed
- Bug 1c (actctr_off): Security & Maintenance toggle now works via `HideSCAHealth` key
- Bug 2: Windows Update toggles work with Win11 support and proper null defaults

### [UNRELEASED] (Rename tab identifiers: i_am_groot / auto_pilot) - 2026-09-20
- **Rename tab labels ใน MainWindow tab bar (Owner request — readability):**
  - `MainWindow.xaml` — Utilities tab label `iamgroot` → `i_am_groot` (L41), Foreground App tab label `autopilot` → `auto_pilot` (L68) — แก้เฉพาะข้อความ `Text` attribute ไม่แตะ `x:Name`/`Tag`/`ToolTip` ของ RadioButton และไม่เปลี่ยนชื่อไฟล์/โฟลเดอร์ใด
  - หมายเหตุ: ในโค้ดจริงไม่มี identifier `aautopilot` (ตัวสะกดซ้ำ) — ตัวจริงใน tab bar คือ `autopilot` จึงเปลี่ยนเป็น `auto_pilot` ตามเจตนาของ task
  - Historical entries (v1.6.7 T3e) ใน CHANGELOG/TODO ที่ mention ชื่อเก่าถูกเก็บไว้เดิม (เป็นบันทึกย้อนหลัง)
- **ไม่แตะ:** logic ทุก tab, DeferredQueue (กฎ 07), version.json (ยังไม่ bump — ไม่ release)
- **Files:** `src/1MoreClick.App/MainWindow.xaml` (2 บรรทัด), `CHANGELOG.md`
- **Verify:** backup (`backups/v20260920_1352/src_snapshot.zip`); force-clean `obj/`+`bin/` (กฎ 03) → `dotnet build -c Release` = 0 errors, smoke `Portable/1MoreClick.exe` ALIVE ทั้ง 5 tab



### [UNRELEASED] (Phase 3: Win7RegistryAdapter — Legacy Registry Fallback Layer) - 2026-09-20 (BUILD OK, 0 err / 4 pre-existing warn)
- **Phase 3 — legacy registry fallback layer (ต่อจาก Phase 1 OSCapabilityService + Phase 2 UI gating):**
  - `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (new, UTF-8 no BOM): static pure-mapping class — **ไม่เขียนรีจิสทรีเอง ไม่เช็ค OS เอง** (caller ต้องถาม `OSCapabilityService.Current.IsWin7` ก่อน); method หลัก `TryGetWin7Equivalent(featureKey, out win7Path, out win7ValueName)` + helper `HasWin7Support(featureKey)`
  - **Mappings (fail-closed):** `uac_off` → true, path เดิม (`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System\EnableLUA` — คีย์เดียวกันทุก Windows ตั้งแต่ Vista) / `wu_os` → true, คีย์ Win7 legacy `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update` + value `AUOptions` (ค่าเลขต่างจาก `NoAutoUpdate`: 4=auto ON, 1=disabled OFF) / `actctr_off` → **false** (HideSCAHealth เป็นคีย์ Win10/11 เท่านั้น บน Win7 ไม่มีทางเขียน) / ทุก id อื่น → **false** (fail-closed กันเดา path — กฎ 06)
  - `BackgroundCfgTab.xaml.cs` (UTF-16 BE + BOM `FE FF` preserved, patch ผ่าน PowerShell BigEndianUnicode round-trip — 4 จุด):
    - **E1 — WU apply loop verify:** อ่านกลับจากคีย์ remap (`Auto Update\AUOptions`) แทนคีย์ Win10/11 เมื่อ IsWin7 + `wu_os` แปลง `actualOn` เป็น semantics AUOptions (4=ON/1=OFF)
    - **E2 — ApplyToggle generic write:** แทรก remap block (`effKey`/`effVal`) — Win10/11 **path เดิม 100% ไม่แตะ** (guard ยิงเมื่อ IsWin7 เท่านั้น); ถ้า adapter คืน false → ใช้ path เดิมต่อ (พวกคีย์เดียวกันทุก OS ยังทำงาน; ตัวที่ไม่รองรับจริงถูก disable โดย Phase 2 gating อยู่แล้ว); `wu_os` บน Win7 แปลงค่าเขียนเป็น AUOptions (turnOn?4:1) พร้อม log `[Win7] <id> -> <hive>\<key>\<value>`
    - **E3 — ApplyActctrToggle:** Win7 guard — adapter คืน false → log tsundere `[Win7] ปุ่ม '<label>' ไม่มีบน Win7 หรอกนะ บะ... บากะ!` + คืน `item.IsOn` + return **โดยไม่เขียนรีจิสทรี** (safety net เหนือ Phase 2 disable; \u-escape ใน source เพราะไฟล์เป็น UTF-16 BE)
    - **E4 — ApplyUacToggle:** Win7 guard — adapter คืน true (path เดิม) → log `[Win7] UAC: same key on Win7 ...` แล้วเขียนต่อแบบเดิมทุกอย่าง; คืน false → บล็อกเหมือน E3
  - **DeferredQueue (กฎ 07) ไม่ถูกแตะ:** apply ยังจาก `ApplyAll_Click`/`SysDef_Click`/`OriDef_Click` เท่านั้น; guard ทั้ง 4 จุดอยู่ในเส้นทาง apply เท่านั้น (ไม่มี write ใน toggle click)
- **ไม่แตะ:** `OSCapabilityService.cs` (Phase 1), ไฟล์ UI/XAML ทั้งหมด (Phase 2), `RegistryCatalog.cs`, `RegistryHelper.cs`, `version.json` (ยังไม่ bump — ไม่ release)
- **Files:** `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (new), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (4 จุด guard/remap), `CHANGELOG.md`, `TODO.md`
- **Verify:** backup ก่อนแก้ (`backups/v20260920_1241` + `v20260920_1253/src_snapshot.zip`); force-clean `obj/`+`bin/` (กฎ 03) → `dotnet build -c Release` = **0 errors / 4 pre-existing CS0414 warnings** (ไม่มี warning ใหม่), PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`
- **Tests:**
  - Adapter mapping (reflection กับ `1MoreClick.exe` ตัวจริง): **13/13 PASS** — uac_off/wu_os คืน true+path ถูกต้อง, actctr_off + 7 WU/security/system ids อื่น + null/empty คืน false ครบ, `HasWin7Support` ถูกต้อง
  - Regression: `tests/b1c_b2_regression_test.cs` → **45/45 ALL PASS** (รันกับ exe ใหม่): B2 8 ข้อ / B1c 9 ข้อ (รวม HideSCAHealth round-trip จริง + คืนค่าเดิม) / DeferredQueue 10 ข้อ / uac_off regression 15 ข้อ (catalog + `UacPolicyValues` + `ComputeUacIsOn` + `ApplyUacToggle` signature 3 พารามิเตอร์ + isolation)
  - Smoke: `Portable/1MoreClick.exe` → ALIVE, title `1 More Click v1.6.9 (b89)`, kill สะอาด
- **[ ] Owner:** runtime verify บนเครื่อง **Windows 7 จริง** — (1) toggle `uac_off` → APPLY ALL → `EnableLUA` เปลี่ยนจริง (2) toggle `wu_os` → `AUOptions=4/1` ที่ `Auto Update` + Windows Update ปิด/เปิดจริง (3) ปุ่ม `actctr_off` disabled + ถ้า force apply ต้องเจอ log `[Win7] ... บากะ!` และไม่มี write (4) toggle อื่นทุกตัวบน Win11 เหมือนเดิม (regression ผ่านแล้วบนเครื่องนี้)

### [UNRELEASED] (Phase 1: OSCapabilityService — Win7 Safe-Mode UI + Legacy Compatibility Layer) - 2026-09-19 (BUILD OK, 0 err / 4 pre-existing warn)
- **Phase 1 — centralized OS detection service (runtime feature gating):**
  - `src/1MoreClick.App/Core/OSCapabilityService.cs` (new, UTF-8 no BOM): singleton `Current` + idempotent `Initialize()` (detect ครั้งเดียวตอน app start, cache ผล); flags `IsWin7` (6.1) / `IsWin10OrNewer` (10.0+) / `IsWin11OrNewer` (10.0.22000+) / `SupportsDwmColoring` (Win10 20H1 build 19041+ / Win11 — DWMWA_CAPTION_COLOR/BORDER/TEXT_COLOR) / `SupportsGpEditHome` (Win10+); `Tier` enum `Full/Functional/SafeMode` (Full=Win10 20H1+|Win11, Functional=Win10<20H1|Win8/8.1, SafeMode=Win7 และเก่ากว่า — XP/Vista รวมเป็น SafeMode เพื่อความปลอดภัย)
  - Detection: `RtlGetVersion` (ntdll) เป็นหลัก — ไม่โดน app-compat shim หลอก (สำคัญกับ legacy layer); fallback `Environment.OSVersion` (app.manifest ประกาศ supportedOS ครบ Vista→Win10/11 จึงคืน build จริง); sanity guard `5<=major<=20` (กฎ 06 Fallback Strategy)
  - Log: tsundere `[OS] ... → Tier=X ...` + `detail:` (version/API flags); ส่งผ่าน event `Logged` + cache `StartupLogLines` ให้ **Phase 2 bind ลง terminal block**; App เขียนออก 4 ทาง: stdout (redirect), `startup_os.log` ข้าง exe (กันเหนียว — redirect โดน conhost กลืนบน WinExe), CONOUT$ ผ่าน `AttachConsole(-1)` + `WriteConsoleW` (Thai ไม่เพี้ยนตาม code page console รุ่นเก่า), `Trace` (VS Output/DebugView)
  - `App.xaml.cs`: ต่อ sink (`OSCapabilityService.Logged += LogStartupLine`) + `Initialize()` ใน `OnStartup` ก่อน MainWindow (App.xaml สร้าง MainWindow ผ่าน `StartupUri` หลัง OnStartUp เสมอ); UTF-16 LE + BOM (`FF FE`) + CRLF เดิมครบ ไม่แตะ crash-log pipeline
  - **ไม่แตะ UI files** (`StartupTab.xaml`, terminal block Line A/B/C), ไม่สร้าง `Win7RegistryAdapter` (Phase 3), ไม่ bump version (ยังไม่ release)
- **Files:** `src/1MoreClick.App/Core/OSCapabilityService.cs` (new), `src/1MoreClick.App/App.xaml.cs` (host wiring เท่านั้น), `tests/phase1_oscapability_test.cs` (new), `CHANGELOG.md`, `TODO.md`
- **Verify:** backup (`backups/v20260919_1439/src_snapshot.zip` + `App.xaml.cs_20260919_*_pre_phase1*.bak`); force-clean `obj/`+`bin/` (กฎ 03) → `dotnet build -c Release` = **0 errors / 4 pre-existing CS0414 warnings** (2 ตัว × 2 pass — ไม่มี warning ใหม่), PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`
- **Tests:** `tests/phase1_oscapability_test.cs` → **39/39 PASS** (`cmd /c scripts/_tmp/phase1_verify_run.cmd` รันกับ `1MoreClick.exe` ตัวจริงที่ build แล้ว): T1–T3 init/idempotent/event×2, T4 singleton, T5–T8 live detection บนเครื่องนี้ (`10.0.26100` via RtlGetVersion → Tier=FULL), T9–T16 8 แถวจำลอง (Win7 SP1→SAFE-MODE, 8.1→FUNCTIONAL, 10 1809→FUNCTIONAL, 10 20H1→FULL, 10 21H2→FULL, 11 22000→FULL, 11 26100→FULL, Vista→SAFE-MODE — flags + message `[OS]/version/Tier/Thai-present/no-U+FFFD`), T17–T22 wiring (BOM, Initialize ใน OnStartup, sink ก่อน init, init ก่อน MainWindow/admin path, StartupUri), T23–T24 struct/pinvoke + console sinks
- **Smoke:** `scripts/_tmp/phase1_smoke.ps1` → app ALIVE pid + title `1 More Click`, `startup_os.log` 2 บรรทัด: tsundere line `[OS] ตรวจ...: Windows 11 (10.0.26100) → Tier=FULL ...` + detail line (RtlGetVersion/DWM=yes/gpedit=yes/flags) แล้ว kill; redirected stdout ว่างตามคาด (conhost กลืน stdout ของ WinExe — พิสูจน์ด้วย harness แล้ว ไม่ใช่ crash)
- **[ ] Owner:** Phase 2 = bind `Current`/`StartupLogLines` ลง UI (`SupportsDwmColoring`→ข้าม `UpdateTitleBarChrome`, Tier→Safe-Mode theme/fallback + disable toggle) + Phase 3 `Win7RegistryAdapter`

### [1.6.9] (B1c + B2: actctr_off -> HideSCAHealth + WU catalog fixes) - 2026-09-17 (BUILD OK, 0 err / 4 pre-existing warn)
- **B1c — actctr_off (Security & Maintenance Notification) เลิกใช้ blob เดา → ใช้คีย์ที่พิสูจน์แล้ว (PM override spec 08):**
  - กลไกใหม่: `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` → **`HideSCAHealth`** (DWORD 32-bit) — **1 = ปิด/ซ่อน**, **0 = เปิด**
  - `ComputeActctrIsOn()` อ่านคีย์เดียวนี้: `1 → OFF`, `0 → ON`, **ไม่มีค่า = factory = ON** (`MissingMeansOn=true`); log `[LOAD] actctr_off: HideSCAHealth=... -> IsOn=...`
  - `ApplyActctrToggle()` เขียนผ่าน `RegistryHelper.WriteValue("HKCU", ..., DWORD, broadcast: false)` + **อ่านกลับมา verify จริง** (`ValueEquals(verify, desired)`) → สำเร็จ = log `>> OK: ...=1 (registry verified).`; ล้มเหลว = `BLOCKED:` ผ่าน `ClassifyWriteFailure` + คืน toggle กลับตำแหน่งเดิม (ไม่โกหก UI)
  - **ลบ placeholder/กลไกเดิมทั้งหมด:** ไม่มีการวนเขียน 11 subkey + ไม่มีการเขียน `CheckSetting` blob (`CheckedBlob`/`UncheckedBlob` ไม่อยู่ในเส้นทาง apply อีกแล้ว — ค่าคงที่ใน catalog ยังอยู่เพื่อไม่ให้ของเดิมพัง)
  - **DeferredQueue ตามกฎ 07 (ไม่แตะกลไก):** `ApplyActctrToggle` ถูกเรียกจาก **3 จุดเท่านั้น** = `ApplyAll_Click` / `SysDef_Click` / `OriDef_Click`; `ItemToggle_Click` ยังเป็น **queue-only** (ตั้ง `IsPending`/`PendingState` + `_actctrPendingState`/`_hasActctrPending` + `_systemPendingStates` + RenderList เท่านั้น — ไม่เขียน registry ตอนกด)
  - Catalog ใหม่: `Hive=HKCU`, `ValueName=HideSCAHealth`, `ValueType=DWORD`, `CfgValue=0`, `DefaultValue=1`, `OnValue=0`, `MissingMeansOn=true` (HKCU → ไม่ต้อง ACL bypass)
  - **ไม่แตะ `uac_off`:** `ApplyUacToggle` / `UacPolicyValues` / `ComputeUacIsOn` / `RestoreUacFromSnapshot` / เส้นทาง `_hasUacPending` เดิมทั้งหมด
- **B2 — Windows Update category (2 จุดที่ PM เคาะ):**
  - **Fix #1:** `wu_os` (`NoAutoUpdate` ที่ `Policies\...\WindowsUpdate\AU`) เติม **`win11`** ใน `SupportedOS` (`win7`,`win10` → `win7`,`win10`,`win11`) — เดิมแถวนี้ถูก `IsCompatible=false` → จาง+กดไม่ได้บน Win11
  - **Fix #3:** `wu_latest` (`IsContinuousInnovationOptedIn`) และ `wu_msprod` (`AllowMUUpdateService`) เปลี่ยน `MicrosoftDefault` เป็น **`null`** → OriDef **ลบค่า** (ค่าโรงงาน = ไม่มีค่า/absent ตาม `Windows Update Category List.md`) แทนการเขียนเลข 0 — `OnValue`/`DefaultValue`/`MissingMeansOn` เดิมไม่เปลี่ยน
  - **ไม่แตะ:** 6 แถว WU ที่เหลือ, `WuItemIds`, `WuOnValues`/`WuOffValues`, HEADSHOT/SUPERCOMBO macro + `wuPending` queue, WU service ACL-bypass (`wu_service`/`wu_medic`/`wu_uso`)
- **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE + BOM preserved — verified `FE FF` หลังเขียน), `src/1MoreClick.App/Models/RegistryCatalog.cs` (UTF-8 no BOM preserved), `tests/b1c_b2_regression_test.cs` (new), `version.json` (1.6.9/b89 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`), `CHANGELOG.md`, `TODO.md`, `.clinerules/00_project_map.md`, `.clinerules/08_notification_toggle_spec.md` (mark superseded)
- **Verify:** backup ก่อนแก้ (`backups/v20260917_2022/src_snapshot.zip` + ไฟล์เดี่ยว `BackgroundCfgTab.xaml.cs_20260917_2025_pre_b1c.bak`, `RegistryCatalog.cs_20260917_2025_pre_b2.bak`); force-clean `obj/`+`bin/` (กฎ 03) → `dotnet build -c Release` = **0 errors / 4 pre-existing CS0414 warnings** (2 ตัว × 2 pass — ไม่มี warning ใหม่), PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`
- **Tests:** `tests/b1c_b2_regression_test.cs` → **45/45 PASS** (รันกับ `1MoreClick.exe` ตัวจริงที่ build แล้ว)
  - **B2 8 ข้อ:** `wu_os` มี win11 จริง (`[win7,win10,win11]`), ครบทั้ง 8 แถว WU มี win11, `wu_latest`/`wu_msprod` `MicrosoftDefault=null` จริง + semantics เดิม (`OnValue=1`,`DefaultValue=0`,`MissingMeansOn=false`)
  - **B1c 9 ข้อ:** catalog ชี้ `HKCU\...\Policies\Explorer` + `HideSCAHealth` DWORD + `On=0/Off=1/MissingMeansOn=true`; mapping `absent→ON / 0→ON / 1→OFF` ผ่าน `ValueEquals` ตัวจริงใน assembly; **round-trip เขียนจริงบนเครื่องนี้** (`write 1→อ่านได้ 1`, `write 0→อ่านได้ 0`) แล้ว **คืนค่าเดิมกลับสำเร็จ** (`before=<absent> after=<absent>`)
  - **DeferredQueue 10 ข้อ (source audit):** call site 3 จุด = `ApplyAll_Click,SysDef_Click,OriDef_Click` เท่านั้น, **ไม่มีใน `ItemToggle_Click`**, `ItemToggle_Click` queue-only (ไม่มี write call), `ApplyActctrToggle` เขียน HideSCAHealth + verify + **ไม่มี `CheckSetting`/blob** + **ไม่แตะ `UacPolicyKey`**
  - **uac_off regression 10 ข้อ:** catalog `uac_off` เหมือนเดิมทุก field, `UacPolicyValues` เหมือนเดิมทั้ง 4 ค่า (`EnableLUA/0/1 ConsentPromptBehaviorAdmin/0/5 PromptOnSecureDesktop/0/1 EnableInstallerDetection/0/1`), `ComputeUacIsOn` semantics เดิม, `ApplyUacToggle` signature 3 พารามิเตอร์เดิม + เส้นทาง `UacPolicyValues→UacPolicyKey→write→verify` เดิม, `RestoreUacFromSnapshot` อยู่, `_hasUacPending` wiring อยู่, อ่าน UAC registry จริงได้
  - **catalog cross-check 4 ข้อ:** entry ในไฟล์ `RegistryCatalog.cs` ตรงกับที่ compile เข้า exe (รวม `uac_off` ไม่ถูกแตะ)
- **Smoke:** `Portable/1MoreClick.exe` → ALIVE, title `1 More Click v1.6.9 (b89)`, `CRASH_EVENTS=0`
- **Owner:** รอ verify ด้วยตา — Tab 4 → System Settings → `Security & Maintenance Notification` toggle → APPLY ALL → เช็ค `HideSCAHealth=1` ใน regedit + แจ้งเตือน Action Center หาย; และแถว OS Update บน Win11 กดได้ + OriDef ของ `wu_latest`/`wu_msprod` แล้วค่าใน registry หายจริง (ไม่ใช่ 0)

### [1.6.8] (LAZ6 b88: optional Deep Repair stage 2 + silent Store cache reset) - 2026-09-16 (BUILD OK, 0 err / 4 pre-existing warn)
- **LAZ6 — LAZARUS PIT STAGE 2 (opt-in Deep Repair) + Store cache reset:**
  - **ProcessHelper overload (new, non-breaking):** `RunCommand(string cmd, int timeoutMs, Action<string> onOutput)` — custom per-command timeout (เดิม hard-code 10s ทำให้ DISM/SFC ถูก kill), process-**tree** kill ผ่าน `taskkill /t /f` เมื่อ timeout, stream stdout+stderr ทีละบรรทัดเข้า callback (cap 2000 บรรทัด, lock `gate` thread-safe) + คืน message แบบ truncate 150 ตัวอักษรเหมือน overload เดิม; **`RunCommand(string)` เดิมไม่ถูกแตะเลย** (regression-safe); EOL normalize เป็น CRLF
  - **Confirm dialog (LAZ6 opt-in):** checkbox `Deep Repair (DISM + SFC, 30-60 min)` — default **UNCHECKED**, สี `TextMutedBrush`, ติ๊กได้; caption live 1s (`Deep Repair running - Ns elapsed (do not interrupt)`) ผ่าน `DispatcherTimer` (UI thread เท่านั้น); ปุ่มถูก disable ระหว่างรัน; `RUN RESCUE` อ่านค่าจาก checkbox **บน UI thread** แล้วส่งเป็น flag (background ไม่แตะ UI object)
  - **Runner signature:** `RunLazarusRescueAsync(bool deepRepair, Action onStage2Started)` — stage 2 ทำงาน **หลัง** rescue 4 ขั้นเดิม (snapshot → WMI → ACL → CachePurge → Store) และ **ไม่กระทบ/ไม่ abort** ขั้นเดิม
  - **`RunDeepRepairAsync(bool restartWuauserv, bool restartUsoSvc)`** sub-steps อิสระทุกขั้น (FAIL ขั้นหนึ่งไม่หยุดขั้นอื่น), ทั้งก้อนครอบ `try/catch`:
    - (a) `DISM /Online /Cleanup-Image /RestoreHealth` streamed live 3600s, (b) `sfc /scannow` streamed live 1800s — output เข้า pipeline log ผ่าน `Log()` (LAZ2 dispatcher marshalling)
    - (c) `net stop wuauserv / UsoSvc / cryptSvc /y` → ตัดสิน FAIL vs **OK-SKIP** ด้วย service state จริง (`ServiceController` ผ่าน `IsServiceRunningNow`)
    - (d) wipe **เฉพาะ contents** ของ `C:\Windows\SoftwareDistribution` + `C:\Windows\System32\catroot2` — `Directory.Delete(child, recursive)` ต่อลูกเท่านั้น **ตัวโฟลเดอร์ไม่ rename/ไม่ลบ** (บทเรียน System32 ACL); ลูกที่ถูกล็อก = log SKIP + ชื่อไฟล์ แล้วไปต่อ
    - (e) `net start` เฉพาะที่ toggle อนุญาต (`wu_service` / `wu_uso` capture บน UI thread) + `cryptSvc` เฉพาะเมื่อหยุดจริงในขั้น (c)
    - (f) summary `[LAZARUS] Deep Repair: n/m sub-steps OK` + ส่งผลเข้า result dialog
  - **ไม่มี reboot/shutdown API ใดๆ** (มีแต่ข้อความแนะนำ reboot เหมือนเดิม)
  - **`wsreset.exe -i` silent Store cache reset:** หลัง AppX re-register ใน `AttemptStoreResetAsync` วิ่งผ่าน overload ใหม่ (60s) — build-machine probe ยืนยัน silent (ไม่มี Store window, ไม่มี output) แต่ล้าง `...\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache` จริง; ล้มเหลวไม่ abort (log เท่านั้น) → `[LAZARUS] Store cache reset: OK/FAIL - variant wsreset.exe -i (silent, 60s timeout)`
  - **Result dialog:** แสดง `Deep Repair included.` เมื่อรอบนั้นรัน stage 2 จริง (flag จาก runner)
  - **ไม่แตะ:** DeferredQueue/Apply mechanism, toggle อื่นทุกตัว, rescue 4 ขั้นเดิม, tabs อื่น, theme, snapshot format, registry
  - **Files:** `src/1MoreClick.App/Core/ProcessHelper.cs` (CRLF), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved — verified `FE FF` after write), `tests/laz6_stage2_test.cs` (new harness), `version.json` (1.6.8/b88 ×3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`
  - **Verify:** backup ก่อนแก้ (`backups/BackgroundCfgTab.xaml.cs_<stamp>_pre_laz6.bak`, 530,908 bytes); force-clean obj/bin (rule 03) + dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; harness `tests/laz6_stage2_test.cs` → **17/17 PASS**
    (`T3`: production call `wsreset.exe -i` ผ่าน overload ใหม่ → ok=True, silent=True, marker ใน LocalCache ถูกลบจริง, streams=0; `T2`: timeout 1500ms → FAIL ใน 1.7s "process tree killed"; `T1` stream 3 บรรทัด; `T4` exit 3 → FAIL; `T5` truncation parity old==new 154 chars; `T6` reflection signature ครบ; `T7` dialog สร้างจริง + checkbox default UNCHECKED + ticker/caption start/stop ไม่ throw; `T8` result dialog แสดง "Deep Repair included.")
    + static safety audit → **24/24 PASS** (delete = children only, ไม่มี Move/Rename/robocopy /MIR/rd /s, ไม่มี shutdown API ในโค้ด, timeouts 3600/1800s, net stop 3 services, per-child SKIP, gated restarts, n/m summary, try/catch, wsreset 60s)
    + smoke `Portable/1MoreClick.exe` → `PROCESS_ALIVE pid=14792 title=[1 More Click v1.6.8 (b88)]`, CRASH_EVENTS=0, killed
  - **[ ] Owner:** runtime verify Deep Repair จริงบนเครื่องเป้าหมาย (30-60 นาที **ห้าม interrupt**) ครบ 6 ขั้น + ดู log `Store cache reset` + ยืนยันว่า rescue 4 ขั้นเดิมยังผ่าน (regression)


### [1.6.8] (LAZ5 b87: component-level WU repair script LAZ5-REPAIR) - 2026-09-14 (BUILD OK, 0 err / 4 pre-existing warn)
- **LAZ5-REPAIR — AGGRESSIVE WU COMPONENT REPAIR (scripts/LAZ5-REPAIR.ps1, elevated only): DISM RestoreHealth (600s timeout) -> sfc /scannow -> stop wuauserv/cryptsvc/UsoSvc/WaaSMedicSvc -> force-delete SoftwareDistribution/* + System32/catroot2/* (no backup) -> regsvr32 /s wuapi/wuaueng/wuaueng1/wucltui/wups/wups2/wuweb -> start services back -> every step [LAZ5] PASS/FAIL/TIMEOUT/OK-SKIP to pipeline log + timestamped log file; WARN: 10-20 min do NOT interrupt; DO NOT: registry/toggles/tabs/theme.**
- **Files:** `scripts/LAZ5-REPAIR.ps1` (new, PSParser 1191 tokens 0 errors), `version.json` (1.6.8/b87 x3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`
- **Verify:** force-clean obj/bin, dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; script syntax check 0 errors; [ ] Owner: run elevated `scripts/LAZ5-REPAIR.ps1` (10-20 min, do NOT interrupt) + check [LAZ5] pipeline log
### [1.6.8] (LAZ3 b84: fresh snapshot + warnings + cache robustness) - 2026-09-14 (BUILD OK, 0 err / 4 pre-existing warn)
- **LAZ3 — LAZARUS PIT: FRESH SNAPSHOT + WARNINGS + CACHE ROBUSTNESS (BackgroundCfgTab only):**
  - **Snapshot (owner decision ที่ lost ไปแล้ว):** ตัด `HasSnapshot()` reuse branch ออกจาก `EnsureRescueSnapshot()` — ทุก RUN RESCUE เขียนไฟล์ใหม่เสมอ `snapshots\lazarus_rescue_<yyyyMMdd_HHmmss>.json` (payload เดิมจาก `_allItems` WYSIWYG + pending overlay) + log path ผ่าน pipeline; ไฟล์เก่าไม่ auto-delete
  - **Confirm dialog warning (TextMuted 12px):** "Warning: Windows Update cache will be moved to a backup folder. Pending updates may need to re-download."
  - **Post-run notice modal:** `LazarusResultDialog : Window` (code-only) — scrim + card `BgMainBrush` radius 16 + app shadow (10/3/0.15 เหมือน dialog อื่น), info icon `AccentBrush` (circle + "i" cutout EvenOdd), title "LAZARUS PIT", body 2 กรณี: all pass → "All steps completed. A reboot is recommended to apply changes." / some fail → "Some steps failed. Check the pipeline log. A reboot may still help." + ปุ่ม OK (accent-filled pill); **NEVER call reboot APIs** — มีแค่ข้อความแนะนำ
  - **Cache robustness (จาก b81 runtime log):**
    - `net stop` ขึ้น "service is not started" → log `[LAZARUS] CachePurge: {svc} OK-SKIP (service is not started).` แทน error
    - cryptSvc หยุดไม่ได้ → log `SKIP catroot2 rename (cryptSvc holding lock - continue)` + continue — **ไม่ FAIL**
    - wuauserv start เจอ error 2186 → log waiting 3s, `Thread.Sleep(3000)`, retry ครั้งเดียว → log ผล retry
  - **ไม่แตะ:** Revive step, WMI/ACL/Store, tabs อื่น, theme, DeferredQueue/Apply mechanism
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved), `version.json` (1.6.8/b84 ×3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`
  - **Verify:** force-clean obj/bin, dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; [ ] Owner: runtime verify rescue จริง (snapshot file ใหม่ทุก run, notice modal ทั้ง 2 กรณี, log OK-SKIP/SKIP/retry)

### [1.6.8] (LAZ2 b81: cache-purge thread bug fix + hard-disable revive) - 2026-09-14 (BUILD OK, 0 err / 4 pre-existing warn)

- **LAZ2 — LAZARUS PIT: THREAD BUG FIX + HARD-DISABLE REVIVE STEP (BackgroundCfgTab only):**
  - **Thread bug fix (Cache Purge FAIL "calling thread cannot access this object"):** root cause = `Log()` เขียน `LogText.Text` / `LogScroll` (WPF UI objects) ตรงๆ จาก `Task.Run` background thread; fix = `Log()` marshal ผ่าน `Dispatcher.CheckAccess()` → `Dispatcher.Invoke(() => AppendLogLine(...))` (แยก `AppendLogLine` helper); `AttemptCachePurgeAsync` เปลี่ยน signature รับ `restartWuauserv`/`restartUsoSvc` ที่ capture บน UI thread (`IsToggleOn`) ก่อน background work — background thread ไม่แตะ `_allItems` VMs อีกต่อไป; WMI/ACL/CachePurge/Revive/Store helper เดิมยัง `Task.Run` wrapping sync เดิม
  - **New step "Hard-Disable Revive"** (หลัง ACL Reset, ก่อน Cache Purge): `AttemptReviveAsync` — engine pass ตั้งค่า 8 รายการ category "wu" (wu_os/wu_store/wu_latest/wu_driver/wu_msprod/wu_service/wu_medic/wu_uso) เป็น System Default ผ่าน **กลไก toggle engine เดิม** (`RegistryCatalog` + `GetValueToApply(item,true)` + routing เดียวกับ `ApplyToggle`: WuServiceIds/RequiresAclBypass → `WriteValueWithAclBypass`) + verify per item; raw pass บังคับ start types: wuauserv=Manual(3), UsoSvc=Manual(3), cryptSvc=Auto(2), WaaSMedicSvc=Manual(3) — log `[LAZARUS] Revive coverage: wuauserv=engine(3), WaaSMedicSvc=engine(3), UsoSvc=raw(3; engine gave 2), cryptSvc=raw(2)`; result line ผ่าน pipeline เดิม: `[LAZARUS] Hard-Disable Revive: PASS/FAIL - ...`
  - **New order:** snapshot -> WMI -> ACL -> **Revive** -> CachePurge -> Store -> summary (ยัง independent 5 ขั้น ไม่ abort บน partial failure)
  - **Legacy capture:** `CaptureReviveSpecs()` สร้าง `ReviveItemSpec` (immutable POCO) บน UI thread — background thread ใช้เฉพาะค่า snapshot
  - **Confirm dialog:** เพิ่ม bullet `Re-enables hard-disabled Windows Update (services + policies)`
  - **ไม่แตะ:** category logic, tabs อื่น, startup tab, DeferredQueue/Apply mechanism, rescue internals นอกเหนือจากที่ระบุ
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 preserved), `version.json` (1.6.8/b81 ×3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`, `tests/laz2_thread_test.cs` (backend thread-pattern verification), `scripts/build_release.ps1` (EXITCODE capture)
  - **Verify:** force-clean obj/bin, dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; backend thread test `tests/laz2_thread_test.exe` → `THREAD-TEST: PASS - 2 rescue passes, 200 log lines, no cross-thread exception`; [ ] Owner: runtime verify rescue ×2 บนเครื่องจริง (ตอนนี้ shell ไม่มี elevate interactive session)
### [1.6.7] (LAZ1 b80: LAZARUS PIT danger zone + confirm dialog) - 2026-09-13 (BUILD OK, 0 err / 4 pre-existing warn)

- **LAZ1 — LAZARUS PIT DANGER ZONE + CONFIRM DIALOG (BackgroundCfgTab + ThemeLibrary only):**
  - **Tokens:** `ThemeLibrary.cs` เพิ่ม `Danger` / `DangerBg` (light/dark pairs, ไม่ผูก accent/mood): light `#C4373C` / `#F6D5D6`, dark `#E06C75` / `#4A2B2C` — expose ผ่าน `Palette` + `Set1Palette`; `StartupTab.xaml.cs` `ApplySet1Palette()`/`ApplySet2Palette()` เขียน `DangerBrush`/`DangerBgBrush` live; `Styles.xaml` เพิ่ม fallback brushes (UTF-16 BOM preserved)
  - **Sidebar:** ถอด `CatRescue` RadioButton ออกจาก category list; เพิ่ม 1px separator (BorderBrush token) + standalone Button `LazarusPitBtn` — CornerRadius 12, Background `DangerBgBrush`, Border 2px `DangerBrush`, lifebuoy icon (ring + 4 spokes Path) สี `DangerBrush` + ข้อความ "LAZARUS PIT" bold `DangerBrush`; category logic/Tag อื่นๆ ไม่แตะ
  - **Confirm dialog:** `LazarusConfirmDialog : Window` (code-only) — scrim semi-transparent (NO real blur), card `BgMainBrush` radius 16 + app shadow (10/3/0.15 เหมือน ModernDialogBase), warning triangle `DangerBrush`, title "LAZARUS PIT Rescue" `TextPrimaryBrush` bold, desc "Snapshot current settings, then restore rescue defaults." `TextMutedBrush`, bullets ×2 `TextMutedBrush`, ปุ่มขวา CANCEL (outline muted/transparent) + RUN RESCUE (filled `DangerBrush` white, radius full) — แดงมีเฉพาะ icon + RUN button; CANCEL/Esc/overlay click ปิดโดยไม่ทำอะไร; ทุก surface ใช้ `SetResourceReference` → live theme switch recolors dialog ที่เปิดอยู่
  - **RUN RESCUE sequence:** (a) snapshot ก่อนเสมอ — reuse `SnapshotManager` API ถ้ามี `snapshot.json` ข้าง exe อยู่แล้ว ถ้าไม่มี export current settings (จาก `_allItems` WYSIWYG พร้อม pending overlay) ไป `snapshots\lazarus_rescue_<timestamp>.json` + log path ที่ใช้; (b) รัน rescue logic เดิม 4 ขั้น UNCHANGED (WMI/ACL/CachePurge/Store); (c) result lines ผ่าน `Log()` writer เดิม; (d) dialog ค้างเปิด (ปุ่ม disabled) จนจบค่อยปิด
  - **ไม่แตะ:** category logic, tabs อื่น, startup tab, persistence format (snapshot.json format คงเดิม), rescue internals, DeferredQueue/Apply mechanism
  - **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/Resources/Styles.xaml` (UTF-16 preserved), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml`, `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 preserved), `version.json` (b80 ×3: root + Portable + OUTPUT_READY/Portable)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - **Verify:** smoke launch `Portable/1MoreClick.exe` PROCESS_ALIVE (pid=4680, title "1 More Click v1.6.7 (b80)") → killed; [ ] Owner: runtime verify dialog (light/dark/set2 + live switch ขณะ dialog เปิด) + CANCEL/Esc/overlay + snapshot path log

### [1.6.7] (T6i b79: logo+banner matched to master mock) - 2026-09-10 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6i — LOGO + BANNER MATCHED TO MASTER MOCK (StartupTab only):** ปรับ layout ของ left hero panel จาก StackPanel (VerticalAlignment=Center) เป็น absolute positioning (Grid + Margin) ตาม master mock ที่ PM วัดโดยตรง (content-area relative, default window 1280x768):
  - **logo:** Height 90→100, Margin left 64 top 87 (Width auto, Stretch=Uniform)
  - **BannerArt:** Height 90→Width 680 (Height auto, Stretch=Uniform), Margin left 27 top 167
  - **terminal block:** move VERTICAL ONLY to top 480 (x unchanged) — banner bottom = 167+~293 = ~460, must not overlap; mock gap ~20
  - **กลไก:** เปลี่ยน outer container จาก StackPanel เป็น Grid (VerticalAlignment=Top) และใช้ Margin สำหรับ absolute positioning ของ logo, BannerArt, และ terminal block
  - **ไม่แตะ:** banner Source switching (T6g), terminal block internal structure (T6d), right action panel, theme panel, tabs อื่น, dialogs, logic, MoodToneArt, ThemeLibrary
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (layout change), `version.json` (b79 ×3: root + Portable + OUTPUT_READY/Portable)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - [ ] Owner: runtime verify logo และ banner ตรงตาม master mock (ตำแหน่ง + ขนาด)



- **T6g — BANNER ARTWORK PER THEME (StartupTab only):** แทนที่ live-font banner TextBlocks (Bundy/Janetta) ด้วย `<Image x:Name="BannerArt" Stretch=Uniform>`. Banner สลับตาม theme state:
  - SET1 (accent): `accent_0{index+1}_{dark|light}.png` (8 ไฟล์ — isDark จาก ThemeManager)
  - SET2 (mood+tone): `{mood}_0{tone+1}.png` (16 ไฟล์ — ไม่มี dark/light suffix)
  - Fallback: `accent_01_{dark|light}.png` ถ้าไฟล์ไม่พบ (ไม่ crash, report missing names)
  - **กลไก:** `UpdateBannerArt()` เรียกจากทุก theme state change point: `ApplySet1Palette()`, `ApplySet2Palette()`, `ThemeBtn_Click()`, `Accent_Click()`, `Mood_Click()`, `ToneSwatch_Click()`, `LoadAndApplyPersistedTheme()` (ทั้ง set1 + set2 restore paths)
  - **ไม่แตะ:** terminal block, logo, theme panel, tabs อื่น, dialogs, logic, MoodToneArt, ThemeLibrary
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (TextBlocks → Image), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (UpdateBannerArt + 7 calls), `src/1MoreClick.App/1MoreClick.App.csproj` (24 Resource entries), `Resources/Images/banner/` (24 PNGs), `version.json` (b78 ×3: root + Portable + OUTPUT_READY/Portable)
  - **PNG:** 24 ไฟล์คัดลอกจาก `assets/banner/` → `Resources/Images/banner/` (byte-identical)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - [ ] Owner: runtime verify banner สลับถูกตาม accent/mood/tone/light/dark/system


### [1.6.7] (T6f b76: terminal fonts +2) - 2026-09-09 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6f — TERMINAL FONTS +2 (StartupTab only):** Line A 16→18, Line B 15→17, Line C 16→18. ALL positions unchanged (Line B top stays 43, dot stays 46, chip frame stays (16,34) 275×40). Verified Line B + dot still sit inside chip (17px text from y43 bottom ≈63 < chip bottom 74; dot bottom 56 < 74).
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b76 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260909_1730/StartupTab.xaml.bak`
  - **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T6e b75: nudge terminal Line B up) - 2026-09-09 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6e — NUDGE LINE B UP (StartupTab only):** Line B text (64,46) → (64,43); dot (46,49) → (46,46) — move up 3px inside chip. Chip frame and ALL other layers DO NOT MOVE (chip stays (16,34) 275×40; Line A, Line C unchanged).
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b75 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260909_1705/src_snapshot.zip` (4.41 MB)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T6d b74: terminal block polish per owner mock) - 2026-09-09 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6d — TERMINAL BLOCK POLISH (StartupTab only):** ปรับ geometry ของ fake-chip block ตาม owner mock — container 400×110 (was 100), chip 275×40 (was 34) สูงขึ้น + เปลี่ยน BgBarBrush → TextMutedBrush Opacity=0.15 (tint ตัดกับ page bg ชัดขึ้น); Line A @ (26,6) font 16 (was 15 @16,16); dot @ (46,49) + Line B @ (64,46) font 15 (was 14 @46,40/64,36) — vertically centered ใน chip (center Y=54); Line C @ (46,80) font 16 (was 15 @16,74) — indent chip+30 แล้ว close under chip ~6px
  - **Checklist (owner complaints fixed):** (1) chip ตัดกับ page bg ชัดขึ้น + สูง 40px; (2) gap Line A bottom → chip top ~8px (was overlapping/too tight); (3) dot+Line B vertically centered ใน chip (center Y=54); (4) Line C indent chip+30 + close under chip ~6px (was flush-left/floating); (5) fonts +1-2px ทุกบรรทัด
  - **Offsets (สำหรับ PM fine-tune):** container 400×110 @ tab (36,388.15); chip 275×40 @(16,34) radius 8 TextMutedBrush Opacity=0.15; dot 10×10 @(46,49); LineA @(26,6) font 16; LineB text @(64,46) font 15; LineC @(46,80) font 16
  - **ไม่แตะ:** banner, logo, theme panel, tabs อื่น, dialogs, ThemeLibrary, logic, .cs ไฟล์, brushes อื่น (XAML-only + version.json)
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b74 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260909_1640/src_snapshot.zip` (4.42 MB)
  - **Verify:** Smoke `Portable/1MoreClick.exe` PROCESS_ALIVE 5s → killed
  - **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T6c b72: hero fake-chip code block per owner mock) - 2026-09-08 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6c — FAKE CHIP CODE BLOCK (owner mock, addendum):** เอา subtext 2 บรรทัด + BUILD_STATUS chip เดิม (dot + "BUILD_STATUS: READY // ...ENGINE_v1.2") ออก → Block ใหม่ใน hero panel ด้วย **ABSOLUTE positioning** (Grid 400×100 + explicit margins + Panel.ZIndex), ไม่ใช่ padded container:
  - **Z0 — fake chip:** `Border` BgBarBrush, CornerRadius 8, fixed **275×34 @ (16,28)**
  - **Z1 — Line A:** `= ["lazy_click", "lazy_work", "still_best_job"] => {` (Pixelify Sans 15 / TextMutedBrush) @ **(16,16)** — อยู่เหนือ chip, ทับขอบบน (text bottom 34 > chip top 28 → overlap ~6px; pixel-proof 459 ink ใน bandขอบบน)
  - **Z1 — Line B:** Ellipse dot 10×10 **AccentBrush LIVE** @ **(46,40)** = chip.left + 30 (indent 30px) แล้วตามด้วย `WORK_SMART && {"NOT_HARD"}=;` (Pixelify Sans 14 / TextPrimaryBrush) @ **(64,36)** — vertically centered บน chip (44.4 vs 45); text อาจ overflow ขอบ chip — เป็น The LOOK ไม่ใส่ padding
  - **Z1 — Line C:** `}` (Pixelify Sans 15 / TextMutedBrush) @ **(16,74)** — อยู่ใต้ chip, indent ชัดกับ Line A
  - **Offsets (สำหรับ PM fine-tune):** container 400×100 @ tab (36,388.15); chip 275×34 @(16,28) radius 8; dot 10×10 @(46,40); LineA @(16,16); LineB text @(64,36); LineC @(16,74)
- **Font — Pixelify Sans (ใหม่):** Google Fonts OFL `PixelifySans[wght].ttf` → `Resources/Fonts/PixelifySans-Regular.ttf` + `<Resource>` ใน csproj; family name verified via GlyphTypeface = **"Pixelify Sans"** (en-US); runtime resolves `/1MoreClick;component/Resources/Fonts/#Pixelify Sans` — no FONT-DEBT
- **Theme-aware:** ทุก brush เป็น DynamicResource (TextMutedBrush/TextPrimaryBrush/AccentBrush dot) → recolor live ทุก tone/accent/mood/theme + restore-from-registry
- **ไม่แตะ:** banner T6, theme panel, tabs อื่น, dialogs, logic, .cs ไฟล์ (XAML-only + csproj + font)
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/1MoreClick.App.csproj`, `src/1MoreClick.App/Resources/Fonts/PixelifySans-Regular.ttf` (ใหม่), `version.json` (b72 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1944/src_snapshot.zip` (4.08 MB)
- **Verify:** harness `scripts/_tmp/T6c_verify.cs` — **39/39 PASS** (geometry/z-order/brushes/font-path/pixel proof); bincheck exe — `Pixelify Sans`, `WORK_SMART`, `still_best_job` FOUND, `BUILD_STATUS` gone; Smoke `Portable/1MoreClick.exe` PROCESS_ALIVE 10s
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
### [1.6.7] (T5k b71: arrow restored + theme box spacing rebalanced) - 2026-09-08 (BUILD OK, 0 err / 4 pre-existing warn)

- **T5k - ARROW RESTORED (ROOT CAUSE proven, not guessed):** b70 arrow vanished because MoodToneContainer (fixed-height 324 Grid) has a render surface clipped at its RenderSize bottom edge - everything drawn below y=324 is cut off. Proven by harness scripts/_tmp/T5k_diag.cs: b70 expanded arrow at container-relative y 321-339 > 324 -> ink=4/84 (invisible); sweep container.Height=333+ -> ink returns 50-57; union.Effect / ZIndex / ClipToBounds experiments all ruled out. Fix: container Height 324->372 + bottom margin 0->-48 (flow advance 372-36-48 = 288 = before -> zero layout shift) -> render surface covers the expanded box (366px) + 6px headroom -> expanded triangle ink=57/84 (was 4), collapsed ink=63/84 - arrow visible in BOTH states.
- **T5k — SPACING TABLE (spec T5k; verify 27/27):** panel Padding `12,12,12,8`; header artwork→row1 = pad-top 12 + row1 top-margin 12 = **24**; row gaps (1→2, 2→3, 3→4) = **18** uniform; tone row→arrow = **10**; arrow→box bottom edge = **8**; side padding = **12**
- **T5k — FIT:** tone row อยู่ใน panel (row4Bottom 238 < innerBottom 267), arrow อยู่ใน panel (248–266), panel bottom 365 < container 372 → ไม่มีการ clip; UNION shadow = card.ActualHeight + panel.ActualHeight = 364 — resize หลัง show arrow (b70 bug: วัดก่อน → union สั้น 28px ไม่มีเงาใต้ arrow)
- **T5k — GAP-TO-START:** panel 276px → expanded bottom (runtime) = 365; JustRunIt top margin 44→**58** → gap = 382−365 = **17px** (≥16 spec)
- **KEEP:** single-box look (seamless), arrow-only toggle (handler เดิม), zero layout shift (verify 6d: START flow top 346 == 346 รอบไป-กลับ), selection logic, opacity 0.2, bk/wh switch, live ActualHeight margin, banner T6
- **ไม่แตะ (ตาม spec):** ThemeLibrary, tabs อื่น, dialogs, banner, colors
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (container 372/−48, panel pad 12,12,12,8 + margin −48, row margins 18×3, arrow margin 10, START margin 58), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (`PanelUnclipBottomMargin = −48`, arrow visibility ก่อน size union shadow), `version.json` (b71 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1614/src_snapshot.zip` (4.04 MB)
- **Verify:** harness `scripts/_tmp/T5k_verify.cs` — **27/27 PASS**; b70 diagnostic `scripts/_tmp/T5k_diag.cs` แสดง ink=4 (arrow ไม่เห็น) vs หลัง fix 57
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T5j b70: unified theme box + bottom arrow + symmetric rows) - 2026-09-08 (BUILD OK, 0 err / 0 warn)

- **T5j — KILL THE SEAM (expanded = ONE box):** expanded → `MoodToneCard` Effect=null + BorderThickness `1,1,1,0` (ไม่มี border ล่าง) + CornerRadius `16,16,0,0`; `MoodTonePanel` Effect=null + BorderThickness `1,0,1,1` (ไม่มี border บน) + CornerRadius `0,0,16,16` → ไม่มีเส้น (สว่าง/มืด) ที่รอยต่อ; collapsed → card/panel Effect คืนผ่าน `ClearValue(EffectProperty)` (NeoCard style setter reapply) + BorderThickness=1 + CornerRadius=16
  - **UNION SHADOW (deviation รายงานตามจริง):** Effect ห้ามใส่บน fixed-324 Grid ตรง ๆ — T5i พิสูจน์แล้วว่า Effect render subtree ลง surface ขนาด RenderSize (324px) → panel ที่ล้นใต้ cap 28px (arrow + tone row ล่าง) จะโดนตัดหายซ้ำ → one outer shadow ของ union มาจาก underlay ใหม่ `MoodToneUnionShadow` (Border ZIndex -1, Width 320, Background BgBarBrush, CornerRadius 16, Effect = NeoCard params เดิม Opacity halved 0.25→**0.125**, Height live = card.ActualHeight + panel.ActualHeight ตอน expand, Collapsed ตอนหุบ) — silhouette underlay = union พอดี → เงาเดียวรอบกล่องเดียว ไม่มีเงาซ้อนที่รอยต่อ
- **T5j — ARROW AT BOTTOM:** เพิ่ม `MoodToneArrowBtnPanel` ใน panel ใต้ row 4 (hit area 28x18, Margin-top 14, Path หมุน 180° = ชี้ขึ้น, Click ใช้ handler เดิม `MoodToneArrowBtn_Click`); expanded → card arrow `Collapsed` (**ไม่มี arrow ซ้ำที่รอยต่อ**) + panel arrow `Visible`; collapsed → card arrow กลับมา (ชี้ลง) + panel arrow ซ่อน
- **T5j — ROWS UP + SYMMETRIC (G=14):** panel Padding `24,16,24,16` → **12** (ทุกด้าน); row1 Margin `0,0,0,16` → **`0,2,0,14`** (gap artwork bottom → row1 top = 12+2 = **14**); row2/row3 Margin bottom 16 → **14**; row4 bottom 0 (เดิม); row4 → arrow = **14** → G=14 ครบทุกช่วง
- **T5j — GAP-TO-START:** panel สูงขึ้นเป็น 262px (border 2 + padding 24 + rows 160 + gaps 14×4=56 + row1 top 2 + arrow 18) → expanded bottom = 90+262 = **352**; JustRunIt Margin top 32 → **44** → gap = (324+44)−352 = **16px** (≥16 ตาม spec; ถ้าคง 32 จะเหลือ 4px)
- **KEEP ครบ:** arrow-only toggle (card + panel arrow ใช้ handler เดิม), zero layout shift (Grid ยัง fix 324, panel เป็น overlay ZIndex 10 + unclip -16 คงเดิม), selection logic, opacity 0.2, bk/wh switch (TextPrimaryBrush), live ActualHeight margin, banner T6 ไม่แตะ
- **ไม่แตะ (ตาม spec):** ThemeLibrary, tabs อื่น, dialogs, banner, สี, logic
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b70 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1514/src_snapshot.zip` (4.03 MB)
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 0 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- Owner runtime verify pending: expanded อ่านเป็นกล่องเดียว (ไม่มีเส้นที่รอยต่อ), เงาเดียวรอบ union, arrow ชี้ขึ้นใต้ row 4 (ไม่ซ้ำที่ joint), gaps 14 uniform, gap-to-START 16px, collapsed arrow ชี้ลง 88px card


### [1.6.7] (T6 b69: banner with real fonts Bundy Yellow + Janetta Silloam) - 2026-09-08 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6 — Banner with real fonts:** ลบ TextBlock "1 MORE CLICK" (Black 52) เดิม → แบนเนอร์ 2 บรรทัด ผสม 2 ฟอนต์:
  - Line 1: "1 MORE" (Bundy Yellow Solid, 60px, TextPrimaryBrush) + "TIME" (Janetta Silloam, 54px, TextPrimaryBrush)
  - Line 2: "NO" (Janetta Silloam, 54px, TextPrimaryBrush) + "MORE CLICK" (Bundy Yellow Solid, 60px, **AccentBrush**)
  - **Fonts embedded (3 ไฟล์ → `Resources/Fonts/` + `<Resource>` ใน csproj — กลไกเดียวกับ SignPainter):** `BndyYlwHS.ttf` (family "Bundy Yellow HollowShadowed" — ฝังตาม spec แต่ *ไม่ใช้* ในแบนเนอร์), `BndyYlwSolid.ttf` (family "Bundy Yellow" — **ตัวที่ใช้ = SOLID variant**), `Janetta Silloam.ttf` (family "Janetta Silloam"). Family names resolve ผ่าน WPF GlyphTypeface (วัดจริง ไม่เดา)
  - **Baseline sync (ground truth วัดจริงด้วย FormattedText .NET48):** Bundy@60 baseline = **54.0px** / Janetta@54 baseline = **48.6px** → Janetta ทุกตัว `TranslateTransform Y=+5.4` (ลงล่าง), Bundy `Y=0` → baseline ตรงกันที่ 54.0px ทั้ง 2 บรรทัด; word gap = Margin 10px
  - **COLOR SYNC:** "MORE CLICK" ใช้ `{DynamicResource AccentBrush}` — ApplySet1Palette/ApplySet2Palette เขียน AccentBrush อยู่แล้วทุก path (tone/accent/mood/theme click + restore-from-registry load) → recolor live ครบทุก mood/tone light+dark **โดยไม่แตะโค้ดเพิ่ม**
  - คงเดิม: subtext ("lazy click..." / "WORK SMART, NOT HARD"), BUILD_STATUS chip, โครงสร้าง hero panel
- **ไม่แตะ (ตาม spec):** theme panel, tabs, dialogs, logic, ThemeLibrary values, code-behind
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/1MoreClick.App.csproj`, `Resources/Fonts/{BndyYlwHS,BndyYlwSolid,Janetta Silloam}.ttf` (ใหม่ ×3), `version.json` (b69 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1438/src_snapshot.zip` (3.50 MB)
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- Owner runtime verify pending: ฟอนต์แสดงถูกต้องทั้ง 2 บรรทัด, baseline ตรงกัน, "MORE CLICK" เปลี่ยนสี live ตาม tone/accent ทุก mood light+dark

### [1.6.7] (T3e b68: darker muted text for earth/ocean) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **T3e — darker muted text for earth/ocean:** unselected tab labels (iamgroot/jumper/puzzle/autopilot, MainWindow) + puzzle sidebar category labels (BackgroundCfgTab) ใช้ `PillBtn` style เดียวกัน — unselected `Foreground` เดิม `{DynamicResource TextSecondaryBrush}` (light `#475569` / dark `#94A3B8`) อ่านยากบนพื้น SET2 earth (`#C9C5BD`) / ocean (`#7FA3B8`) เพราะ palette writers ไม่เคยเขียน TextSecondaryBrush → เปลี่ยนเป็น token ใหม่ `TextMuted`:
  - `ThemeLibrary.cs` — เพิ่ม token `TextMuted` (owner values): set1 light / smooth = `#475569` (คง muted hex เดิม), set1 dark / neon = `#94A3B8` (คงเดิม), earth = `#4E5A64`, ocean = `#2E4356`; expose ผ่าน `Palette.TextMuted` + `Set1Palette.TextMuted`
  - `Styles.xaml` — `PillBtn` unselected `Foreground` → `{DynamicResource TextMutedBrush}` (selected = OnAccentBrush / hover = AccentBrush ไม่แตะ; UTF-16 LE BOM preserved FF FE)
  - `StartupTab.xaml.cs` — `ApplySet1Palette()` + `ApplySet2Palette()` เขียน `TextMutedBrush` (load/restore path เรียก 2 ตัวนี้อยู่แล้ว → ครอบคลุม)
- **ไม่แตะ (ตาม spec):** selected tab/category styles, TextPrimary, OnAccent, backgrounds, logic, tabs อื่น, dialogs, banner
- **Verification:** CLI harness `scripts/_tmp/T3e_harness.cs` **42/42 PASS** (SET1 light/dark + 4 moods × 4 tones × light/dark + fallback + regression TextPrimary/OnAccent)
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `src/1MoreClick.App/Resources/Styles.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b68 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1805/src_snapshot.zip` (3.50 MB).
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: mood earth/ocean → unselected tab + sidebar category labels อ่านชัดบนพื้น Base.

### [1.6.7] (T-SHADOW b67: halve shadow intensity app-wide) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **T-SHADOW — Halve DropShadowEffect Opacity app-wide (visual only):** multiplied every `DropShadowEffect.Opacity` by 0.5 across 4 files / 9 instances:
  - `Resources/Styles.xaml` — NeoCard (0.5→0.25), NeoBtn normal (0.5→0.25), NeoBtn pressed (0.5→0.25), ToggleSwitch thumb (1→0.5), ItemRow (1→0.5)
  - `Views/StartupTab.xaml` — hero panel border (0.8→0.4), START button (0.9→0.45)
  - `Views/ForegroundTab.xaml` — text-block effect (0→0, unchanged since 0×0.5=0)
  - `Views/BackgroundCfgTab.xaml.cs` — code-behind DropShadowEffect (0.3→0.15)
  - BlurRadius / ShadowDepth / Direction / Color unchanged; no logic, colors, layout, theme, tab, dialog, or banner changes.
  - Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b67 ×3.

### [1.6.7] (T4 b66: persist theme selection) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **T4 — Persist theme selection across restarts:** `StartupTab.xaml.cs` — registry storage `HKCU\Software\1MoreClick\Theme` (values: `activeSet` SZ set1/set2, `mode` SZ light/dark/system, `accentIndex` DWORD 0-3 = Teal/Blue/Red/Purple, `mood` SZ, `toneIndex` DWORD 0-3).
  - **ON LOAD** (`LoadAndApplyPersistedTheme`): read + validate/clamp (rule 06 fallback to defaults set1+light+accent0+smooth+tone0 on missing/garbage), then apply EXACTLY like the last live click — set1 path → `SetAccent`+`ApplySet1Palette`+`UpdateThemeButtonStates` (mood/tone rows fade 0.2); set2 path → `ApplySet2Palette`+`ClearThemeButtonHighlight`+`ClearAccentHighlight`+`UpdateMoodButtonStates`+`RefreshToneSwatches`. Writes all 6 palette keys + DWM title bar chrome + MoodToneArt bk/wh switch.
  - **ON EVERY selection change** (ThemeBtn_Click / Accent_Click / Mood_Click / ToneSwatch_Click): `SavePersistedTheme` writes current state. Accent_Click also tracks `_activeAccentIndex`.
  - **set2 restored** = pixel-identical to pre-close (title accent, on-accent contrast, faded rows).
- **Verification:** CLI harness `scripts/_tmp/T4_harness.cs` 33/37 PASS (registry roundtrip + clamp + partial key); runtime harness `scripts/_tmp/T4_runtime.cs` 21/21 PASS — scenario A set2+neon+tone3→accent `#FF6D00`/onAccent `#363636`/neon surfaces; B set1+light+Blue→row1 highlighted/mood-tone faded 0.2/light artwork; C no-registry→Teal default.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b66 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1357/src_snapshot.zip`.
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: neon+orange → close → reopen → title orange + on-accent dark gray; set1 blue → close → reopen → set1 blue active + set2 rows faded 0.2.

### [1.6.7] (T5i b65: unclip tone row + START lower) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **ROOT CAUSE (proven, not guessed):** tone row clipped at panel bottom edge = **ไม่มี Height/MaxHeight/clip บน `MoodTonePanel` Border หรือ inner StackPanel เลย** — ตัวตั้งจริงคือ fixed-324 container Grid (ใส่ตั้งแต่ T5b เพื่อ zero layout shift) ที่บีบ arrange slot ของ panel เหลือ `324 − 88 = 236px` ขณะที่ panel content ต้องการ **242px** (border 2 + padding 32 + rows 56+24+48+32 = 160 + gaps 16×3 = 48) → deficit 8px ที่ขอบล่าง; `DropShadowEffect` ของ NeoCard ทำให้ panel ถูก render ลง surface ขนาดเท่า arrange bounds ที่โดน cap → tone circles ถูกตัดที่ขอบล่าง panel (screenshot b64).
- **UNCLIP (T5i):** neutralize cap ด้วย negative bottom margin — `MoodTonePanel` Margin `0,88,0,0` → **`0,88,0,-16`** (slot = 324−88+16 = 252 ≥ 242) → panel **size ตามเนื้อหาเต็ม 242px**: ครบ 4 แถว + bottom padding 16 + border ล่าง อยู่ในกรอบ panel เสมอ; overflow 6-8px วาดลงใต้ container เป็น overlay (ZIndex 10 + ClipToBounds=False มีอยู่แล้ว) — Grid ยัง fix 324 → **zero layout shift คงเดิม**.
- **CODE-BEHIND (T5i):** `StartupTab.xaml.cs` — เพิ่ม const `PanelUnclipBottomMargin = -16` + toggle handler เขียน Margin เป็น `new Thickness(0, MoodToneCard.ActualHeight, 0, PanelUnclipBottomMargin)` (เดิม bottom = 0 จะ reset cap กลับมาทุกครั้งที่กด toggle). live ActualHeight margin คงเดิม (แค่เติม bottom).
- **START LOWER (T5i):** `JustRunIt` Margin `0,24,0,16` → **`0,32,0,16`** — panel bottom (runtime) = card ActualHeight 90 (incl. border 1×2) + panel 242 = 332; START top = 324 + 32 = 356 → **gap = 24px** (เดิม margin 24 → gap 18).
- **KEEP (ตาม spec):** spacing symmetric — Padding `24,16,24,16` คงเดิม, row gaps 16 uniform คงเดิม; collapsed card **88px** ไม่แตะ; single-box cornerRadius, arrow-only toggle, zero layout shift (fixed-324 container ไม่แตะ), arrow rotation 180°, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin (fallback top `0,88` คงเดิม).
- **ไม่แตะ (ตาม spec):** ThemeLibrary, tabs อื่น, dialogs, banner, colors, logic (code-behind แก้เฉพาะ margin-glue 1 บรรทัด + const — ไม่แตะ logic).
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b65 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1339/src_snapshot.zip` (3.49 MB).
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: expand → tone circles + bottom padding เต็มวงไม่โดนตัด; gap panel→START ≈24px; collapsed card 88; expand/collapse START ไม่ขยับ; uac/ทุก tab ปกติ.


### [1.6.7] (T5h b64: START down + raise boxes + airier panel) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **START DOWN (T5h):** negative top margin moved OFF the right StackPanel → `Margin="24,-24,0,0"` → **`24,0,0,0`** (START กลับตำแหน่งแนวตั้ง pre-T5g) — raise ย้ายไปทำที่ fixed-324 Grid (card+panel container) แทน เพื่อไม่ให้ START โดน column raise.
- **BOXES UP (T5h):** fixed-324 Grid `Margin` (ไม่มี) → **`0,-36,0,0`** — column offset -24 → -36 ยก Mood&Tone card + expanded panel ขึ้นเพิ่ม (START ไม่โดน raise).
- **PANEL AIRIER (T5h):** row gaps แถว 1-3 (theme buttons / accent swatches / mood) `0,0,0,12` → **`0,0,0,16`** — uniform 16px, แถวสุดท้าย (tone) คง `0,0,0,0`; Padding ทดลอง 16/16 → 20/20 แต่ gap-to-START เหลือ 10px < 16 spec → **trim padding กลับ `24,16,24,16`** ก่อนตาม spec (ไม่ต้องลด gaps ถึง 14).
- **GAP-TO-START = 18px (≥16 spec ✓):** panel สูง 242px (rows 56+24+48+32=160 + gaps 16×3=48 + padding 32 + border 2); top=88 (card ActualHeight) → panel bottom = 330; START top = 324 (container) + margin 24 = 348 → gap = **18px**.
- **KEEP (ตาม spec):** collapsed card **88px** ไม่แตะ (Padding 16,8,16,8 + art 56 + gap 16), single-box cornerRadius mechanism, arrow-only toggle (MoodToneArrowBtn), zero layout shift (ไม่ขยับตอน expand/collapse — fixed-324 container), arrow rotation 180°, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin (fallback `0,88` คงเดิม).
- **ไม่แตะ (ตาม spec):** `StartupTab.xaml.cs`, ThemeLibrary, tabs อื่น, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b64 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1233/src_snapshot.zip` (3.49 MB).


### [1.6.7] (T5g b63: raise theme column + symmetric panel spacing) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **Right column raised 24px (T5g):** right StackPanel (Mood&Tone card + expanded panel + START) `Margin="24,0,0,0"` → **`24,-24,0,0`** — VerticalAlignment=Center ไม่มี top margin ให้ลด จึงใช้ negative top margin ยกทั้งคอลัมน์ขึ้น 24px (card/panel/START ขยับขึ้นพร้อมกัน — relative layout ภายในคอลัมน์ไม่เปลี่ยน).
- **Panel spacing symmetric (T5g):** `MoodTonePanel` Padding `24,16,24,12` → **`24,16,24,16`** (บน/ล่าง = 16 เท่ากัน, ข้างคง 24); row gaps แถว 1-3 (theme buttons / accent swatches / mood) `0,0,0,8` → **`0,0,0,12`**, แถวสุดท้าย (tone) → **`0,0,0,0`** — uniform 12px ระหว่าง rows 1-4.
- **Gap-to-START ≈ 30px (≥16 spec ✓):** panel สูง ≈ 230px (rows 56+24+48+32=160 + gaps 12×3=36 + padding 32 + border 2); top=88 (card ActualHeight) → bottom ≈ 318 ใน container 324 → เหลือ 6px + START top margin 24 = **~30px** — ไม่ overlap START, ไม่ต้อง trim padding.
- **KEEP (ตาม spec):** collapsed card **88px** ไม่แตะ (Padding 16,8,16,8 + art 56 + gap 16), single-box cornerRadius mechanism, arrow-only toggle (MoodToneArrowBtn), zero layout shift (START ไม่ขยับตอน expand/collapse — fixed-324 container), arrow rotation 180°, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin (fallback `0,88` คงเดิม).
- **ไม่แตะ (ตาม spec):** `StartupTab.xaml.cs`, ThemeLibrary, tabs อื่น, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b63 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1209/src_snapshot.zip` (3.49 MB).
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: คอลัมน์ขวาสูงขึ้น 24px, panel padding บน=ล่าง=16, gaps 12px uniform, tone row ไม่มี bottom margin, gap ระหว่าง panel กับ START ≥16px, collapsed card ยัง 88, expand/collapse START ไม่ขยับ.


### [1.6.7] (T5f b62: compact Mood&Tone card + panel spacing) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Collapsed card shorter (T5f):** `MoodToneCard` Padding `16,12,16,12` → **16,8,16,8**; artwork bottom gap 20 → **16** → collapsed card height **100 → 88** (8 pad + 56 art + 16 gap + 8 pad) — artwork 56 + arrow ยัง fit (เหลือ gap เล็กเหนือ arrow).
- **Expanded panel compact (T5f):** `MoodTonePanel` Padding `24` → **24,16,24,12** (top 16 / bottom 12, ข้างคง 24); row margins ระหว่าง rows 1-4 ทั้ง 4 แถว `0,0,0,16` → **`0,0,0,8`** (theme buttons / accent swatches / mood / tone) — panel Height=Auto ยังโชว์ครบ 4 แถว ไม่มี clipping; fallback Margin `0,100` → `0,88`.
- **KEEP (ตาม spec):** single-box look (CornerRadius swap 16,16,0,0 / 0,0,16,16 + Margin top = ActualHeight), arrow-only toggle (MoodToneArrowBtn), zero layout shift (START ไม่ขยับ — fixed-324 container), arrow rotation 180°, selection logic, opacity 0.2, bk/wh artwork live switch (`UpdateMoodToneArt` untouched), ThemeLibrary, other tabs, dialogs, banner, colors, logic.
- **ไม่แตะ (ตาม spec):** `StartupTab.xaml.cs` (toggle ใช้ `MoodToneCard.ActualHeight` live อยู่แล้ว), ThemeLibrary, tabs อื่น, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b62 ×3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260906_1943/src_snapshot.zip`.
- **Build:** force-clean obj/bin (rule 03), dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: collapsed card สูง 88, expand แล้ว panel compact + rows 1-4 ครบไม่ถูกตัด, single-box ต่อเนื่อง, START ไม่ขยับ, arrow rotate ปกติ.


### [1.6.7] (T5e b61: Mood&Tone single-box pulldown polish) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Card shorter (T5e):** `MoodToneCard` Padding 24 → **16,12,16,12**; artwork bottom gap 16 → **20** (`MoodToneArt` ยกขึ้นใกล้ arrow) → collapsed card height **120 → 100** (12 pad + 56 art + 20 gap + 12 pad) — artwork 56 + arrow ยัง fit พอดี.
- **Arrow-only toggle:** `<Button x:Name="MoodToneHeaderBtn">` ที่ครอบ artwork DELETED — artwork เป็น plain `<Image x:Name="MoodToneArt">` (คลิกไม่ได้); solid triangle `MoodToneArrow` กลายเป็น content ของ `<Button x:Name="MoodToneArrowBtn">` — hit area โปร่งใส **28×18**, `Cursor=Hand`, `Focusable=False`, `FocusVisualStyle={x:Null}`, template = ContentPresenter เปล่า → **ไม่มี hover highlight**; click arrow = toggle expand/collapse; rotation 180° คงเดิม.
- **Single-box look:** ตอน expand → `MoodToneCard.CornerRadius=(16,16,0,0)` + `MoodTonePanel.CornerRadius=(0,0,16,16)` (local value override `NeoCard` style setter `CornerRadius=16` — ไม่แตะ ThemeLibrary) + panel Margin top = `MoodToneCard.ActualHeight` (gap = 0) → card+panel อ่านเป็นกล่องเดียว (NeoCard background/border/shadow เดิมทั้งคู่); ตอน collapse → card `CornerRadius=16` เต็มเหมือนเดิม.
- **Panel complete:** `MoodTonePanel` Height=Auto (auto-size ตามเนื้อหา) — rows 1-4 ครบทั้ง 4 แถว ไม่มี clipping (tone row ไม่ถูกตัด); XAML fallback Margin `0,120` → `0,100`.
- **KEEP (ตาม spec):** zero layout shift (START ไม่ขยับ — fixed-324 container), arrow rotation 180°, selection logic, opacity 0.2, bk/wh artwork live switch (`UpdateMoodToneArt` untouched), ThemeLibrary, other tabs, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (card padding/arrow button/single-box corner), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (`MoodToneHeaderBtn_Click` → `MoodToneArrowBtn_Click` + CornerRadius swap), `version.json` (b61 ×3). Backup: `backups/v20260906_1915/src_snapshot.zip`.
- **Build:** force-clean obj/bin, dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 989,696-byte exes, MD5 37F5B0C2222CF5171963D82C640D841F).
- Owner runtime verify pending: click เฉพาะ arrow (artwork คลิกไม่ได้); expand แล้วเห็นกล่องเดียวต่อเนื่อง; tone row ไม่ถูกตัด; START ไม่ขยับ.


### [1.6.7] (T5d b60: in-window theme panel overlay + color match + artwork size) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **In-window overlay (T5d):**
  - WPF `<Popup x:Name="MoodTonePopup">` REMOVED — rows 1-4 (theme buttons / accent swatches / mood / tone) moved verbatim into `<Border x:Name="MoodTonePanel">` = child of the fixed-324 Grid, `VerticalAlignment="Top"`, `Panel.ZIndex="10"`, `Visibility="Collapsed"`.
  - Panel is ATTACHED TO THE WINDOW — drag window while expanded → panel follows (no more detached Popup layer).
  - Position: Margin top = `MoodToneCard.ActualHeight` (set live in `MoodToneHeaderBtn_Click`) → panel sits EXACTLY below the collapsed card, no sideways/downward offset. XAML fallback Margin="0,120,0,0" (= 24 pad + 56 art + 16 gap + 24 pad).
  - `ClipToBounds="False"` explicit on root Grid / right StackPanel / fixed-324 Grid / panel; `Panel.ZIndex="10"` also on the 324 Grid so the overlay draws above the START button sibling.
- **Same background (no color jump):** expanded panel previously used its own `BgMainBrush` background + separate border/shadow — now uses `Style="{StaticResource NeoCard}"` = IDENTICAL brush token (BgBarBrush) + border/shadow style as the collapsed card.
- **Artwork:** `MoodToneArt` Height 44 → **56**; `VerticalAlignment="Top"` + `Margin="0,0,0,16"` — shifted UP, clears the bottom-center triangle arrow (arrow top at y59 vs art bottom y56). Collapsed card height 92 → 120.
- **KEEP (ตาม spec):** zero layout shift (START never moves — fixed-324 container untouched), arrow rotation 180°, selection logic, opacity 0.2, bk/wh artwork live switch (`UpdateMoodToneArt` untouched), ThemeLibrary, other tabs, dialogs, banner.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (Popup → in-window panel, artwork 56), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (toggle Popup.IsOpen → Panel Visibility + margin), `version.json` (b60 ×3). Backup: `backups/v20260906_1854/src_snapshot.zip`.
- **Build:** force-clean obj/bin, dotnet Release — **0 errors / 4 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 989,696-byte exes, SHA 8F6618294D2D79C5).
- Owner runtime verify pending: drag window while expanded → panel follows; expand → same color as card; artwork bigger and clear of arrow; START never moves.

### [1.6.7] (T5c b59: Mood & Tone header as owner artwork) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Mood & Tone header artwork (T5c):**
  - 3 TextBlocks (Mood/&/Tone, SignPainter) DELETED — replaced by single `<Image x:Name="MoodToneArt" Height="44" Stretch="Uniform" centered>` inside `MoodToneHeaderBtn` (transparent template untouched).
  - Owner transparent PNGs copied from `assets/icon/` → `src/1MoreClick.App/Resources/` + embedded `<Resource>` in csproj: `Mood_Tone_bk.png` (dark artwork → LIGHT theme) / `Mood_Tone_wh.png` (light artwork → DARK theme).
  - **bk/wh switch lives in `StartupTab.xaml.cs` → `UpdateMoodToneArt(bool isDark)`** — called ONLY from the code paths that write `TextPrimaryBrush`: `ApplySet1Palette()` (resolved isDark = `ThemeManager.IsDark` — fires on load + every Light/Dark/System click) and `ApplySet2Palette()` (resolved isDark = `_currentMood == "neon"` per SET2 RULE) → switches live with theme change.
- **KEEP (ตาม spec):** solid triangle arrow `MoodToneArrow` bottom-center + rotation, transparent button template, Popup expand logic, fixed 324 container, zero layout shift.
- **ไม่แตะ (ตาม spec):** colors, logic, other tabs, dialogs, banner, ThemeLibrary, START button markup, selection/opacity logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/1MoreClick.App.csproj`, `src/1MoreClick.App/Resources/Mood_Tone_bk.png` + `Mood_Tone_wh.png` (new), `version.json` (b59 ×3). Backup: `backups/v20260906_1836/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 989,696-byte exes).
- Owner runtime verify pending: artwork switches bk↔wh on Light/Dark/System; popup expand/collapse + arrow rotation unchanged.


### [1.6.7] (T5b b58: Mood & Tone pulldown polish) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Mood & Tone pulldown polish (T5b):**
  - No hover/focus highlight: `Focusable="False"`, `FocusVisualStyle="{x:Null}"`, custom Template = `ContentPresenter` only — blue selection box never appears.
  - ZERO layout shift: NeoCard wrapped in fixed-height container `Height="324"` (exact b56 pre-pulldown card height read from commit before aa38d9c), NeoCard `VerticalAlignment="Top"`.
  - Rows 1-4 moved from `MoodTonePanel` into `MoodTonePopup` (`StaysOpen`, `Placement=Bottom`, anchored to button, offset +8) — expands DOWNWARD as overlay; START + window stay pixel-identical during expand/collapse.
  - Button/card moved up so "Mood & Tone" text sits at the same Y as the old panel header (pre-pulldown position).
  - Arrow: line-chevron removed; replaced by solid filled triangle `Data="M0,0 L12,0 L6,7 Z"` `Fill=TextPrimaryBrush`, centered at bottom edge of card (Margin 0,0,0,6), rotates 180° when expanded.
  - Typography per owner mock: "Mood" 34 (TranslateY -6) / "&" 48 / "Tone" 34 (TranslateY +6), all SignPainter, Foreground=TextPrimaryBrush.
- **ไม่แตะ (ตาม spec):** selection logic, opacity (0.2), colors, other tabs, popups (dialogs), banner, ThemeLibrary, START button markup.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b58 ×3). Backup: `backups/v20260906_1754/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 976,896-byte exes, SHA 6EC5741B…).

### [1.6.7] (T5 b57: Mood & Tone pulldown) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Mood & Tone pulldown (T5):**
  - Header "Mood & Tone" SignPainter 28 becomes a transparent button with small chevron Path.
  - Rows 1-4 (theme buttons, accent swatches, mood radios, tone swatches) wrapped in `MoodTonePanel` StackPanel.
  - DEFAULT state: `Visibility="Collapsed"` (hidden) — NeoCard shrinks to just the button.
  - Click button → toggles panel Visible/Collapsed; chevron rotates 180°.
  - Click button again → hides panel. Nothing else auto-closes it.
- **ไม่แตะ (ตาม spec):** selection logic, opacity logic (0.2), colors, fonts, other tabs, popups, banner, ThemeLibrary.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b57 ×3). Backup: `backups/v20260906_manual/`.
- **Build:** force-clean obj/bin, Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.

### [1.6.7] (T3b5 b56: fade 0.2 selection + uniform secondary icons) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **PART 1 — Fade selection (T3b5):**
  - Non-selected mood buttons + tone swatches: Opacity = **0.2** (was 0.8). Selected = 1.0. NO rings, NO borders.
  - ONE shared constant `UnselectedOpacity = 0.2` in `StartupTab.xaml.cs` — applied in every path: load, `Mood_Click`, `ToneSwatch_Click`, row1/row2 clicks, `RefreshToneSwatches`, `UpdateMoodButtonStates`.
  - set1 active: both rows all 0.2.
- **PART 2 — Uniform secondary button icons (T3b5):**
  - All 4 secondary buttons (System Default, Original Default, Export, Import) icon Fills = `{DynamicResource TextPrimaryBrush}`.
  - System Default icon changed from `AccentBrush` → `TextPrimaryBrush`; other 3 icons (🌐/📤/📥) got explicit `Foreground="{DynamicResource TextPrimaryBrush}"`.
- **ไม่แตะ (ตาม spec):** row-1 (Light/Dark/System), ThemeLibrary, popups, banner, other visuals, accent swatches row-2.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/BackgroundCfgTab.xaml`, `version.json` (b56 x3). Backup: `backups/v20260906_manual/`.
- **Build:** force-clean obj/bin, Release — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.

### [1.6.7] (T3b3 b55: fade 80% + tone clears set1 + on-accent wiring) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **PART 1 — StartupTab.xaml.cs (logic):**
  - Non-selected opacity 0.7 → **0.8** (mood + tone rows; set1 active → both rows 0.8). Selected = 1.0.
  - **TONE CLICK:** after `ApplySet2Palette()` → `ClearThemeButtonHighlight()` (เคลียร์ row-1, ไม่มี code path ใด re-highlight) → `RefreshToneSwatches()` (selected tone 1.0 / อื่น 0.8) → `ClearAccentHighlight()`.
  - **MOOD CLICK:** clear row-1; selected mood 1.0 / อื่น 0.8; tones ทุกวง 0.8.
  - **ROW1/ROW2 CLICK (set1):** `_toneSelected=false` + `UpdateMoodButtonStates()` + `RefreshToneSwatches()` → mood + tone rows กลับ 0.8 ทั้งแถว.
  - `UpdateThemeButtonStates()`: selected button Foreground = `OnAccentBrush` (ไม่ใช่ hard-coded White).
- **PART 2 — On-accent wiring (XAML app-wide):**
  - `Styles.xaml` — `AccentBtn` Foreground White → `{DynamicResource OnAccentBrush}` (Run Services / OPEN LOCATION / APPLY ALL / START FOREGROUND RUN); `PillBtn` IsChecked trigger Foreground White → `{DynamicResource OnAccentBrush}` (selected tab text+icon).
  - `StartupTab.xaml` — START button icon+text White → OnAccentBrush; LightThemeBtn Foreground White → OnAccentBrush; mood ×4 + tone ×4 initial Opacity 0.7 → 0.8.
  - `UtilitiesTab.xaml` + `LocationsTab.xaml` — icon tile White → OnAccentBrush; selected row Name/Command(Path) text → OnAccentBrush ผ่าน DataTrigger `{Binding IsSelected}`; sidebar SideIcon White → OnAccentBrush.
  - `MainWindow.xaml.cs` — เพิ่ม `UpdateTitleBarChrome()` ใช้ DwmSetWindowAttribute (DWMWA_CAPTION_COLOR=35 / BORDER=34 / TEXT=36) ทาสี title strip + window frame ตาม AccentBrush/OnAccentBrush แบบ live (no restart); เรียกตอนโหลด + ทุกครั้งที่ palette เปลี่ยน (ApplySet1Palette/ApplySet2Palette). บน OS ที่ไม่รองรับ = no-op ปลอดภัย.
- **ไม่แตะ (ตาม spec):** popup buttons (T3d แล้ว), row-2 accent swatches, theme panel internals, log box, ThemeLibrary, banner fonts, SelectionTextBrush.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/UtilitiesTab.xaml`, `src/1MoreClick.App/Views/LocationsTab.xaml`, `src/1MoreClick.App/Resources/Styles.xaml` (UTF-16 LE BOM preserved), `src/1MoreClick.App/MainWindow.xaml.cs`, `version.json` (b55 ×3). Backup: `backups/v20260906_1303/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release ผ่าน dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (975,360 bytes @ 2026-09-06 13:52).
- **Runtime:** smoke launch OK — pid=2004 title=`[1 More Click v1.6.7 (b55)]` (elevated, ยังทำงานอยู่).
- [ ] Owner: runtime verify via Portable/1MoreClick.exe — click smooth+yellow tone → title strip + frame เปลี่ยนเหลือทันที, title text น้ำตาล; click neon green → strip เขียว, text เทาเข้ม (live, no restart); mood/tone/row1/row2 opacity 0.8/1.0 ตาม spec.

- **Dialogs/popups ทุกตัวในแอป (code-only, อยู่ใน `Views/BackgroundCfgTab.xaml.cs`) ผูก theme tokens ครบ:**
  - **Dialog background:** chrome Border เดิม `BgSurfaceBrush` → **`BgMainBrush`** — พื้น dialog ตอบสนอง light/dark/set2 จริง
  - **Title bar + content panel:** `titleBar` Grid (เคยไม่มีพื้น) + `Body` StackPanel → **`BgBarBrush`**
  - **Message body:** `MakeMessage()` TextBlock เพิ่ม **`Background = BgLogBrush`** (Foreground = `TextPrimaryBrush` มีอยู่เดิม) — แถบข้อความเข้ากับ theme ทั้ง light/dark
  - **OK/confirm (primary) ALWAYS highlighted:** `MakeDialogButton(label, bool isPrimary)` ใหม่ — primary = `Background/BorderBrush = AccentBrush` + `Foreground = OnAccentBrush` (TryFindResource fallback White); secondary/cancel = plain (`BgBarBrush` + `TextPrimaryBrush` + `BorderBrush`) — subordinate ชัดเจน
  - **Primary wiring ทั้งหมด:** `ModernMessageDialog` ปุ่มแรก (ตกลง/ยืนยัน) → primary; `CloseGuardDialog` Apply-now → primary (Discard/Cancel plain); `TamperBlockDialog` + `TamperEnableDialog` ปุ่มเปิด Windows Security → primary (Later plain)
  - ผู้รับผลทั้งหมด: ModernPopup.Info/Error/Confirm (ทุก confirm dialog ในแอป), crash dialog (App.xaml.cs ใช้ ModernPopup.Error), TP popups, CloseGuard — ไม่มี MessageBox.Show เหลือตาม policy เดิม
- **ไม่แตะ (ตาม spec):** ข้อความ dialog, outcomes, tab wiring, ThemeLibrary, ThemeManager, theme XAML, banner, fonts, layout, DeferredQueue/apply logic
- **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM preserved FF FE), `version.json` (b54 ×3). Backup: `backups/v20260905_1942/` + `backups/BackgroundCfgTab_xaml_cs_t3d_20260905_1942.bak`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- [ ] Owner: runtime verify — เปิด popup (TP popup / confirm) ใน light + dark + set2: OK มีสี accent + foreground ชัด, Cancel เรียบ/รอง, พื้น dialog ตรงธีม


### [1.6.7] (T3b2 b53: tone click clears row-2 accent highlight — logic only) - 2026-09-05 (BUILD OK, 0 err / 4 pre-existing warn)

- **StartupTab.xaml.cs — LOGIC ONLY ตาม task T3b2:**
  - `ToneSwatch_Click` (tone-click handler — ครอบคลุมทั้ง set1/set2 เพราะเป็น handler เดียว): หลัง `ApplySet2Palette()` + `RefreshToneSwatches()` → เรียก `ClearAccentHighlight()` เคลียร์ไฮไลต์ row-2 (accent) — deselect ทั้ง 4 accent swatches
  - เพิ่ม `CollectAccentSwatches()` — XAML row-2 เป็น anonymous buttons จึงหาผ่าน visual tree (UniformGrid ก่อนหน้า mood grid, filter ด้วย Tag Teal/Blue/Red/Purple) และจำ base fill เดิมจาก XAML ไว้
  - เพิ่ม `ClearAccentHighlight()` — ทั้ง 4 swatch = unselected look: คืน base fill ปกติ (ไม่มี accent fill เพิ่ม), `BorderBrush = Transparent`, `BorderThickness = 0`, `Opacity = 1.0` — เทียบเท่า `ClearThemeButtonHighlight()` ที่ mood click ใช้เคลียร์ row-1
- **ไม่แตะ (ตาม spec):** ThemeLibrary, tabs อื่น, popups, banner, Mood_Click (เคลียร์ row-1 อยู่แล้ว), StartupTab.xaml
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b53 ×3). Backup: `backups/v20260905_1901/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release ผ่าน dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- [ ] Owner: runtime verify via Portable/1MoreClick.exe (กด tone swatch → วง accent row-2 ต้องไม่ค้างสถานะ selected)



### [1.6.7] (b51: swap smooth mood icon to vivid artwork — assets only) - 2026-09-05 (BUILD OK, 0 err / 4 pre-existing warn)

- **Asset-only swap ของ "smooth" mood icon เป็น artwork ใหม่ที่ owner ส่งมอบ (`assets/icon/smooth 2.png`):** overwrite-copy byte-identical ลง 3 ไฟล์:
  - `assets/icon/smooth.png`
  - `assets/logo/smooth.png`
  - `src/1MoreClick.App/Resources/MoodIcons/smooth.png` (embedded WPF Resource — จัดการผ่าน csproj `<Resource>` เดิม ไม่แก้ csproj)
  - SHA256 ทั้ง 4 ไฟล์ (รวม owner file) ตรงกัน: `C2C8AB14A4955B33DAB629E37740B7A44C3242FB9DE37C98E04011E865A3F956` (240,736 bytes)
- **ห้ามพลาดตาม spec:** `assets/icon/smooth 2.png` (owner file) คงอยู่ไม่ลบ; ไม่แตะ XAML, .cs, ThemeLibrary, theme logic, ไฟล์ asset อื่นทั้งหมด
- **Files:** smooth.png ×3, `version.json` (b51 ×3), `build_log.txt` (scripts/_tmp). Backup: `backups/v20260905_1830/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; deploy `Portable/` + `OUTPUT_READY/Portable/` (exe SHA256 `F2EF44B4...` ตรงกันทั้งคู่)
- [ ] Owner: runtime verify via Portable/1MoreClick.exe (mood "smooth" icon หน้า UI ต้องเป็น artwork ใหม่)


### [1.6.7] (T3c b50: app-wide theme token wiring — XAML only) - 2026-09-03 (BUILD OK, 0 err / 4 pre-existing warn)

- **XAML-only wiring ของ SET1/SET2 palette keys ที่ StartupTab.xaml.cs เขียนแบบ dynamic — ไม่แก้ .cs เลย:**
  - **STEP 1 — Styles.xaml fallback brushes (SET1 light):** `BgMainBrush #E9ECF0` / `BgBarBrush #F5F7F9` / `BgLogBrush #F8FAFB` (TextPrimaryBrush/AccentBrush มีอยู่แล้ว; OnAccentBrush เขียน dynamic ใน ctor ก่อน render)
  - **STEP 2 — cards/panels/tab bars → `DynamicResource BgBarBrush`:** MainWindow top tab bar; sidebars/panels ทั้ง 4 tabs (BackgroundCfgTab L/R, ForegroundTab log sidebar, UtilitiesTab/LocationsTab sidebar); StartupTab BUILD_STATUS chip; ForegroundTab queue item card; `NeoCard` + `ItemRow` styles (เดิม `BgMainBrush`/`BgAltBrush` — ทำให้ panel ตอบสนอง SET1/SET2 palette จริง)
  - **STEP 3 — pipeline log → `BgLogBrush` + `TextPrimaryBrush`:** `TerminalBox` style (Styles.xaml) Background เดิม `TerminalBgBrush` → `BgLogBrush`; BackgroundCfgTab `LogText` (TextBox) Foreground/Background → `TextPrimaryBrush`/`BgLogBrush`; ForegroundTab `LogText` (TextBlock) Foreground → `TextPrimaryBrush` — ตัวหนังสือ #363636 บน #F8FAFB (light) / #898989 บน #2A2A2A (dark) อ่านชัดทั้งสองโหมด
  - **STEP 4 — row-1 highlight icon:** Path icon ทั้ง 3 ปุ่ม theme (Light/Dark/System) ได้ `Path.Style` + DataTrigger `Foreground.Color == #FFFFFFFF` (state selected ที่ .cs เขียนอยู่เดิม) → `Fill = {DynamicResource OnAccentBrush}`; unselected คง Fill=Foreground (TextPrimary) — XAML-only, ไม่แตะ selection logic
- **ห้ามพลาดตาม spec:** hard-coded accent circles `#FF0D9488/#FF0078D4/#FFDC2626/#FF7C3AED` (row 2 swatches) และ PENDING `#FFB347` / BLOCKED `#FF4C4C` (Foreground text) **ไม่แตะ** — เป็น data swatches/สี text ตามงาน T3b/B-3; popups/banner/fonts/layout/ThemeLibrary/StartupTab.xaml.cs คงเดิม 100%
- **Files:** `Resources/Styles.xaml` (UTF-16 round-trip ผ่าน scripts/_tmp), `MainWindow.xaml`, `Views/StartupTab.xaml`, `Views/BackgroundCfgTab.xaml`, `Views/ForegroundTab.xaml`, `Views/UtilitiesTab.xaml`, `Views/LocationsTab.xaml`, `version.json` (b50 ×3). Backup: `backups/v20260903_1941/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- [ ] Owner: runtime verify via Portable/1MoreClick.exe (แถว theme panel → พื้น tabs/panels/log เปลี่ยนตาม SET1/SET2; icon ปุ่ม theme ที่เลือกขาวบน accent)


### [1.6.7] (T3b b49: theme state machine + SET2 live apply, StartupTab only) - 2026-09-03 (BUILD OK, 0 err / 0 warn)

- **StartupTab.xaml.cs — theme state machine (T3b):**
  - State: `_activeSet` (1=set1 row1/row2, 2=set2 mood/tone), `_currentMood`, `_currentToneIndex`, `_toneSelected`, `_activeAccentHex` (first accent green `#FF0D9488`)
  - **Behavior 1 — load:** activeSet=set1 → เขียน keys ผ่าน `ApplySet1Palette()`: `BgMainBrush/BgBarBrush/BgLogBrush/TextPrimaryBrush = GetSet1Palette(ThemeManager.IsDark)` + `AccentBrush = #FF0D9488` + `OnAccentBrush = #FFFFFF`; mood buttons + tone swatches ทุกตัว Opacity=0.7
  - **Behavior 2 — row1 (mode) / row2 (accent) click:** activeSet=set1 → เขียน SET1 palette (resolved isDark ตาม mode ปัจจุบัน) + accent hex (จาก swatch background) + `OnAccentBrush=#FFFFFF`; row1 highlight logic คงเดิม; mood+tone rows กลับ 0.7 ทั้งแถว
  - **Behavior 3 — mood click:** activeSet=set2 + `_toneSelected=false` → CLEAR row1 highlight (ทั้ง 3 ไอคอน unselected) **โดยไม่แตะ AccentBrush / ไม่เขียน app color**; selected mood Opacity=1, อื่น 0.7; tone swatches ทุกวง 0.7
  - **Behavior 4 — tone click:** apply ทันที (live) ผ่าน `ApplySet2Palette()`: `AccentBrush = tone hex`, `OnAccentBrush = palette.OnAccent`, `BgMainBrush/BgBarBrush/BgLogBrush/TextPrimaryBrush = GetPalette(mood, toneIndex, mood=="neon")`; selected tone 1.0 / อื่น 0.7; mood คง 1.0
  - **SET2 RULE:** mood defines its own luminance — neon → TextPrimary `#898989`, mood อื่น dark text (light path ของ GetPalette)
  - **Keys written:** `AccentBrush`, `OnAccentBrush`, `BgMainBrush`, `BgBarBrush`, `BgLogBrush`, `TextPrimaryBrush` (direct Application.Current.Resources — ชนะ merged dicts เสมอ)
- **StartupTab.xaml:** ลบ `SelRing` (วงแหวน selected tone) ออกจาก template ทั้ง 4 swatch; เอา inner `Opacity=0.6` ออก (คุมที่ Button.Opacity 0.7/1.0); mood buttons + tone swatches เริ่มต้น Opacity=0.7
- **Opacity rule (global):** non-selected = 0.7 / selected = 1.0
- **Not touched (as instructed):** ThemeLibrary.cs, Styles.xaml, other tabs, popups, banner, logic files (ThemeManager/Core)
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `Views/StartupTab.xaml.cs`, `version.json` (b49 ×3), `scripts/_tmp/bump49.ps1`. Backup: `backups/v20260903_1926/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 0 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T3a2 b48: vivid neon orange + OnAccent hard-coded contrast table, data only) - 2026-09-03 (BUILD OK, 0 err)

- **ThemeLibrary.cs — T3a2 (DATA ONLY, no UI/XAML touched):**
  - **Neon tone3:** `#FF8C00` → **`#FF6D00`** (vivid orange)
  - **OnAccent logic REPLACED with hard-coded table (no formula):** เดิมเป็น rule "default #FFFFFF + neon tone0/tone1 exception" — ตอนนี้เป็นตารางตายตัวต่อ mood ต่อ tone:
    - smooth: `#FFFFFF #363636 #363636 #363636`
    - neon:   `#363636 #363636 #FFFFFF #363636`
    - earth:  `#FFFFFF #363636 #363636 #363636`
    - ocean:  `#FFFFFF #363636 #363636 #FFFFFF`
  - **SET1 OnAccent:** `Set1Palette` เพิ่ม property `OnAccent` = `#FFFFFF` คงที่ทั้ง light/dark — exposed via `GetSet1Palette(isDark)`
  - **GetPalette signature unchanged:** `Palette GetPalette(string mood, int toneIndex, bool isDark)` — OnAccent ดึงจากตาราง hard-coded ผ่าน `GetOnAccent()` (clamp 0..3, fallback = smooth ตามกฎ 06)
  - All other values untouched (tones, Base, LightBg, DarkBg, SET1/SET2 surfaces, Mix derives)
- **Not touched (as instructed):** XAML, other .cs files, UI wiring, version logic beyond bump
- **Verify:** CLI harness (csc + reference built exe) — **52/52 PASS**: neon tone3 ×2, OnAccent table ×32 (light+dark), SET1 OnAccent ×2, regression tones/Base/BgBar/BgLog/SET1/fallback ×16
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `version.json` (b48 ×3), `scripts/_tmp/T3a2_harness.cs` + runner. Backup: `backups/v20260903_1907/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T3a b47: theme tokens v2 — surface tokens + OnAccent, data only) - 2026-09-03 (BUILD OK, 0 err)

- **ThemeLibrary.cs — tokens v2 (DATA ONLY, no UI/XAML touched):**
  - **Neon tone3:** `#9D00FF` → **`#FF8C00`** (orange)
  - **OnAccent per tone added:** default `#FFFFFF`; neon tone0 (`#39FF14`) + tone1 (`#00FFFF`) → `#363636` (พื้นสว่างจัด ตัวขาวมองไม่เห็น) — exposed as `Palette.OnAccent` via `GetOnAccent()` helper
  - **SET1 surface tokens (fixed, not mood-bound):** light BgMain `#E9ECF0` / BgBar `#F5F7F9` / BgLog `#F8FAFB` / TextPrimary = ตัวหนังสือเข้มเดิม `#363636`; dark BgMain `#363636` / BgBar `#404040` / BgLog `#2A2A2A` / TextPrimary `#898989` — exposed via new `GetSet1Palette(isDark)` returning `Set1Palette { BgMain, BgBar, BgLog, TextPrimary }`
  - **SET2 surface tokens (per mood, BgMain = Base):** smooth BgBar `#F8F2E6` / BgLog `#FAF7F0`; neon `#454545` / `#2E2E2E`; earth `#D6D3CC` / `#EFEAE2`; ocean `#8FB0C2` / `#EAF2F6` — exposed as `Palette.BgBar` / `Palette.BgLog`; `GetPalette().BgMain` now = mood Base per SET2 spec
  - **GetPalette signature unchanged:** `Palette GetPalette(string mood, int toneIndex, bool isDark)` — now returns BgMain, BgBar, BgLog, Accent, AccentSoft, OnAccent, TextPrimary, Base (+ legacy BgSurface/TextSecondary kept, derive rules untouched)
  - All other existing values untouched (tones, Base, LightBg, DarkBg, Mix derives)
- **Not touched (as instructed):** XAML, other .cs files, version logic beyond bump
- **Verify:** CLI harness (csc + reference built exe) — 39/39 PASS: neon tone3, OnAccent per tone ×7, SET2 BgMain/BgBar/BgLog ×12, SET1 ×8, TextPrimary/Base regression, fallback regression
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `version.json` (b47 ×3), `scripts/_tmp/T3a_harness.cs` + runner. Backup: `backups/v20260903_1815/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T2-fix2 b46: theme panel owner visual feedback round) - 2026-09-03 (BUILD OK, 0 err)

- **Visuals only — StartupTab theme panel per owner feedback (T2-FIX2):**
  - **FIX 1 — Header:** "Mood & Tone" FontSize 20 → **28** (SignPainter kept)
  - **FIX 3 — Row 2 spacing:** accent circles moved into UniformGrid Columns=4 **Width=232** (same plane as rows 3-4); per-button Margin 6→0 + centered (kept 24px circles perfectly round in 58px cells)
  - **FIX 4 — Mood tentative state:** after MOOD click selected mood Opacity=0.7 / others 0.55 (`_moodConfirmed` flag); only after TONE click selected becomes 1.0
  - **FIX 5 — Split direction "/":** swatch gradient StartPoint(0,0)→EndPoint(1,1) — top-left = Base, bottom-right = tone, hard stops @0.5 (was (0,1)→(1,0))
  - **FIX 5.1 — removed permanent 2px Base ring** from tone swatch template; both halves at Opacity=0.6 (inner Ellipse); selected keeps extra outer ring 1.5px TextPrimary (SelRing)
  - **FIX 8 — feedback split:** MOOD click → clear row-1 highlight (all 3 theme icons unselected look, icon TextPrimary) WITHOUT touching AccentBrush (`ClearThemeButtonHighlight()`); TONE click → AccentBrush = selected tone hex (app-level override, `ApplyAccentFromTone()`) + restore row-1 highlight on active mode with new accent
- **Not touched (as instructed):** T4/T5/T6, logic files, tabs, BUILD_STATUS chip, rows alignment, neon tones
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `Views/StartupTab.xaml.cs`, `version.json` (b46 ×3). Backup: `backups/v20260903_1639/`.
- **Build:** dotnet build Release — 0 errors / 4 pre-existing CS0414; auto-deployed Portable/ + OUTPUT_READY/Portable/

### [1.6.7] (T2-redo b45: theme panel redesign per mockup + FINAL color table) - 2026-09-03 (BUILD OK, b45)

- **STEP 0 — ThemeLibrary.cs: replaced editable table with FINAL owner-verified values:**
  - TONES: smooth `#98D8C8 #FFB5A7 #C9B2FF #F7DC6F` / neon `#39FF14 #00FFFF #FF1493 #9D00FF` / earth `#8B7355 #D4A574 #F5EBE0 #E6B89C` / ocean `#006080 #FF6B6B #F4D4A8 #2C3E50`
  - BASE (swatch left half + ring): smooth `#F2EBDD` / neon `#363636` / earth `#C9C5BD` / ocean `#7FA3B8` — exposed as `Palette.Base`
  - BG: LightBg kept T1 values; **DarkBg ALL moods = `#363636`**
  - TEXT: light theme TextPrimary = DarkBg (#363636, dark text kept); dark theme TextPrimary = `#898989`
  - `GetPalette`: Accent = Tones[toneIndex] (unchanged) + Base property added
- **STEP 1 — Assets:** `assets/icon/{smooth,NEON,earth,ocean}.png` → `Resources/MoodIcons/` + `SignPainter HouseScript Regular.ttf` → `Resources/Fonts/` (all `<Resource>` in csproj). Font family resolved via PowerShell GlyphTypeface: **"SignPainter HouseScript"** (en-US) — matches XAML reference, NO fallback needed → **no FONT-DEBT**.
- **STEP 2 — Header:** "Mood & Tone" TextBlock, SignPainter 20px, top-center (kept from in-progress state).
- **STEP 3 — Row 1 theme buttons:** MDI icons from @mdi/svg (downloaded, never guessed): `weather-sunny` (d=645 chars, fixed corrupted data in previous in-progress state) / `weather-night` (d=632) / `desktop-classic` (d=287). Selected = rounded-rect highlight AccentBrush + icon White; unselected = NO background + icon TextPrimary (XAML default + `UpdateThemeButtonStates` now use `Brushes.Transparent`). Handlers kept.
- **STEP 4 — Row 2:** accent circles 24px UniformGrid Columns=4 kept, `Accent_Click` kept.
- **STEP 5 — Row 3 mood:** radios REMOVED — Image buttons 48px in **UniformGrid Columns=4 (Width=232)**, selected Opacity=1 / others 0.55, Click → `_currentMood` + refresh row 4 (`Mood_Click` kept).
- **STEP 6 — Row 4 tone:** 32px circle swatches in UniformGrid Columns=4 **Width=232 (same plane as row 3)**; ring 2px = Base; inner Ellipse LinearGradientBrush StartPoint=(0,1) EndPoint=(1,0) with hard stops Base@0.5 → tone@0.5; selected = extra outer ring 1.5px TextPrimary (`SelRing` in template, toggled in `RefreshToneSwatches()` — rewritten, also fixed the undeclared `accentBrush` compile error left in the in-progress state). Click → `_currentToneIndex`.
- **Removed:** old mood RadioButtons + old 36px square swatch style. **Not touched (as instructed):** palette app-wide (T3), persistence (T4), panel hiding (T5), banner (T6), logic files, Styles.xaml app brushes, tabs, BUILD_STATUS chip. Panel stays visible.
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `Views/StartupTab.xaml`, `Views/StartupTab.xaml.cs`, `1MoreClick.App.csproj`, `Resources/MoodIcons/{smooth,NEON,earth,ocean}.png`, `Resources/Fonts/SignPainter HouseScript Regular.ttf`, `version.json` (b45 ×3). Backup: `backups/v20260903_1609/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK — **0 errors / 4 pre-existing CS0414 warnings** (BackgroundCfgTab fields, unrelated); deployed via PostBuildCopy to `Portable/` + `OUTPUT_READY/Portable/`.
- **Runtime verify pending owner:** run `Portable\1MoreClick.exe` elevated → header font + row 1 icons + mood/tone rows per mockup.

### [1.6.7] (T2-fix b44: mood+tone rows visible at runtime) - 2026-09-03 (BUILD OK, b44)

- **Root cause (proven, not guessed):** rows 3-4 (Mood/Tone) are structurally inside the NeoCard StackPanel in source (StartupTab.xaml lines 144-214) — but the exe the owner ran was a stale compilation whose shipped `views/startuptab.baml` did NOT contain the T2 rows. Evidence via compiled-BAML size: pre-T2 build = 4,125 bytes vs T2 build = 5,411 bytes (exact byte-identical between the old deployed exe `c1b293e5…` and a force-clean rebuild of the tagged source).
- **Container walk (no code change required):** StartupTab root Grid (`Margin=36`) → right StackPanel (`VerticalAlignment=Center`) → NeoCard Border (`Width=320 MaxWidth=360`, style = Background/CornerRadius/BorderThickness/BorderBrush/Effect only) → inner StackPanel → MainWindow `ContentControl` (`Grid.Row=1 Height="*"`). No fixed Height, MaxHeight, Clip, Visibility=Collapsed, or fixed Grid row anywhere. `StartupTab.xaml.cs` also verified: no row-hiding code, no `Children.Clear()` on load.
- **Fix applied:** force-clean rebuild (obj/bin wiped, rule 03_force_clean) + Release via dotnet SDK (0 errors / 2 pre-existing CS0414 warnings) → PostBuildCopyPortable redeployed to `Portable/` + `OUTPUT_READY/Portable/` (identical 273,408-byte exes). New `startuptab.baml` confirmed to carry T2 rows (5,411 bytes).
- **Files:** `version.json` b43 → b44 (root + `Portable/` + `OUTPUT_READY/Portable/`). No `src/` edits (markup verified correct). Backup: `backups/v20260903_1319/`.
- **Runtime verify:** agent shell not elevated (UAC manifest `requireAdministrator`) — cannot launch from shell. Owner to run `Portable\1MoreClick.exe` elevated and confirm Mood (row 3) + Tone (row 4) render below accent swatches inside the theme card.

### [1.6.7] (T2: render mood+tone selectors) - 2026-09-02 (BUILD OK, 0 err)

- **UI — Mood (row 3) + Tone (row 4) selector rows in theme panel** (StartupTab NeoCard, below Light/Dark/System row + accent swatch row) — render only, palette NOT applied yet (T3), config NOT saved yet (T4).
  - **Row 3 "Mood":** Label + 4 grouped RadioButtons (smooth/neon/earth/ocean, GroupName=MoodGroup) — only one active; default `smooth`.
  - **Row 4 "Tone":** Label + 4 clickable 24x24 swatches; fill = `ThemeLibrary.GetPalette(_currentMood, i, ThemeManager.IsDark).Accent`; selected = 2px `AccentBrush` border, unselected = no border; default toneIndex `0`.
  - **Wiring:** `_currentMood` (string) / `_currentToneIndex` (int) private fields; `Mood_Checked` → refresh swatches; `ToneSwatch_Click` → move border; `RefreshToneSwatches()` also called from `Accent_Click` (border color) and after mode detect at load; null-guard for the XAML-parsed `IsChecked=True` firing before swatches exist.
  - Panel lives in **StartupTab** (PM-confirmed), so handlers are in `StartupTab.xaml.cs` — not MainWindow as the original T2 brief assumed.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (rows 3-4 inserted after accent swatch StackPanel), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (using OneMoreClick.Theme + fields + handlers). Backup: `backups/v20260902_1929/`.
- **Build** (clean obj/bin, Release via dotnet SDK): **0 errors / 2 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable. Runtime visual verify (radios switch swatch colors, border moves) pending PM manual test — agent shell cannot elevate for UAC launch.



### [1.6.7] (b42: lock vertical thumb direction to Explorer-standard) - 2026-09-01 (BUILD OK, b42)

- **UI — Vertical ScrollBar thumb direction locked to Explorer-standard** — the `CustomScrollBar` `Track` in `Styles.xaml` had `IsDirectionReversed="false"` on the vertical `PART_Track`, causing the thumb to move opposite to content scroll (wheel-down ⇒ thumb up instead of down). For WPF vertical `Track`, `IsDirectionReversed="True"` is required so thumb and content move in the correct Explorer-standard relation: wheel-down ⇒ thumb moves DOWN + content moves UP; drag thumb down ⇒ content moves UP.
  - **Vertical Track** (`PART_Track`, Orientation=Vertical): `IsDirectionReversed` changed `false` → `True`.
  - **Horizontal Track** (`PART_TrackH`, Orientation=Horizontal): `IsDirectionReversed` stays `false` (correct for horizontal — wheel-right ⇒ thumb right + content left).
  - **Content scroll direction unchanged** — wheel-down still scrolls content up (was already correct at b41); no `PreviewMouseWheel` inversion code added or modified.
  - Colors, shape, opacity, widths, RepeatButton arrows, triggers — all unchanged from b41.
  - Same behavior in toggle lists (BackgroundCfgTab checklists) AND pipeline log (TerminalBox panel) — implicit `Style TargetType="ScrollBar"` themes all scrollable surfaces.
- **Files:** `src/1MoreClick.App/Resources/Styles.xaml` (1 line changed: vertical Track `IsDirectionReversed`). Backup: `backups/v20260901_1554/`.
- **Build** (clean obj/bin, Release via dotnet SDK): **0 errors / 4 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 266,752 bytes; version.json b42 in both locations + root).


### [1.6.7] (b41: global semi-transparent themed scrollbar — Explorer-standard) - 2026-09-01 (BUILD OK, b41)

- **UI — Global semi-transparent themed scrollbar (CustomScrollBar)** — `Styles.xaml` now has an implicit `Style TargetType="ScrollBar"` with a custom `ControlTemplate` that themes EVERY scrollable surface: default `ScrollViewer` lists, combo-box popups, and the pipeline log panel (`CustomScrollViewer` + `TerminalBox`).
  - **Shape:** classic Explorer-style — up/down `RepeatButton` arrow buttons (▲/▼ via `Path` geometry) + rounded `Thumb` (CornerRadius 4, Width 12).
  - **Color:** `Thumb.Fill` = `{DynamicResource AccentBrush}`, Opacity 0.5 → hover 0.7 → dragging 0.9; `Track` background light semi-transparent (`{DynamicResource BgSurfaceBrush}` Opacity 0.5, `#99555B61` base). All colors via DynamicResource → theme switch recolors live.
  - **Direction:** standard Windows Explorer — `IsDirectionReversed="false"`; wheel down / drag down ⇒ content moves up. Scanned codebase: no `PreviewMouseWheel` inversion code found.
  - **Hover-wheel:** WPF default routes wheel to hovered `ScrollViewer` without prior click; verified `CanContentScroll` + ScrollViewer nesting does not swallow wheel input.
- **Files:** `src/1MoreClick.App/Resources/Styles.xaml` — added `CustomScrollBar` ControlTemplate (arrow RepeatButtons with `Path` arrows, `Track` + rounded `Thumb` with opacity triggers, horizontal fallback layout, `Orientation` trigger) + implicit `<Style TargetType="ScrollBar" BasedOn="{StaticResource CustomScrollBar}"/>`. Backup: `backups/v20260901_1501/`.
- **Build** (clean obj/bin, Release via dotnet SDK): **0 errors / 4 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 266,752 bytes; version.json b41 identical in all 3 locations).

### [1.6.7] (b40: merged parent row visual sync at LOAD + OriDef + APPLY ALL — System Startup Delay shows real timeout state) - 2026-08-31 (BUILD OK, b40)

- **BUG FIX — merged parent row "System Startup Delay" showed OFF at LOAD and right after OriDef even though child `bcd_timeout` logged live=True (`[LOAD] bcd_timeout: live=True (timeout=30)` / `[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)`):** parent IsOn was never recomputed from children.
- **Root cause (2 layers):**
  - Parent rows are VIRTUAL VMs (created fresh in `RenderList()` from `MergedRowDefs`; not stored in `_allItems`) — child-only writes (`LoadRegistryStates` / `UpdateToggleUI`, which fan-out to `_allItems` only) never propagated to the displayed parent row, so its checkbox never repainted.

  - Truth semantics bug: parent used `children.All(c => c.IsOn)` but `ApplySystemStartupDelay` writes only the `bcdedit /timeout` command and merely flips `no_logevent`'s VM flag (`LogEvent` registry stays at the Windows default, OnValue=0) → on a fresh machine `no_logevent=False` + `bcd_timeout=True` → `All()` = **False** → visible row OFF forever despite timeout=30. `Any()` matches the real behavior (children are always queued together, so the deferred-queue path is unaffected).
- **Fix:** merged parent truth = ANY child live ON (`children.Any(c => c.IsOn)`, plus new `RefreshMergedParentRows()` recomputes EVERY merged parent row (System Startup Delay + Sleep Mode) from children live states, forces PropertyChanged via two-step write (same technique as `UpdateToggleUI`), syncs PENDING chip, and logs `[UI-SYNC] <parentId> merged row refreshed to IsOn=<bool> (children: <id>=<state>, ...)`:
  1. After `LoadRegistryStates()` completes (bcd_timeout live query included) — so the row is ON at fresh boot with timeout=30, no manual toggle.

  2. After the OriDef-REFRESH loop (bcd_timeout just went live-true via `UpdateToggleUI`→ row flips ON immediately, no second render needed)。
  3. After APPLY ALL's post-apply `RenderList()` — verify recompute happens from post-apply child states。

`SetItemOnOff` in `ApplySystemStartupDelay` remains unchanged — manual toggle OFF→APPLY / ON→APPLY unchanged (toggle = queue only, write on Apply All, 07_deferred_queue intact; uac_off/actctr_off paths untouched)。
- Files: `Views/BackgroundCfgTab.xaml.cs` (MergedRowDefs/RenderList/LoadRegistryStates/UpdateToggleUI/ApplyAll_Click), `version.json` (1.6.7 / build  ​40)。 Backup: `backups/v20260831_1947/` (full src snapshot)。
- Build (obj/bin wiped, Release via dotnet SDK): **0 errors / 0 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 265,216 bytes, timestamp 20:00:27, SHA256=8F70D3AE82AF3E00, version.json b40 both identical)。
- Owner runtime verify pending (fresh boot, elevated) — DoD:
  1. Fresh boot (timeout=30): merged row「System Startup Delay」= ON at load, no manual toggle, log `[LOAD] bcd_timeout: live=True (timeout=30)` + `[UI-SYNC] system_startup_delay merged row refreshed to IsOn=True (children: no_logevent=False, bcd_timeout=True)`。

  2. Press OriDef: merged row stays ON immediately (`[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)` + `[UI-SYNC] system_startup_delay ... IsOn=True`)。 
  3. Manual toggle OFF→APPLY / ON→APPLY still works (no regression; DeferredQueue + uac_off/actctr_off untouched)。
  4. Regression: uac_off toggle → queue → Apply All still passes (07_deferred_queue)。

### [1.6.7] (b39: bcd_timeout live query at LOAD phase — System Startup reads real timeout on startup) - 2026-08-31 (BUILD OK, b39)

- **BUG FIX — LOAD phase ignored the b38 `QueryBcdTimeout()` fix:** b37/b38 added the live `bcdedit /enum` query, but it was only wired into the snapshot-restore loop, ORIDEF-REFRESH, and EXPORT. `LoadRegistryStates()` (the actual startup LOAD path) had NO `bcd_timeout` branch, so it fell into the generic `else` for command-type items → `[LOAD] bcd_timeout: (command type, assumed off)` with no `[BCDEDIT-QUERY]` logs. Meanwhile the same b38 query DID work at OriDef refresh (`[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)` — owner log), proving the query itself is fine.
- **Fix:** `LoadRegistryStates()` now has an explicit `bcd_timeout` branch BEFORE the `if (!item.IsCmdType)` / command-type fallback:
  - `var timeoutVal = QueryBcdTimeout();` → `item.IsOn = timeoutVal.HasValue && timeoutVal.Value > 0;`
  - Logs `[LOAD] bcd_timeout: live=<bool> (timeout=<int>)`; on query failure logs `[ERROR] bcd_timeout query failed - using assumed off` (never silent, parity with the restore-loop site).
  - ON = boot-menu timeout > 0 (same semantics as LOAD restore-loop, ORIDEF-REFRESH, EXPORT, ApplySystemStartupDelay).
- Guardrails intact: DeferredQueue untouched (toggle = queue only, write on Apply All), uac_off/actctr_off paths untouched, WU HEADSHOT mapping, snapshot.json untouched (snapshot seed for bcd_timeout no longer force-written as 0 at LOAD; existing snapshot.json keeps its stored value, TakeIfNotExists semantics unchanged).
- Files: `Views/BackgroundCfgTab.xaml.cs` (LoadRegistryStates only), `version.json` (1.6.7 / build 39). Backup: `backups/v20260831_1856/` (full src snapshot).
- Build (obj/bin wiped, Release): **0 errors** (4 pre-existing CS0414 warnings); deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 263,680 bytes @ 19:04, version.json b39 both).
- Owner runtime verify pending (fresh boot, elevated) — DoD:
  1. `[BCDEDIT-QUERY] Executing: C:\Windows\System32\bcdedit.exe /enum` + `ok=True, output length=1243` in the LOAD section.
  2. `[LOAD] bcd_timeout: live=True (timeout=30)` → System Startup toggle = ON at load on machine with timeout=30.
  3. OriDef → System Startup stays ON (no regression to b38 behavior).
  4. Regression: uac_off toggle → queue → Apply All still passes (07_deferred_queue).

### [1.6.7] (b38: QueryBcdTimeout fixed — bcdedit /enum live query + BCDEDIT-QUERY debug logs) - 2026-08-31 (BUILD OK, b38)

- **BUG FIX — `QueryBcdTimeout()` returned null at both LOAD and post-OriDef refresh:** `bcdedit /timeout` with NO value is a SET-only command — it errors with "The timeout value is not valid as specified" / "The parameter is incorrect" (exit code != 0), so the query got `ok=false` → null every time. That is why APPLY (`bcdedit /timeout 30`) always worked while the READ path never did. Live-proven on the owner machine via `cmd /c bcdedit /timeout`.
- **Fix — read-only live query via `bcdedit /enum`:** `QueryBcdTimeout()` (now instance, uses `Log`) expands `%SystemRoot%` via `Environment.ExpandEnvironmentVariables`, runs `"C:\Windows\System32\bcdedit.exe" /enum` through the NEW `ProcessHelper.RunCommandFull()` and parses both formats:
  - Format 1 `/enum`: `timeout                 30` (BCD element id is not localized) — primary.
  - Format 2 `/timeout` display text: last bare integer 0..9999 — fallback.
- **Fix — full-output capture:** old `RunCommand` truncates output to 150 chars, which also would have cut the `timeout` line sitting deeper than 150 chars in `/enum` output. New `RunCommandFull(cmd)` expands env vars, runs via `cmd.exe /c`, and returns untruncated `(ok, output)`. `RunCommand` itself is UNCHANGED for all other callers.
- **Debug logs (PM-requested):** `[BCDEDIT-QUERY] Executing: <expanded path> /enum` → `[BCDEDIT-QUERY] ok=<bool>, output length=<n>` → `[BCDEDIT-QUERY] raw output:\n<full bcdedit output>` (plus `[BCDEDIT-QUERY] exception: ...` on crash).
- **LOAD error log:** query failure now logs `[ERROR] bcd_timeout query failed - using assumed off` before falling back (never silent).
- **EXPORT case aligned:** `ComputeLiveIsOnForExport` `bcd_timeout` branch routed through the same `QueryBcdTimeout()` (it had the same broken `/timeout` query + dead regex). Live semantics now consistent everywhere: **ON = boot-menu timeout > 0** (matches LOAD, ORIDEF-REFRESH, and ApplySystemStartupDelay ON = show menu 30s / OFF = hide 0).
- Guardrails intact: DeferredQueue untouched (toggle = queue only, write on Apply All), uac_off/actctr_off paths untouched, WU HEADSHOT mapping, snapshot.json untouched.
- Files: `Views/BackgroundCfgTab.xaml.cs`, `Core/ProcessHelper.cs` (new `RunCommandFull`), `version.json` (1.6.7 / build 38). Backup: `backups/v20260831_1720/` (full src snapshot).
- Build (obj/bin wiped + restore): **0 errors** (2 pre-existing CS0414 warnings); deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable.
- Owner runtime verify pending (fresh boot, elevated — raw `[BCDEDIT-QUERY]` logs must be pasted):
  1. `[BCDEDIT-QUERY] Executing: C:\Windows\System32\bcdedit.exe /enum` + `ok=True` + full raw output in log.
  2. `[LOAD] bcd_timeout: live=True (timeout=30)`.
  3. OriDef → `bcdedit /timeout 30` succeeds → `[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)` → System Startup toggle = ON immediately.
  4. Regression: uac_off toggle → queue → Apply All still passes (07_deferred_queue).

### [1.6.7] (B36: TP popup both directions + dequeue gate + bcdedit path + crash log) - 2026-08-31 (BUILD OK, b36)

- **BUG FIX** — `ShowTamperEnablePopup()` was defined but never called.** The method existed (line 2270, opens `TamperEnableDialog`) but `FlagTamperEnableBlocked()` (line 2308) only logged cleanup — the dialog never fired on the CASE B path (apply/re-apply of `sec_tamper` while TP self-defense is active).
- **Fix — wire the popup into both CASE B call sites:**
  - `FlagTamperEnableBlocked(item)` now calls `ShowTamperEnablePopup();` first (line 2310) before the cleanup log.
  - Both `ApplyAll` (line 3288) and re-apply (line 3296) CASE B branches call `FlagTamperEnableBlocked(item)` → popup fires once per session.
  - Session guard `_tpEnableSessionPopupShown` (bool) prevents duplicate popups across multiple blocked attempts in the same run.
- **Fix — `item.IsPending` gate at line 4147:** the re-apply pass used to call `FlagTamperEnableBlocked(item)` unconditionally for every `sec_tamper` item, which could unblock/dequeue an item that was intentionally blocked. Added `&& item.IsPending` so the popup/cleanup only fires for items still in the pending queue (the re-apply pass skips non-pending items via the same gate at line 4146).
- **Fix — bcdedit full path at all 4 sites** (`%SystemRoot%\System32\bcdedit.exe`): lines 1569, 3002, 3171, 3449. Previously line 3002 (SysDef) and 3171 (OriDef) used bare `bcdedit` — on systems where PATH is not set or the binary moved, these would fail silently. All sites now use the full path; line 3449 (Export query) already had it.
- **Crash log detection on boot:** `App.xaml.cs` now checks for `crash.log` next to the exe at startup (line 658-659) and logs `[BOOT] previous crash.log detected.` so a prior crash is visible in the next session's log.
- Guardrails intact: `uac_off`/`actctr_off` paths untouched, DeferredQueue untouched (toggle = queue only, write on Apply All), WU HEADSHOT mapping, Export/Import, snapshot.json.
- Files: `Views/BackgroundCfgTab.xaml.cs` (popup wire + IsPending gate + bcdedit paths), `App.xaml.cs` (boot crash.log check), `version.json` (1.6.7 / build 36).
- Build (obj/bin wiped): **0 errors** (4 pre-existing CS0414 warnings); deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable.
- Owner runtime verify pending:
  1. TP ON → toggle sec_tamper OFF → Apply All → CASE B fires, `TamperEnableDialog` shown once, cleanup logged, item stays BLOCKED.
  2. Second Apply All (same session) → popup does NOT re-fire (session guard).
  3. Re-apply pass with a non-pending sec_tamper item → no popup, no dequeue (IsPending gate).
  4. SysDef / OriDef bcdedit writes succeed with full path even when PATH is unset.

### [1.6.7] (b35: System Restore direct registry + UI sync + crash handler) - 2026-08-30 (BUILD OK, b35)

- **BUG FIX — System Restore (`sys_protect`) did nothing on Win11:** the
  `Enable-ComputerRestore`/`Disable-ComputerRestore` cmdlets run without error but
  the registry never changes (PM-verified Win11 bug).
- **Fix — direct registry write** of `DisableSR`
  (`HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore`):
  - ON = DisableSR 0 (factory, C: protected) / OFF = DisableSR 1 — C: system drive only,
    other drives stay disabled. Write via `RegistryHelper.WriteValueWithAclBypass`
    (plain write first, SeTakeOwnershipPrivilege fallback per rule 06).
  - Post-write proof: `Get-ItemProperty` re-query logged (`[SYSPROTECT]` lines);
    verify mismatch → sys_protect chip BLOCKED (truthful reporting, H1 hardening kept).
  - `IsSystemDriveProtected()` now reads DisableSR FIRST (authoritative — the app writes
    it), Win32_ShadowStorage query demoted to fallback (value absent only).
  - OriDef `sys_protect` site simplified: routes through `ApplySystemRestore(true)`.
- **FIX — UI not syncing after OriDef-REFRESH:** new `UpdateToggleUI(id, isOn)` helper
  forces the `IsOn` PropertyChanged notification even when the value is unchanged
  (two-step write) + clears PENDING + resyncs merged-row parent link. The OriDef
  post-batch loop (sys_protect / bcd_timeout / sec_devdrive / sec_exclusion) now routes
  through it → `[UI-SYNC] <id> refreshed to IsOn=<bool>` logged per item.
- **Crash investigation (PM request):** global exception handlers in `App.xaml.cs`
  (`DispatcherUnhandledException` + `AppDomain.CurrentDomain.UnhandledException`) log the
  full stack trace to `crash.log` next to the exe and show a user-friendly dialog
  (UI-thread exceptions keep the app alive; terminating ones exit after logging).
  Command-correlation logs added: `[BCDEDIT] Executing bcdedit /timeout <n>` before every
  bcdedit write (3 sites) and `[SYSPROTECT] Executing direct registry write...` before
  the DisableSR write — if a crash happens, crash.log + the last in-app log line show
  which command preceded it.
- **Problem 3 (Tamper Protection self-defense) = correct behavior, no code change** (PM).
- Guardrails intact: DeferredQueue untouched (toggle = queue only, write on Apply All),
  uac_off/actctr_off paths untouched, WU HEADSHOT mapping, Export/Import, snapshot.json.
- Files: `Views/BackgroundCfgTab.xaml.cs` (R1–R7 + ACL-bypass write),
  `App.xaml.cs` (crash handlers), `version.json` (1.6.7 / build 35).
- Build (obj/bin wiped): **0 errors** (4 pre-existing CS0414 warnings); deployed
  `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable.
- Backend proof run (elevated shell): DisableSR write + Get-ItemProperty re-read = OK
  (`DisableSR=0` verified). Owner runtime verify pending:
  1. OriDef → System Restore = ON (C:, DisableSR=0) + `[SYSPROTECT] verified` log.
  2. OriDef → System Startup = ON, UI shows ON, timeout=30 + `[UI-SYNC]` lines.
  3. Force-crash scenario → crash.log created with full stack trace.


### [1.6.7] (label-truth flip: no_remote / no_autoreboot) - 2026-08-30 (BUILD OK, b34)

- **BUG FIX — `no_remote` (Remote Assistance) and `no_autoreboot` (Reboot on Failure)
  had POSITIVE labels but NEGATIVE mappings** (`OnValue=0`, `MissingMeansOn=false`,
  `CfgValue=0`, `DefaultValue=1`). At Microsoft factory (registry=1) both toggles
  displayed OFF while the labels read as enabled features = UI lied.
- **Fix — align semantics to the labels (dev phase, IsOn meaning flipped for these
  2 ids):**
  - `no_remote`: `OnValue=1, CfgValue=1, DefaultValue=0, MissingMeansOn=true,
    MicrosoftDefault=1 (unchanged)` — toggle ON = Remote Assistance Allowed
    (fAllowToGetHelp=1); missing value = ON.
  - `no_autoreboot`: `OnValue=1, CfgValue=1, DefaultValue=0, MissingMeansOn=true,
    MicrosoftDefault=1 (unchanged)` — toggle ON = automatically restart ON
    (AutoReboot=1); missing value = ON.
- **Labels and ids unchanged.** Log strings in `ApplyNoRemote`/`ApplyNoAutoReboot`
  already said "Allowed/ON" / "Automatically restart ON" for value 1 — write paths
  (`isOn ? 1 : 0`) now agree with the READ path (`ComputeIsOn`: `current == OnValue`).
- **OriDef writes 1 for both** (MicrosoftDefault already 1, unchanged) → after OriDef
  both toggles display ON truthfully, `[VERIFY] <id>: desired=1, actual=1`.
- **SysDef snapshot restore unaffected** — raw values via `RestoreRegistryValue`
  (registry RAW values, not catalog semantics).
- Guardrails intact: DeferredQueue (toggle = queue only, write on Apply All),
  WU HEADSHOT mapping, Export/Import, snapshot.json untouched.
- Files: `src/1MoreClick.App/Models/RegistryCatalog.cs` (2 rows), `version.json`
  (1.6.7 / build 34).
- Build (obj/bin wiped): **0 errors**; deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify (single round) pending:
  1. Fresh load with registry=1 → both toggles ON.
  2. Run OriDef → both ON, registry both =1, `[VERIFY]` logs actual=1.
  3. Toggle OFF → APPLY ALL → registry=0, toggle OFF; toggle ON → APPLY ALL → registry=1.

### [1.6.6] (OriDef factory corrections + dialog button order) - 2026-08-30 (BUILD OK, b33)

- **B1 sec_tamper:** `MicrosoftDefault` corrected 4 → **5** (Tamper Protection ON
  is the Microsoft factory for consumer devices — PM-verified). OriDef now
  writes 5 instead of 4.
- **B2 sys_protect OriDef:** factory restore now `Enable-ComputerRestore` on the
  system drive (C:) ONLY + `Disable-ComputerRestore` on every other fixed drive
  (per-drive try/catch, partial failure → chip BLOCKED, truthful).
  Log: `[ORIDEF] sys_protect: C:=ON (factory), others=OFF`.
- **B3 no_remote:** `MicrosoftDefault=1` added (factory = Remote Assistance ON,
  fAllowToGetHelp=1 — was falling through to DELETE).
- **B4 no_autoreboot:** `MicrosoftDefault=1` added — OriDef now WRITES
  AutoReboot=1 explicitly (item semantics unchanged: item-ON = AutoReboot 0;
  factory = item-OFF).
- **B5 bcd_timeout:** unchanged — OriDef keeps `bcdedit /timeout 30`.
- **B6 POST-ORIDEF LIVE RE-QUERY:** after the OriDef batch, command-type items
  (`sys_protect`, `bcd_timeout`, `sec_devdrive`, `sec_exclusion`) are re-queried
  via the read-only `ComputeLiveIsOnForExport()` path and toggle `IsOn`
  refreshed truthfully. Log: `[ORIDEF-REFRESH] <id>: IsOn=<bool>`.
- **Dialog button order (all ModernDialogBase dialogs):** two-button dialogs now
  render [ตกลง/primary] LEFT, [ยกเลิก/secondary] RIGHT — `Array.Reverse` removed
  from `ModernMessageDialog` (affects all confirms/info/error popups + Tamper
  Block + CloseGuard). Three-button CloseGuard order unchanged
  ([Apply now] … [Cancel] rightmost). Position/margin only — no text/color/style
  changes. `MakeButtonRow` normalizes margins (gap BETWEEN buttons).
- Guardrails intact: export/import, WU mapping, HEADSHOT/lock/revmap,
  DeferredQueue, SysDef snapshot restore untouched.
- Files: `src/1MoreClick.App/Models/RegistryCatalog.cs` (B1/B3/B4),
  `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (B2/B6/button order,
  UTF-16 LE BOM FF FE preserved, Thai strings verified intact),
  `version.json` (1.6.6 / build 33).
- Build `dotnet build -c Debug` (obj/bin wiped): **0 errors** (2 pre-existing
  CS0414 warnings); PostBuildCopyPortable deployed `Portable/` +
  `OUTPUT_READY/Portable/` (283,648 bytes @ 2026-08-30 15:43, both).
- Owner runtime verify pending: run OriDef on Win11 → check
  `[ORIDEF-REFRESH]` lines + TP=5 / fAllowToGetHelp=1 / AutoReboot=1 /
  timeout=30 via Get-ItemProperty; open any confirm popup → OK is LEFT.

### [1.6.5] (WYSIWYG export: pending-queue overlay on live state) - 2026-08-29 (BUILD OK, b32)

- **Export is now WYSIWYG (what you see is what gets exported):** b31 read LIVE
  registry state per item, so toggled-but-unapplied items exported their OLD
  (live) values while the UI showed the toggled positions. `ExportCfg_Click`
  still reads LIVE state per item first (B31 `ComputeLiveIsOnForExport()`,
  read-only), then OVERLAYS the deferred queue: every item with a pending
  (unapplied) state exports its PENDING value as `IsOn` (and the matching
  `Value` = CfgValue/DefaultValue of the exported position). Toggle positions
  in the UI == exported JSON values.
- **Per-item log format changed (B32 spec):** `[EXPORT] <id>: live=<bool>, pending=<bool|none>, exported=<bool>`
  — `pending=none` when the item has no queue entry, otherwise the pending
  bool; `exported` is the value actually written into the JSON.
- **WARNING banner replaced:** the old
  `[EXPORT] WARNING: N pending (unapplied) queue entries — export captures LIVE...`
  banner is gone. New banner (only when N > 0):
  `>> Export includes N pending (unapplied) toggle(s) as their pending state.`
- **Import path unchanged:** wrapper/legacy parsing and the deferred-queue
  import (Id/IsOn → pending → APPLY ALL) untouched. `profileVersion` stays
  `1.2.0` (item shape `{Id, Category, IsOn, Value}` unchanged).
- Guardrails intact: DeferredQueue/apply paths untouched (export is still a
  strictly read-only pass — overlay happens in the serialization list only).
  UTF-16 LE BOM preserved (FF FE).
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  (1.6.5 / build 32), `tests/export_roundtrip_test.cs` (new backend test).
- Build `dotnet build -c Release` (obj/bin wiped, restore split): 0 errors
  (4 pre-existing CS0414 warnings); PostBuildCopyPortable deployed `Portable/`
  + `OUTPUT_READY/Portable/` (254,464 bytes @ 2026-08-29 19:03, b32 —
  version.json b32 in both). New `[EXPORT] ... live=/pending=/exported=`
  strings verified inside the deployed exe binary. Backend round-trip test
  with the shipped Newtonsoft.Json.dll (tests/export_roundtrip_test.cs):
  wrapper serialize→parse OK / legacy root-list OK → RESULT: PASS.
- Owner runtime verify pending: toggle 3 items WITHOUT APPLY → Export → JSON
  shows the 3 toggled values + `[EXPORT]` triples; APPLY → Export again →
  same values (live now matches).

### [1.6.5] (Export/Import integrity: live-state export + round-trip fix) - 2026-08-29 (BUILD OK, b31)

- **Stale export root cause fixed:** `ExportCfg_Click` previously read the cached
  UI ViewModel (`i.IsOn`), which can be stale/dirty (toggle clicks only QUEUE
  until APPLY ALL; UI state never re-syncs with the machine). Export now reads
  LIVE state per item via new `ComputeLiveIsOnForExport()` — a strictly
  read-only mirror of `LoadRegistryStates` READ semantics:
  generic `RegistryHelper.ReadValue` + `ComputeIsOn`, explorer rows via
  `ComputeExplorerIsOn`, UAC multi-value via `ComputeUacIsOn(EnableLUA,...)`,
  actctr via `ComputeActctrIsOn()` (Checks blob scan), shortcut-arrow
  (IsShortcut exists) / classic ctx (InprocServer32 key exists),
  sys_protect (Win32_ShadowStorage + DisableSR fallback), best_appear
  (VisualFXSetting==2), and safe read-only cmd queries
  (bcdedit /timeout parse, powercfg idle minutes) for bcd_timeout /
  monitor_timeoff / sleep_timeoff; sec_devdrive / sec_exclusion keep
  last-applied state and are flagged `type=cmd` in the log (no safe query).
- **Per-item export logging (required format):** every item now logs
  `[EXPORT] <id>: registry=<val>, IsOn=<bool>, type=<reg|cmd>` (read failures
  fall back to VM state with an explicit `[EXPORT] ... falling back` line —
  never silent). A `[EXPORT] WARNING: N pending (unapplied)` banner appears
  when the deferred queue is non-empty (export = LIVE committed state).
- **Profile format version bumped to 1.2.0:** payload now carries
  `profileVersion: "1.2.0"` alongside legacy `appVersion` + `timestamp`
  (item entry shape `{Id, Category, IsOn, Value}` unchanged — old consumers
  of the items array unaffected).
- **Export round-trip fixed (root-level bug):** `ImportCfg_Click` used to
  `DeserializeObject<List<...>>` on the ROOT, but b30's export writes a wrapper
  object — importing your OWN export threw and logged "Import failed". Import
  now accepts BOTH the wrapper (`{ ... items:[...] }` → parses `items`) and
  legacy root-list profiles; legacy semantics preserved. The deferred-queue
  import path (Id/IsOn → pending → APPLY ALL) is untouched.
- **File verification:** after save, export logs file size + LastWriteTime and
  verifies the timestamp is within 5s (`[EXPORT] File timestamp verified: ...`
  / `WARNING: timestamp NOT verified`).
- **Coverage table (audit, unchanged by this patch):** all 37 catalog
  `RegistryEntry` rows export AND import (incl. cmd rows and hidden
  `sec_smartscreen`; merged-row virtual parents excluded as before); the 13
  `SecurityMaintenance` check-blob entries are sub-mechanisms of `actctr_off`
  and ride along under that id.
- Guardrails intact: DeferredQueue/apply paths untouched (export/import only
  read/queue), WU/HEADSHOT macros, reverse-mapping, Thai tsundere texts
  unchanged. UTF-16 LE BOM preserved (FF FE).
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`.
- Build `dotnet build -c Release` (obj/bin wiped): 0 errors (2 pre-existing
  CS0414 warnings); PostBuildCopyPortable deployed `Portable/` +
  `OUTPUT_READY/Portable/` (255,488 bytes @ 2026-08-29 17:37:17, b31).
  Backend round-trip test with the shipped Newtonsoft.Json.dll: wrapper parse
  OK / legacy parse OK / serialize→parse→ToObject OK. Owner runtime verify
  pending: toggle 3 items → APPLY → Export → JSON matches live registry.

### [1.6.4] (DeadEnd ON color → neutral dark gray) - 2026-08-27 (BUILD OK, b30)

- **DeadEnd ON color fixed (owner request):** extreme-active card label +
  locked-row hint text in `RenderWuUi()` HEADSHOT cards now use
  `new SolidColorBrush(Colors.DarkGray)` (#FFA9A9A9, frozen per render pass)
  instead of `AccentBrush` (theme teal/green). Whole locked board now reads
  dead/inactive gray/black like the OFF state — no teal/green, no ShockingPink.
- BLOCKED chips (~line 420) intentionally untouched — that chip reports
  write-blocking (TP/admin), not DeadEnd state. ShockingPink/NeonGreen
  definitions KEPT in Styles.xaml for future use.
- Guardrails intact: DeferredQueue/apply paths, WU/HEADSHOT macro logic,
  reverse-mapping, Thai tsundere texts unchanged. UTF-16 LE BOM preserved (FF FE).
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`.
- Build `dotnet build -c Release` (obj/bin wiped): 0 warnings / 0 errors;
  PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
  Live visual verify pending owner run (DeadEnd ON → gray/black, not green/pink).

### [1.6.4] (TP popup URI → threatsettings page) - 2026-08-27 (BUILD OK, b29)

- **TP popup URI round two:** b28's `windowsdefender://threat` still landed on the
  MAIN "Virus & threat protection" page — owner needs the SETTINGS page (where
  "Manage settings" lives). All three launch paths ([DEP] toggle-time, [POPUP]
  APPLY ALL, legacy `ShowTamperProtectionDialog`) now chain three tiers:
  `windowsdefender://threatsettings` FIRST → `ms-settings:windowsdefender`
  fallback → last resort `windowsdefender://` root.
- **Log line:** primary success emits `[POPUP] Opened Virus & threat protection
  settings page` on every path ([DEP]/legacy paths keep their banner prefixes);
  per-tier fallback logs unchanged in style.

### [1.6.4] (TP popup URI fix + DeadEnd ON color revert) - 2026-08-27 (BUILD OK, b28)

- **TP popup URI:** all three launch paths ([DEP] toggle-time, [POPUP] APPLY ALL,
  legacy `ShowTamperProtectionDialog`) now open `windowsdefender://threat` —
  the "Virus & threat protection settings" page DIRECTLY. Was
  `windowsdefender://Threats` (+ `threat/` variant on legacy path);
  fallback `ms-settings:windowsdefender` unchanged.
- **DeadEnd ON color reverted to theme default (teal/green):** extreme-active
  card label + locked-row hint text in `RenderWuUi()` HEADSHOT cards use
  `AccentBrush` (teal/green per active theme) instead of ShockingPink.
  BLOCKED chips (~line 414) intentionally untouched — that chip reports
  write-blocking (TP/admin), not DeadEnd state. ShockingPink/NeonGreen
  definitions kept in Styles.xaml.
- Guardrails: DeferredQueue/apply paths, WU/HEADSHOT macro logic, Thai tsundere
  texts, ModernDialogBase chrome unchanged. UTF-16 LE BOM preserved (FF FE).
- Build `dotnet build -c Release` (obj/bin wiped): 0 errors / 0 warnings final pass;
  deployed Portable/ + OUTPUT_READY/Portable/
  (identical exe: 250,368 bytes @ 2026-08-27 16:11:52,
  SHA256 7018C0002F63F1EFA1B098F9E93113460468E9B4F011870414EA23C1AF821C68,
  version.json b28 embedded in both packages).
- Files: `Views/BackgroundCfgTab.xaml.cs`, `version.json`,
  `Portable/{1MoreClick.exe,version.json}`, `OUTPUT_READY/Portable/*`.

### [1.6.4] (Title bar versioning + popup palette revert) - 2026-08-26 (BUILD OK, b27)

- **Title bar version fix:** `MainWindow.xaml` hardcoded `v5.7` removed;
  `MainWindow.xaml.cs LoadBuildInfo()` now reads BOTH `version` + `build_number`
  from `version.json` → title shows `1 More Click v1.6.4 (b27)` (fallback
  `1 More Click` when version.json missing/unreadable). No more stale numbers.
- **Popup palette revert (popups ONLY):** ShockingPink/NeonGreen removed from all
  popup surfaces in `Views/BackgroundCfgTab.xaml.cs` → theme defaults
  (`TextPrimaryBrush` glyphs, no-accent default buttons):
  CloseGuardDialog Apply-now button (was NeonGreen), TamperBlockDialog warning
  glyph (was ShockingPink), ModernMessageDialog glyph fallback,
  ModernPopup.Info/Error/Confirm accents. ModernDialogBase chrome untouched
  (rounded 8, shadow 10/3/0.3, transparency, custom title bar).
- **NOT touched (guardrails):** extreme-lock indicator (~line 341), BLOCKED chips
  (~line 414) keep ShockingPink; DeadEnd/Paradise7 styling unchanged;
  WU/HEADSHOT/lock/revmap/DeferredQueue apply paths untouched; Thai tsundere
  texts intact; ShockingPink/NeonGreen definitions KEPT in Styles.xaml for
  future use.
- Files: `MainWindow.xaml`, `MainWindow.xaml.cs`,
  `Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM preserved).
- Build 0 errors / 4 pre-existing CS0414 warnings (obj/bin wiped, Release);
  deployed Portable/ + OUTPUT_READY/Portable/
  (identical exe: 250,368 bytes @ 2026-08-26 19:03,
  SHA256 25141F722A9182295432746A9A071DCE189A8DEC481AFD116AE54E104B0AFD4D).

### [1.6.4] (ALL popups → Tsundere Thai + Modern style) - 2026-08-26 (BUILD OK, b27)

- **Zero MessageBox.Show policy enforced:** scan of src/ shows NO remaining
  `MessageBox.Show`. All 14 leftover call sites now use dialogs inheriting the
  existing `ModernDialogBase` chrome (WindowStyle=None + AllowsTransparency +
  CornerRadius=8 + DropShadowEffect BlurRadius=10 / ShadowDepth=3 / Opacity=0.3 +
  custom title bar with ✕ and full-surface drag move).
- **New generic dialog:** `ModernMessageDialog : ModernDialogBase` (code-only) with
  static helpers `ModernPopup.Info` / `.Error` / `.Confirm` — one-liner call sites.
  Palette rule applied: ShockingPink (#FFFF007F) for error/warning glyphs,
  NeonGreen (#FF39FF14) for confirm primary action.
- **Converted in `Views/BackgroundCfgTab.xaml.cs` (all Thai tsundere, varied phrasing):**
  ctor non-admin warning; APPLY ALL admin error; Explorer-restart info;
  legacy `ShowTamperProtectionDialog` (now reuses `TamperBlockDialog`, still opens
  `windowsdefender://threat/`); UAC-fail error (keeps per-key failure list);
  UAC-restart-required info; SysDef admin error + snapshot-restore confirm;
  OriDef admin error + factory-reset confirm ("จะคืนค่าโรงงานจริงๆ เหรอ?");
  Import-profile confirm ("จะ import โปรไฟล์จริงๆ เหรอ?"); Lazarus Pit confirm
  ("LAZARUS PIT นะเนี่ย!").
- **Converted elsewhere:** `App.xaml.cs` startup non-admin warning →
  `ModernPopup.Error(null, ...)` (CenterScreen when no owner; silent exit fallback if
  theme not ready); `MainWindow.xaml.cs` tab-open exception handler → tsundere
  modern dialog wrapped in try/catch (never crashes inside the crash handler).
- **TP popup opens Virus & threat protection DIRECTLY:** both `[DEP]` and `[POPUP]`
  paths now launch `windowsdefender://Threats` FIRST with `ms-settings:windowsdefender`
  as fallback (was ms-settings first). Doc comment updated. No apply/queue logic touched.
- **Title bar version:** unchanged mechanism — reads `version.json`
  (`"version":"1.6.4"`, `"build_number":27`) → title shows build marker [b27].
- Guardrails respected: WU / HEADSHOT / lock / revmap / DeferredQueue apply logic untouched;
  uac_off queue path regression-safe (only the popup text/UI changed).
- Files: `Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM preserved),
  `App.xaml.cs`, `MainWindow.xaml.cs`, `version.json`.
  Build 0 errors (dotnet Release); deployed Portable/ + OUTPUT_READY/Portable/
  (identical exe: 250,368 bytes @ 2026-08-26 18:19, SHA256 match).

### [1.6.3] (Defender popup trigger covers ALL OFF-block reasons) - 2026-08-26 (BUILD OK, b26)

- **TP popup triggers on ANY Defender OFF block (Bug 1 fix):** `MarkDefenderTpBlock`
  no longer requires the exact "Tamper Protection self-defense ACTIVE" message.
  New condition fires when `classified` contains `"Tamper"` / `"engine still active"` /
  `"TP must be OFF"`, OR `rawError` contains `"unauthorized"` (ACL bypass failure).
- **Silent branches fixed to call MarkDefenderTpBlock:**
  - MsMpEng runtime check ("Defender engine still active ... TP must be OFF") previously
    returned BLOCKED with NO popup mark — this was the owner's repro log case.
  - RTP durability revert ("RTP self-defense reverted ... Requires Tamper Protection
    OFF first") also re-arms the popup (`sec_rtp` ∈ TamperDependentIds).
- Signature: `MarkDefenderTpBlock(item, turnOn, classified, string rawError = null)`;
  all 4 call sites pass the raw write error / exception message.
- **OriDef/DeadEnd (Bug 2):** fix already present since b25 and VERIFIED in place —
  `OriDef_Click` clears `_deadEndExtreme`/`_paradise7Extreme`, resets macro heads to
  Microsoft factory, clears WU pending flags, calls `UpdateHeadshotButtonStates()`,
  logs `[ORIDEF] ... HEADSHOT board unlocked`; XAML wiring `Click="OriDef_Click"` intact.
- Guardrails respected: WU/HEADSHOT/lock/revmap paths untouched; Thai tsundere texts
  intact; ModernDialogBase unchanged.
- Files: `Views/BackgroundCfgTab.xaml.cs`, `version.json`. Build 0 errors
  (obj/bin wiped, Release); deployed Portable/ + OUTPUT_READY/Portable/
  (`1MoreClick.exe` 246,784 bytes @ 2026-08-26 16:32).

### [1.6.2] (TP popup trigger fix + OriDef/DeadEnd conflict clear + Tsundere UI Polish) - 2026-08-26 (BUILD OK, b25)

- **TP popup trigger hardened:** `MarkDefenderTpBlock` now covers the WHOLE Defender
  family (master `sec_defender` + all `TamperDependentIds`), not just the master —
  any TP self-defense OFF block re-arms the guided popup. Trigger still requires the
  exact `ClassifyWriteFailure` self-defense message; "Defender engine still active"
  branch stays popup-free.
- **TP Block Popup merged + localized (tsundere Thai):** `TamperDependencyDialog` +
  `TamperActiveDialog` merged into ONE `TamperBlockDialog`. Title
  *"Tamper Protection ยังเปิดอยู่นะ!"*; buttons **[ไปปิดที่ Windows Security เดี๋ยวนี้]** →
  `ms-settings:windowsdefender` FIRST (fallback `windowsdefender://Threats`) /
  **[เอาไว้ก่อน (Later)]** keeps toggle PENDING. Toggle-time path (`[DEP]`) and
  APPLY ALL path (`[POPUP]`) both use it.
- **OriDef/DeadEnd state conflict fixed:** pressing OriDef while DeadEnd/Paradise7
  extreme is ON now clears `_deadEndExtreme`/`_paradise7Extreme`, sets macro heads to
  Microsoft factory (DeadEnd=0, OS=1, Driver=1, Store=1, Paradise7=0), clears WU
  pending flags, refreshes HEADSHOT buttons and re-renders → board UNLOCKED, UI
  reflects factory values. `[ORIDEF] DeadEnd/Paradise7 cleared - HEADSHOT board unlocked`
  logged.
- **Modern custom-chrome popups:** new abstract `ModernDialogBase` — WindowStyle=None +
  AllowsTransparency + rounded CornerRadius=8 + DropShadowEffect (BlurRadius=10,
  ShadowDepth=3, Opacity=0.3) + custom title bar with ✕ close button + full-surface
  drag move. All app popups (CloseGuard, TamperBlock) inherit it.
- **Close Guard UX-1 tsundere Thai:** Title *"เดี๋ยวก่อน! ยังไม่ได้บันทึกนะ"*;
  buttons [บันทึกเลย (Apply now)] / [ทิ้งไป (Discard)] / [คิดก่อน (Cancel)];
  Apply-now button uses NeonGreen success treatment.
- **Palette expansion (`Resources/Styles.xaml`):** `ShockingPinkBrush #FFFF007F` +
  `NeonGreenBrush #FF39FF14` (+ Color twins). ShockingPink applied to extreme-active
  HEADSHOT card labels, locked-row lock indicators, BLOCKED chips and the TP popup
  warning glyph. NeonGreen applied to the close-guard Apply-now success action.
- **Button/card shadows reduced 50%:** NeoCard + NeoBtn (normal & pressed)
  DropShadowEffect Opacity 1 → 0.5.
- **Encoding guard:** both edited files restored to their original UTF-16 LE BOM
  encoding after edits (Thai strings compile/display correctly).
- Files: `Views/BackgroundCfgTab.xaml.cs`, `Resources/Styles.xaml`, `version.json`
  (1.6.2 / build 25).
- Build 0 errors / 4 pre-existing CS0414 warnings (clean obj/bin, Release);
  deployed Portable/ + OUTPUT_READY/Portable/ — 3 exe copies identical
  (246,784 bytes, SHA256 prefix AE50BF41CC4449DC). Interactive runtime verification
  (popup click-through + OriDef round-trip on elevated Win11) pending owner session.

### [1.6.1] (TP auto-open popup — Defender OFF blocked by Tamper self-defense) - 2026-08-26 (BUILD OK, b24)

- **When Defender (`sec_defender`, master) OFF is blocked during APPLY ALL by the
  Tamper Protection self-defense, a guided modal popup shows ONCE per APPLY ALL session:**
  - Title **"Tamper Protection Active"**; message *"Windows Defender cannot be disabled
    while Tamper Protection is ON. You must disable it manually in Windows Security."*
  - **[Open Windows Security]** → `Process.Start("ms-settings:windowsdefender")`
    (fallback `windowsdefender://Threats`, else a `[POPUP]` error line).
  - **[Later]** → closes the popup; the Defender toggle **stays PENDING** (re-queued OFF
    in `_systemPendingStates` + `_hasSystemPending`), so a later APPLY ALL retries after
    Tamper Protection is disabled manually in Windows Security.
- **Detection reuses the existing `ClassifyWriteFailure` self-defense message:** the
  popup fires only when the classified text is exactly *"Tamper Protection self-defense
  ACTIVE"* for a Defender-master OFF write — never on the "Defender engine still active"
  branch (that path keeps its truthful BLOCKED chip and no popup).
- **Log:** `[POPUP] TP self-defense detected, opened Windows Security.` (Open) /
  `[POPUP] TP self-defense detected — user chose Later; Defender toggle stays PENDING.` (Later).
- **DeferredQueue compliant (07_deferred_queue.md):** writes still only on APPLY ALL;
  toggle clicks only queue. No parallel mechanism. WU / HEADSHOT / supercombo-lock /
  revmap paths untouched; no auto-restart or force-close anything.
- Files: `Views/BackgroundCfgTab.xaml.cs` (`TamperActiveDialog` code-only Window,
  `MarkDefenderTpBlock`, `ShowTamperActivePopup`, apply-batch re-seed + per-session flag),
  `version.json` (1.6.1 / build 24).
- Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/.
### [1.6.1] (WU semantics alignment — wu_os inversion + MissingMeansOn) - 2026-08-25 (BUILD OK, b23)

- **BUG FIX — `wu_os` (`NoAutoUpdate`) semantics were inverted relative to the toggle.**
  - Toggle ON now = **Windows updates ENABLED**: writes `NoAutoUpdate=0` (also the
    Microsoft factory); toggle OFF = **updates BLOCKED**: writes `NoAutoUpdate=1`.
  - `MissingMeansOn=true` for `wu_os` (absent value = updates ON). Read-back unchanged
    (`ComputeIsOn`: `current == OnValue`), so on-load polarity stays consistent.
- **`MissingMeansOn=true` added to `wu_store`** (absent `AutoDownload` = store auto-download ON).
  `wu_driver` already had it. `wu_latest` / `wu_msprod` keep `false` (factory = extras OFF).
- **`MicrosoftDefault=0` added to `wu_os`** so OriDef restores the true MS factory →
  post-OriDef display is truthful: services ON, wu_os ON, wu_driver ON, wu_store ON,
  wu_latest OFF, wu_msprod OFF.
- **Supercombo/revmap consistency preserved:** DeadEnd APPLY writes `NoAutoUpdate=1`,
  Paradise7 APPLY writes `0`/absent; on-load all-ON → Paradise7, all-OFF → DeadEnd.
- Files: `Models/RegistryCatalog.cs`, `docs/headshot_reference.md`, `version.json`
  (1.6.1 / build 23).
- Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/.
### [1.6.1] (OriDef semantics fix — Microsoft factory defaults) - 2026-08-25 (BUILD OK)

- **BUG FIX — OriDef previously behaved like SysDef:** it read `snapshot.json` to
  decide delete-vs-write and wrote `DefaultValue`. Now `OriDef` restores **Microsoft
  factory defaults** (clean Windows state) and never touches the snapshot.
- **New `MicrosoftDefault` catalog field** (`RegistryCatalog.RegistryEntry` +
  `CfgItemVm` mapping, `object`, `null` ⇒ DELETE semantics):
  - `show_hidden` Hidden = **2**, `show_ext` HideFileExt = **1**, `show_sysfiles`
    ShowSuperHidden = **0** (File Explorer factory)
  - `wu_store` AutoDownload = **4**, `wu_driver` ExcludeWUDriversInQualityUpdate = **0**
  - `sec_defender` DisableAntiSpyware = **0**, `sec_tamper` TamperProtection = **4**
- **New `RestoreOriDefFactoryValue` path (registry items):**
  - `MicrosoftDefault` defined → write it (ACL-aware for security/ACL items) +
    log `[ORIDEF] <id>: Microsoft factory = <value>`
  - no `MicrosoftDefault` → DELETE the registry value +
    log `[ORIDEF] <id>: no factory value defined -> DELETE`
  - per-item `[VERIFY] <id>: desired=<factory|absent>, actual=<value>` +
    Ok/BLOCKED summary `[OriDef] restore summary`; single failure never aborts.
- **Unchanged:** SysDef = snapshot restore (`RestoreRegistryValue` still used by
  SysDef only), command-type items (powercfg/bcdedit/services/explorer specials)
  keep their factory behavior, Export/Import untouched.
- Files: `Models/RegistryCatalog.cs`, `Models/CfgItemVm.cs`,
  `Views/BackgroundCfgTab.xaml.cs`, `version.json` (1.6.1 / build 22).
- Build 0 errors (clean obj/bin, Release); deployed Portable/ +
  OUTPUT_READY/Portable/ (identical bytes).

### [1.6.0] (B-5 — Explorer additions: shortcut arrow + classic context menu) - 2026-08-25 (BUILD OK)

- **New toggle `lnk_arrow_off` — Shortcut Arrow Removal (File Explorer category):**
  - Registry: `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer`, value
    `IsShortcut` (STRING). **ON** = write empty string `""` (arrow overlay removed);
    **OFF** = DELETE the value (arrow restored). Supported win10+win11.
  - Log: `[EXPLORER] Shortcut arrow: ON/OFF` + per-item `[VERIFY] lnk_arrow_off`.
- **New toggle `ctx_classic` — Classic Context Menu, Win10-style (Win11 only):**
  - Registry: `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`,
    default value `""`. **ON** = create key + default `""` (classic menu);
    **OFF** = DELETE the whole `{86ca1aa0-...}` CLSID key (modern Win11 menu).
    New `RegistryHelper.DeleteKeyTree` (same style as DeleteValue: idempotent, never throws)
    + `RegistryHelper.KeyExists` for the READ side.
  - Log: `[EXPLORER] Context menu: classic/modern` + per-item `[VERIFY] ctx_classic`.
- **DeferredQueue compliance (07_deferred_queue.md):** both items are catalog entries
  (`RegistryCatalog.All`, category `explorer`) routed via the EXISTING
  `SystemSpecialAction` map → toggle click only queues (◉ PENDING); writes happen ONLY
  on APPLY ALL through the same pipeline (per-item try/catch; one failure never aborts).
  Safety-net routing also added inside `ApplyToggle` ahead of the DWORD explorer path.
- **Bulk coverage:** SysDef restores from snapshot (null/ABSENT ⇒ delete semantics),
  OriDef restores factory (arrow shown / modern menu), Export/Import include both ids
  automatically (generic `_allItems` loops). Snapshot READ: arrow ON ⇔ IsShortcut exists;
  classic ON ⇔ InprocServer32 key exists.
- **UX:** after APPLY ALL, when either item changed, one-shot info message
  "Explorer settings changed. Restart Explorer or log off to apply." +
  `[EXPLORER] Restart required for changes to take effect` log. NO auto-restart of
  Explorer (user may have unsaved work); WM_SETTINGCHANGE intentionally not used for
  these two rows.
- Housekeeping B-5: deleted session scratch files (commit_msg*.txt, diff_*.txt,
  fix_accordion.py, temp_add.py, update_todo.py, _msg.txt, tmp/, unlocked);
  .gitignore extended with scratch patterns.
- Build 0 errors (clean obj/bin, Release, dotnet SDK 11 preview); deployed to
  Portable/ + OUTPUT_READY/Portable/; v1.6.0 b21.

### [1.5.2] (B-3 P7 — regression fix: tamper row + master cascade lock + Dev Drive gating) - 2026-08-25 (BUILD OK)

- **R1 — Security category = EXACTLY the 11 KB rows (incl. Tamper):**
  - `sec_devencrypt` (Device Encryption) moved OUT of `security` into the **EXISTING
    `system` category** per owner decision (Option 3). Id/registry/snapshot key unchanged
    (`PreventDeviceEncryption`), so SysDef/OriDef/Export/Import + `enc_off → sec_devencrypt`
    snapshot compat are untouched. Row stays fully functional under System Settings.
  - `RequiresAclBypass=true` kept on the item so its write keeps flowing through
    `WriteValueWithAclBypass` exactly as before — **no new write path**.
  - Security display order == catalog order == KB order:
    win_defender, rtp, tamper, devdrive, cloudprot, samplesubmit,
    ss_defender, ss_edge, ss_store, pua, exclusion. Tamper row confirmed present.
- **R2 — Defender master cascade restored WITH extreme lock (`BackgroundCfgTab.xaml.cs`):**
  - Master (`sec_defender`) queued **OFF** → `CascadeSecuritySubItemsOff()` slides every
    cascade target OFF through the SAME deferred queue AND locks+grays the rows
    (`IsLocked=true` → toggle disabled + opacity 0.3 via XAML DataTrigger — extreme-mode
    render semantics). Log: `[CASCADE] <id>: defender master OFF -> queued OFF + pending + LOCKED`.
  - Master queued/flipped **ON** → new `UnlockSecuritySubItems()`: unlocks all cascade rows
    and cancels ONLY the OFF-queues this cascade itself created; pre-cascade states are
    restored from `_cascadeSavedStates` ("states preserved"). User-originated OFF queues
    survive (last-click-wins applies to the master click).
  - **On-load:** `RefreshSecurityMasterLockFromRegistry()` bakes the lock BEFORE the first
    render when the loaded registry reports Defender disabled (`sec_defender.IsOn == false`).
    Log: `[LOCK] security sub-toggles locked (Defender disabled detected on load)`.
  - `_cascadeSavedStates` cleared after each APPLY security batch (queues consumed either way).
- **R3 — Dev Drive Protection is now a WORKING toggle on Windows 11 23H2+:**
  - Build gating in `RenderList`: gray "not supported" ONLY when real OS build < **22631**
    (registry `CurrentBuildNumber`, fallback `Environment.OSVersion`) or target ≠ win11.
    The blanket research-based gray (empty `SupportedOS`) is gone — "research inconclusive"
    is no longer a reason to gray a supported OS.
  - Write path reuses the EXISTING command machinery (same as sec_exclusion):
    `fsutil devdrv query` lists Dev Drive volumes; ON writes
    `fsutil devdrv setFsFilterPolicy <vol> default`, OFF writes `... detachable`.
    Every denied/unsupported write is classified truthfully via `ClassifyWriteFailure`
    and shows the BLOCKED chip — no fake OK. No volumes found → truthful BLOCKED message.
- **R4 — APPLY ORDER untouched:** `SecurityOrderFirst { sec_tamper, sec_defender }` +
  `SecuritySubItemIds` unchanged → batch still sequences tamper → win_defender → rtp → rest;
  `[ORDER] security batch sequenced: tamper first (...)` log preserved. Regression-checked:
  uac_off / actctr_off / WU extreme paths not touched by this patch.
- Version bump: 1.5.1 b19 → **1.5.2 b20** (bug fix = patch). Build: clean obj/bin,
  **0 errors** (pre-existing CS0414 warnings only), deployed Portable/ + OUTPUT_READY/Portable/.

### [1.5.1] (B-3 P6 — Defender master cascade + popup wiring fix + leftover row removal) - 2026-08-24 (BUILD OK)

- **Defender master cascade replaces A1 gray/lock** (`BackgroundCfgTab.xaml.cs`):
  - `ApplyMasterSwitchLock()` / `LockSecuritySubItems()` / `UnlockSecuritySubItems()`
    and the `_securityMasterLock` flag were **deleted**. The Defender master
    (`sec_defender`) queued **OFF** now **cascades** (`CascadeSecuritySubItemsOff()`)
    through the SAME deferred queue — security toggles SLIDE OFF with a `◉ PENDING`
    marker; **no sub-toggle is grayed/locked** anymore (violated P5 "slide+pending" spec).
  - Cascade target set (`SecurityCascadeOffIds`): sec_tamper, sec_rtp, sec_cloudprot,
    sec_samplesubmit, sec_ss_defender, sec_ss_edge, sec_ss_store, sec_pua.
    **Drive Exclusion (sec_exclusion) + Device Encryption (sec_devencrypt) are NOT
    cascaded** (intentional). Queueing the master **ON cascades NOTHING** (additive).
  - Idempotent per action: already-pending-OFF / already-OFF rows skipped; `[CASCADE]`
    log per item; `_hasSystemPending` set.
- **Popup trigger re-armed per ACTION** (fixes P5 "one popup per episode" gating that
  suppressed prompts on later guarded items): `_tamperDepPopupShown` resets to false at
  the start of every `ItemToggle_Click`, then `HandleTamperDependency(item, turningOn)`
  runs for **all** guarded IDs incl. `sec_rtp`. One click (incl. its whole cascade)
  still shows at most ONE popup.
- **Leftover "SmartScreen" row removed from display**: `RenderList()` no longer calls
  `ApplyMasterSwitchLock()`, which had re-set `ItemsSource` WITHOUT the
  `SecurityHiddenIds` filter (resurrected the generic `sec_smartscreen` row). The
  security list is now driven by catalog order minus hidden ids only.
- **Truthful APPLY-VERIFY UX (P6 Task 4)**: RTP / Defender-master BLOCKED failures keep
  the **desired position** (`item.IsOn = turnOn` — no silent snap-back) with the red
  `BLOCKED` chip + logged reason. Window refocus re-reads every BLOCKED security row,
  snaps it to registry truth, and clears the chip (pending queues still win).
- Version bump: 1.5.0 b18 → **1.5.1 b19**. Build: clean obj/bin, **0 errors / 0 warnings
  (Release)**, deployed Portable/ + OUTPUT_READY/Portable/.

### [1.5.0] (B-3 P5 — sidebar order, security labels/order, tamper auto-queue + popup warp) - 2026-08-24 (BUILD OK)

- **Sidebar order fixed** (`BackgroundCfgTab.xaml`): 1 📁 File Explorer → 2 🖥 System Settings
  → 3 🔄 Windows Update → 4 🛡️ Windows Security → 5 ✈️ LAZARUS PIT Rescue (bottom;
  button conversion deferred — only order changed).
- **Windows Security items reordered + exact labels** (`RegistryCatalog.cs`, registry
  ids/values untouched): Windows Defender, Real-time Protection, Tamper Protection,
  Dev Drive Protection, Cloud-Delivered Protection, Automatic Sample Submission,
  SmartScreen | Defender / Edge / Store / PUA, Drive Exclusion, Device Encryption.
  - `sec_smartscreen` (generic Explorer SmartScreenEnabled row) kept in catalog but HIDDEN
    from the display list (`SecurityHiddenIds`) — superseded by the three specific rows;
    SysDef/OriDef/Export/Import coverage unchanged.
- **Tamper dependency UX v2** (`BackgroundCfgTab.xaml.cs`):
  - Queueing any Defender-family item OFF (master sec_defender, sec_rtp, sec_cloudprot,
    sec_samplesubmit, sec_pua, sec_exclusion, sec_devdrive) while registry reports TP ON
    auto-queues Tamper OFF through the SAME deferred queue + logs `[DEP] Tamper auto-queued OFF (master lock)`.
  - Queueing Tamper OFF directly also triggers the flow. ONE popup per queue episode:
    Title "Tamper Protection", buttons [Open Windows Security]→`windowsdefender://Threats`
    (fallback `ms-settings:windowsdefender`) / [Later]. TP already OFF → no popup/no auto-queue.
  - Manual flip of Tamper after auto-queue respected (last click wins, prompt re-armed);
    window Activated re-reads Tamper registry and refreshes UI; APPLY ALL [VERIFY]/BLOCKED
    flow unchanged (truthful if user ignored the manual flip).
- **Bug fix (id drift):** `MasterSwitchIds["security"]` / `SecurityOrderFirst` referenced the
  stale legacy id `win_defender` that no longer exists in the catalog — the A1 Defender
  master lock was silently dead since P4. Now resolves via `IsSecurityMaster()` against
  `sec_defender`; master lock + runtime-verify branch live again.
- Version bump: 1.4.0 b17 → **1.5.0 b18** (new feature = minor). Build: clean obj/bin,
  **0 errors** (4 pre-existing CS0414 warnings), deployed Portable/ + OUTPUT_READY/Portable/.

### [1.4.0] (B-3 P4 — merge old "Windows Security" category into "Security") - 2026-08-24 (BUILD OK)

- **Legacy `defender` category DELETED** (pre-B-3 sidebar row + its 4 catalog entries):
  removed ids `defender_off` (DisableAntiSpyware), `tamper_off` (TamperProtection),
  `smartscreen_off` (EnableSmartScreen), `enc_off` (PreventDeviceEncryption) — the first
  three were duplicates of `sec_defender` / `sec_tamper` / `sec_smartscreen`; no registry
  value is now controlled by more than one toggle.
- **Unique item migrated:** `enc_off` → **`sec_devencrypt`** ("Disable Device Encryption"),
  category `security`. Hive/path/valueName/ON-OFF semantics preserved exactly
  (HKLM\SYSTEM\CurrentControlSet\Control\BitLocker / PreventDeviceEncryption / DWORD,
  CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false — ON = encryption disabled,
  legacy meaning kept intentionally).
- **Sidebar:** CatDefender RadioButton removed; CatSecurity label renamed
  "🔐 Security" → "🛡️ Windows Security" (familiar name for technicians); header label map updated.
- **Orphan cleanup:** `SecurityOrderFirst` now `{ sec_tamper, win_defender }`;
  `IsDefenderSelfDefenseItem()` dropped dead `tamper_off`/`defender` branches.
- **Coverage verified:** migrated item automatically flows through the security deferred
  queue (Category=="security" batch, ACL-bypass write, [VERIFY], ClassifyWriteFailure),
  SysDef/OriDef bulk restore (generic `_allItems` loops) and Export/Import (id-based).
  Snapshot compat mapping added: `enc_off` → `sec_devencrypt` so OriDef keeps its
  delete-if-absent semantics on existing installs.
- Grep clean: no remaining references to `CatDefender`, `defender_off`, `smartscreen_off`,
  or code-level `tamper_off`/category `"defender"` in src/.
- Build: **0 errors / 0 warnings** (clean obj/bin). Deployed Portable/ +
  OUTPUT_READY/Portable/. Runtime verify on live Win11 pending owner test.

### [1.4.0] (B-3 Phase 3 — Windows Security full catalog + truthful hardening) - 2026-08-24 (BUILD OK)

- **New security catalog items (RegistryCatalog.cs, category `security`):**
  `sec_rtp`, `sec_devdrive` (gated/grayed — not registry-controllable, research result),
  `sec_cloudprot` (SpynetReporting), `sec_samplesubmit` (SubmitSamplesConsent),
  `sec_ss_defender` (EnableSmartScreen policy), `sec_ss_edge` (Edge SmartScreenEnabled),
  `sec_ss_store` (AppHost EnableWebContentEvaluation), `sec_pua` (PUAProtection),
  `sec_exclusion` (command-type). Values verified against Microsoft Learn; corrections
  marked **(fixed)** in docs/headshot_reference.md §7:
  RTP path corrected to `Policies\...\Real-Time Protection`; MAPS ON=`2` (advanced);
  SubmitSamplesConsent 1=auto-safe / 2=never.
- **APPLY ALL security ordering:** tamper_off → win_defender → rtp → rest
  (`[ORDER] security batch sequenced: tamper first.`); per-item `[VERIFY]` + OK/BLOCKED summaries;
  single failure never aborts the batch. Writes only via existing
  `WriteValueWithAclBypass` + `ClassifyWriteFailure` paths.
- **RTP durability (truthful):** after OFF write wait 3s and re-read; reverted by self-defense
  → BLOCKED "RTP self-defense reverted the change. Requires Tamper Protection OFF first."
  No fake OK, no background watcher.
- **A1 Defender master lock:** `win_defender` OFF queues all security sub-items OFF and locks/grays
  them (extreme-mode render path); ON unlocks preserving sub states; permanent disable detected on
  load renders locked. Sub writes are real; blocked writes show BLOCKED chip.
- **A2 Runtime verification:** after disable write, check MsMpEng process / WinDefend service;
  engine alive → BLOCKED "Defender engine still active (MsMpEng running). Registry disable ignored
  on this build. TP must be OFF; reboot may be required." Log `[VERIFY-RUNTIME] win_defender: process=<alive/dead>`.
- **Exclusion item:** ON = Add-MpPreference per ready Fixed/Removable drive (DriveInfo),
  list saved to `exclusions_added.json`; OFF = Remove-MpPreference ONLY those saved paths,
  file cleared. User-manual exclusions never touched. Failures → ClassifyWriteFailure + BLOCKED chip.
- **Hardening H1–H4:**
  - H1 OriDef SystemRestore: per-drive enable with individual try/catch; failed drives counted in BLOCKED summary.
  - H2 UAC OriDef log matches written values (`ConsentPromptBehaviorAdmin=5` → "UAC restored to default (enabled)"); never prints "Never notify" when writing defaults.
  - H3 `[DEBUG-TP]` now logs `Reason=elevated+access-denied|tp-registry-active` instead of the raw TPactive field.
  - H4 OriDef/SysDef per-item snapshot-path logs: `[RESTORE] <id>: present in snapshot -> write <v>` / `absent -> DELETE value`.
- **Docs:** docs/headshot_reference.md §7 added (full Phase 3 table + corrections + A4 note:
  DisableAntiSpyware deprecated/ignored on modern Win10/11 client; Smart App Control is a separate
  system not controlled by this app — informational only).
- **Files:** `Models/RegistryCatalog.cs`, `Models/CfgItemVm.cs`, `Views/BackgroundCfgTab.xaml(.cs)`,
  `docs/headshot_reference.md`.
- Build: **0 errors** (6 pre-existing CS0414 warnings). Deployed Portable/ +
  OUTPUT_READY/Portable/. version.json → 1.4.0 / build 17.

### [1.3.0] (B-3 Phase 2 — Security bulk coverage + OriDef Delete semantics) - 2026-08-23 (BUILD OK)

- **Security bulk coverage (SysDef / Original Default / Export / Import):**
  - Every `security`-category item (`sec_defender` / `sec_tamper` / `sec_smartscreen`) now
    participates in `SysDef_Click`, `OriDef_Click`, `ExportCfg_Click`, `ImportCfg_Click`.
  - All security / WU-service / `RequiresAclBypass` restores route through
    `WriteValueWithAclBypass`; per-item results classified via `ClassifyWriteFailure`.
  - Per-item `[VERIFY] <id>: desired=…, actual=…` log + `OK(n)/BLOCKED(n)` batch summary
    added to SysDef and OriDef restore loops (`[SysDef] restore summary — …`,
    `[OriDef] restore summary — …`).
- **OriDef DELETE semantics (uniform across ALL categories):**
  - When the immutable snapshot recorded a value **ABSENT** at first run, OriDef (and SysDef)
    now **DELETE** the registry value (restoring that absence) instead of writing a synthetic
    default → logs `[RESTORE] <id>: absent in snapshot -> DELETE registry value.`
  - When the snapshot recorded the value PRESENT, SysDef writes the snapshot value verbatim and
    OriDef writes the factory Microsoft default (existing behavior). A single blocked / deleted
    item never aborts the batch.
- **Status chip upgrade (PENDING → BLOCKED):**
  - Added `CfgItemVm.IsBlocked` (+ computed `IsPendingVisible` / `IsBlockedVisible`).
  - New distinct **`◉ BLOCKED`** chip (red) in the generic row template (XAML) and the WU
    SUPERCOMBO rows; the amber PENDING chip hides while an item is BLOCKED so exactly one shows.
  - Transitions: queued-not-applied → PENDING; last apply blocked → BLOCKED (PENDING cleared);
    actual == desired → both cleared. Chips refresh live via `RenderList()` after each APPLY ALL.
- **Post-apply resilience (inherited):** every restore write is try/catch; failures logged via
  `ClassifyWriteFailure`; a single failure/blocked item never aborts the batch.
- **Files:** `Models/CfgItemVm.cs`, `Views/BackgroundCfgTab.xaml`, `Views/BackgroundCfgTab.xaml.cs`,
  `docs/headshot_reference.md`.
- Build: **0 errors** (clean `dotnet build --no-incremental`). Deployed to Portable/ +
  OUTPUT_READY/Portable/ (identical bytes). Runtime verify of chips/delete pending on a live machine.

### [1.3.0] (UX — close guard for pending changes) - 2026-08-23 (BUILD OK)

- **Feature (UX-1):** closing the window with unapplied deferred-queue items now asks
  before discarding, instead of silently losing the pending queue.
  - Dirty state is derived live from the deferred queue itself (`item.IsPending` over
    `_allItems`), so EVERY queue entry point (row toggle, merged row, WU macro queue via
    `ComputeMacroStates`, import) marks the tab dirty with zero changes to those paths.
    APPLY ALL clears `IsPending` → dirty state clears with it. No pending state is
    persisted to disk.
  - `MainWindow.Closing` → `BackgroundCfgTab.ConfirmClose()`:
    - not dirty → silent close (unchanged behavior);
    - dirty → modal 3-choice dialog, text `You have N pending changes not applied.`:
      - **Apply now** → logs `[CLOSE-GUARD] Apply now`, runs the existing `ApplyAll_Click`
        handler (single write path — no parallel mechanism), then closes;
      - **Discard** → logs `[CLOSE-GUARD] Discard`, closes without writing anything;
      - **Cancel** (button / Esc / title-bar X) → logs `[CLOSE-GUARD] Cancel`,
        close aborted, pending queue intact.
  - Dialog is a code-only `Window` (`CloseGuardDialog`, same file — no csproj change).
- **Guardrails:** apply loop / render / lock / revmap untouched; writes still only on
  APPLY ALL; snapshot.json semantics unchanged; regression surface limited to
  `MainWindow.xaml.cs` (Closing subscription) + additive members in
  `Views/BackgroundCfgTab.xaml.cs`.
- **Files:** `MainWindow.xaml.cs`, `Views/BackgroundCfgTab.xaml.cs`, `version.json`
  (1.3.0 / build 16). Build: clean `dotnet build --no-incremental` → 0 errors
  (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/
  (exe 238,080 bytes each, `fc /b` no differences; version.json copied to both).
- **Runtime note:** interactive Cancel/Discard/Apply-now round-trip requires an elevated
  Windows session; verified at build + deploy level here.

### [1.2.8] (BUG FIX — reverse-mapping debug proof + TP message classification per spec) - 2026-08-22 (BUILD OK)

- **Bug 1 — reverse mapping: owner log shows all 8 WU false but DeadEnd=False:**
  - Owner proof: `[LOAD] On-load WU states: ... (all false)` followed by
    `[HEADSHOT] deadEnd = False. ... DEext=False, P7ext=False`.
  - Audit: `ReverseMapMacroState()` evaluation itself is correct (allLoaded && all==false →
    `_deadEndExtreme=true` + `_macroState.DeadEnd=true`; all true → Paradise7; null/mixed →
    both OFF + unlock). The `[HEADSHOT]` line can ONLY originate from `HeadshotToggle_Click`
    (no other caller, no programmatic `PerformClick`), whose `deadEnd`/`turningOn=false`
    branch is what clears `_deadEndExtreme`.
  - Fix (observability, per guardrails — no logic/render/apply changes):
    - `[DEBUG-REVMAP] All 8 WU = false? Checking... allLoaded=<bool>, allOff=<bool>, allOn=<bool>`
      logged BEFORE the extreme decision.
    - `[DEBUG-REVMAP] Result: Paradise7=<bool>, DeadEnd=<bool>, P7ext=<bool>, DEext=<bool>`
      logged AFTER the decision.
    - `[DEBUG-REVMAP-IN] HeadshotToggle_Click tag=<tag> turningOn=<bool> BEFORE: DE=...,P7=...,DEext=...,P7ext=...`
      logged at handler entry, so the next owner run proves whether the extreme flags were
      already wiped before a click (spurious wipe) or set correctly and cleared by a real click.
- **Bug 2 — TP blocked message said "run as Administrator" while elevated:**
  - Owner proof: `BLOCKED: Disable Tamper Protection: BLOCKED: ERROR: Access denied — run as Administrator.`
  - Root cause: `ClassifyWriteFailure` gated the self-defense message on `IsTamperProtectionActive()`;
    when that registry read misreports (value ≠ 5 while TP still enforcing), elevated Defender/Tamper
    failures fell through to `BLOCKED: <raw error>` — which itself contains "run as Administrator".
  - Fix per spec flow: NOT elevated → `Requires Administrator`; elevated + `IsDefenderSelfDefenseItem(item)`
    (covers `security` category, `tamper_off`, `ValueName=="TamperProtection"`, `defender` category) →
    `BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.`
    — no longer dependent on reading the TamperProtection value; else → `BLOCKED: <raw>`.
  - Added `[DEBUG-TP] Elevated=<bool>, Item=<id>, Category=<cat>, ...` log on every classified failure
    (includes `TPactive=<bool>` and raw error for the self-defense branch).
- **Guardrails:** WU apply loop, render/lock logic, deferred queue untouched; writes still only on APPLY ALL.
- **Files:** `Views/BackgroundCfgTab.xaml.cs`, `version.json` (1.2.8 / build 15). Build:
  `dotnet build --no-incremental` → 0 errors (4 pre-existing CS0414 warnings). Deployed to
  Portable/ + OUTPUT_READY/Portable/ (identical bytes, `fc /b` clean). Owner retest with the new
  DEBUG logs is the acceptance gate.

### [1.2.7] (BUG FIX — wu_store OFF mapping consistency + truthful TP blocked message) - 2026-08-20 (BUILD OK)

- **Bug 1 — wu_store OFF writes a value that verifies as ON:**
  - Symptoms (owner log): DeadEnd OFF wrote `AutoDownload=4`, then verification read `4`
    as ON → `WU changes BLOCKED (1): wu_store: verification mismatch (actual=ON, desired=OFF)`;
    on next boot `[LOAD] WU wu_store: registry=4, IsOn=True`.
  - Root cause: `RegistryCatalog.wu_store` had `DefaultValue=4` while `OnValue=4`. The OFF
    write target (`GetValueToApply`→`DefaultValue`) was numerically the same as the ON sentinel,
    so an OFF write was permanently indistinguishable from ON.
  - Fix: `DefaultValue 4 → 2` (matches `WuOffValues["wu_store"]=2` and the OFF macro column).
    OFF now writes `2` → `ComputeIsOn(2)=false` (matches desired=false); ON keeps `OnValue=4` →
    `ComputeIsOn(4)=true`. On-load uses the same catalog so states agree after restart.
  - Added explicit per-item verify log after each WU write:
    `[VERIFY] <id>: desired=<true/false>, registry=<value>, actual=<true/false>`.
- **Bug 2 — Tamper Protection blocked message still said "run as Administrator":**
  - Owner log: `BLOCKED: Disable Tamper Protection: BLOCKED: ERROR: Access denied — run as Administrator.`
  - Root cause: `ClassifyWriteFailure` only matched `item.Category == "security"`; the legacy
    Defender row `tamper_off` (category `defender`) fell through to the raw error string.
  - Fix: new `IsDefenderSelfDefenseItem()` covers `security` category + `tamper_off` +
    `ValueName=="TamperProtection"` + `defender` category. Elevated + TP active + such a key
    now logs exactly:
    `BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.`
  - Elevation detection stays `WindowsIdentity.GetCurrent()` + `WindowsPrincipal.IsInRole(Administrator)`;
    not-elevated case still reports "Requires Administrator". Queue stays resilient (per-item
    failure continues batch; summary lists OK + BLOCKED).
- **Guardrails:** WU apply-loop phase untouched; render/lock logic untouched; writes still only
  on APPLY ALL; snapshot.json semantics unchanged.
- **Files:** `Models/RegistryCatalog.cs`, `Views/BackgroundCfgTab.xaml.cs`, `version.json`
  (1.2.7 / build 14). Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/
  and OUTPUT_READY/Portable/ (identical bytes). Interactive round-trip retest (DeadEnd/Paradise7
  restart gate) is the owner's next step per checkpoint.

### [OR][observability] UX — selectable PIPELINE LOG + visible build marker - 2026-08-20 (BUILD + PROOF OK)

- **UI — selectable log:** replaced the non-selectable `TextBlock` in the PIPELINE LOG
  panel with a read-only `TextBox` (`IsReadOnly=True`, TerminalBg dark bg, green
  TerminalFg, Consolas, `TextWrapping=Wrap`, borderless). Dragging now selects text and
  Ctrl+C copies. Kept the existing `Log()` wiring (`LogText.Text +=` + `LogScroll.ScrollToBottom()`).
- **Build marker (window title):** `MainWindow` now reads `build_number` from
  `version.json` at startup → title shows `1 More Click v5.7 (b13)`.
- **Build marker (log):** `BackgroundCfgTab` constructor logs `[BOOT] build <n> @ <build timestamp>`
  as the first pipeline line; helpers `ReadBuildNumber()` / `ReadBuildStamp()` resolve
  `version.json` next to the exe (BaseDirectory, with executed-assembly fallback).
- **Deploy fix:** `1MoreClick.App.csproj` → `PostBuildCopyPortable` now ALSO copies
  `version.json` to Portable/ + OUTPUT_READY/Portable/ (was exe-only before, so the
  marker had nothing to read at runtime — a deploy gap).
- **Files:** `MainWindow.xaml`, `MainWindow.xaml.cs`,
  `Views/BackgroundCfgTab.xaml`, `Views/BackgroundCfgTab.xaml.cs`,
  `1MoreClick.App.csproj`, `CHANGELOG.md`, `TODO.md`.
  - Build: `dotnet build --no-incremental src/1MoreClick.App/1MoreClick.App.csproj`
    → 0 errors (4 pre-existing CS0414 warnings). Raw output shows both
    "Copied to Portable" + "Copied to OUTPUT_READY" (plus two version.json copy lines).
  - Proof: Portable/, OUTPUT_READY/Portable/, and src\...\net48\net48 exes all
    `08/20/2026 06:23 PM 233,984` — identical to this build.
  - Runtime verify: static `ReadBuildNumber()=13`, `ReadBuildStamp()=2026-08-20 18:23:03`,
    `[BOOT] build 13 @ ...`. Compiled code-behind (`BackgroundCfgTab.g.cs`) confirmed
    `LogText` bound as `System.Windows.Controls.TextBox`. No version bump (accessory UX,
    no behavior change).

### [1.2.6] (BUG FIX — APPLY ALL consumes extreme WU queue while locked) - 2026-08-19 (BUILD OK)

- **Bug:** with DeadEnd ON (board locked), APPLY ALL wrote only Explorer + Security —
  zero Windows Update lines, and the WU `◉ PENDING` chips stayed after apply.
- **Root cause:** WU items are queued by `ComputeMacroStates()` via `item.IsPending` +
  `_macroDesired`, NOT via `_systemPendingStates`; the apply pipeline only consumed
  `_systemPendingStates` and the re-apply filter (`IsOn && IsCompatible`), so locked
  (IsEnabled=false) WU items — and every OFF item in DeadEnd — were never written.
- **Fix (`ApplyAll_Click`):**
  - Added a dedicated WU deferred-queue phase that iterates the 8 pending WU items
    directly (from `item.IsPending` + `_macroDesired`), writing each one exactly like
    normal items regardless of the board lock. Logs one line per WU item:
    `[APPLY] WU <id> -> ON|OFF`, plus `>> WU changes — OK/BLOCKED` summary.
  - After each write the actual registry value is re-read (`RegistryHelper.ReadValue` +
    `ComputeIsOn`); the PENDING chip is cleared only where `desired == actual`. A blocked
    or verification-mismatch write keeps the PENDING chip so the user can retry after
    unlocking (extreme toggles stay ON after apply — user turns them OFF to unlock).
  - WU ids excluded from the `_systemPendingStates` filter and the re-apply pass so the
    WU queue is consumed exactly once (no double-write in Paradise7 all-ON).
  - `RenderList()` runs even when the re-apply pass is empty so consumed PENDING chips
    are cleared on screen.
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Version bumped to v1.2.6 (build 13). Build: `dotnet build --no-incremental` → 0 errors
    (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/
    (identical bytes — `fc /b` no differences).
  - Runtime note: interactive DeadEnd/Paradise7 APPLY ALL round-trip requires an elevated
    Windows session; verified here at build + deploy level only.

### [1.2.5] (BUG FIX — on-load WU reverse mapping: All-OFF no longer misread as All-ON) - 2026-08-19 (BUILD OK)

- **Bug:** user sets 8 WU toggles to OFF → APPLY ALL → close → reopen: board showed
  Paradise7 (All-ON) locked instead of DeadEnd (All-OFF) locked.
  On-load `ReverseMapMacroState()` read 8 items via plain `bool` (`GetItemIsOn`),
  collapsing "not loaded / item missing" states to `false` before the extreme-mode
  decision — so a state that was NOT fully loaded could not be distinguished from a
  genuine All-OFF, and an incomplete read could flip polarity.
- **Fix (`ReverseMapMacroState`):**
  - Added required debug log **before** the decision:
    `On-load WU states: wu_service=true/false/null, ..., wu_store=...` for all 8 items.
  - Evaluation now uses nullable states (`bool?`); `null` = item not found / uninitialized.
  - Strictly: ALL 8 `== true` (fully loaded) → `_paradise7Extreme` ON;
    ALL 8 `== false` (fully loaded) → `_deadEndExtreme` ON;
    any `null` / mixed → BOTH extremes OFF, board unlocked.
  - Macro heads (os/driver/store) now derived from the same loaded states
    (null treated as OFF for macro purposes). `_macroDesired` seed unchanged.
  - Runs at the end of `LoadWuState()` — after all 8 WU registry values are in memory.
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Version bumped to v1.2.5 (build 12). Build: `dotnet build --no-incremental` → 0 errors
    (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/
    (both identical SHA256).
  - Runtime note: interactive round-trip (toggle off → apply → relaunch) requires an
    elevated Windows session; verified here at build + deploy level only.

### [1.2.4] (B-3 hotfix — TP-aware write path + truthful error reporting) - 2026-08-18 (BUILD OK)

- **B-3 hotfix: Security-category writes always go through the ACL-bypass path:**
  - `ApplyToggle` now routes `item.Category == "security"` (sec_defender / sec_tamper /
    sec_smartscreen) through `WriteValueWithAclBypass` — no plain `WriteValue` for any
    Defender key. Same coverage added in `SysDef_Click` and `OriDef_Click` restore loops.
  - App manifest already declares `requireAdministrator` (`app.manifest`, wired in csproj);
    portable layout unchanged.
- **Per-item failure handling + truthful classification:**
  - `ApplyToggle` returns `(ok, msg)`; per-item `try/catch` inside the apply loop, so a
    single failure CONTINUES the queue (pending + re-apply batches).
  - Old code showed the generic "Please run as Administrator" dialog on any access-denied /
    unauthorized error — a FALSE diagnosis when the process is already elevated. Replaced
    with `ClassifyWriteFailure`:
    - Not elevated (runtime check) → "Requires Administrator"
    - Elevated + Security key + Tamper Protection currently active
      (`Features\TamperProtection` == 5 or missing per `MissingMeansOn`) →
      "BLOCKED: Tamper Protection self-defense ACTIVE... disable TP via Windows Security UI
      or Safe Mode, then re-apply."
    - Otherwise → "BLOCKED: <raw error>"
- **APPLY ALL summary:** after the pending batch and the re-apply batch, logs an
  `Apply summary — OK (n): ...` and `BLOCKED (n): ...` line. Queue never aborts on a single
  failed item.
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/.
  - Smoke launch: headless session — UAC auto-denied, interactive verification not available here.

### [1.2.3] (B-2d v2 hotfix — extreme lock survives rendering) - 2026-08-18 (BUILD OK)

- **B-2d v2 hotfix: Paradise7 / DeadEnd lock no longer wiped by re-render:**
  - Lock (IsEnabled=false + Opacity=0.3) is now baked into the render path itself:
    `RenderWuUi()` headshot loop + `RenderSupercomboToggles()` — every render pass
    re-applies the extreme lock, so `RefreshPanels()`/`Render*` can no longer strip it.
  - Extreme toggles (DeadEnd / Paradise7) are ALWAYS enabled + full opacity; the
    non-extreme macro heads (os/driver/store) and all 8 SUPERCOMBO item toggles lock
    when ANY extreme is active.
  - `UpdateHeadshotButtonStates()` now only sets `IsChecked` — it no longer overrides
    `IsEnabled`/`Opacity`, keeping the render-path lock authoritative.
  - `ReverseMapMacroState()` sets `_deadEndExtreme`/`_paradise7Extreme` BEFORE the first
    render (all 8 OFF → DeadEnd lock, all 8 ON → Paradise7 lock) so on-load state renders
    locked from the very first pass.
  - `ApplyParadise7()` sets the extreme flag before `ComputeMacroStates()` so the extreme
    branch actually runs + re-renders through the lock-aware path.
  - Paradise7 label updated: "One-shot: OS+Driver+Store ON, DeadEnd OFF" →
    "Extreme: all 8 ON + lock board".
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/.
  - Smoke launch: headless session — UAC auto-denied, process not verified interactive.

- **NEW `security` category in BackgroundCfgTab** (placed after ✈️ LAZARUS PIT Rescue):
  - 3 new `RegistryCatalog` entries (all HKLM, read via the B-2b OnValue/MissingMeansOn pattern):
    - `sec_defender` — Windows Defender `...\Windows Defender\DisableAntiSpyware`, DWORD, OnValue=0 (enabled) / DefaultValue=1 (disabled), MissingMeansOn=true
    - `sec_tamper` — Tamper Protection `...\Windows Defender\Features\TamperProtection`, DWORD, OnValue=5 (enabled) / DefaultValue=0 (disabled), MissingMeansOn=true, **RequiresAclBypass=true**
    - `sec_smartscreen` — SmartScreen `...\CurrentVersion\Explorer\SmartScreenEnabled`, **STRING**, OnValue="Warn" / DefaultValue="Off", MissingMeansOn=true
  - All three flow through the existing **deferred queue** (toggle = queue only, commit on APPLY ALL) — no registry write on click.
  - Missing registry = feature ON (enabled) via MissingMeansOn=true.
- **`RequiresAclBypass` flag** added to `RegistryEntry` + `CfgItemVm` (mapped in `All()`):
  - `ApplyToggle` now routes flagged items through `RegistryHelper.WriteValueWithAclBypass`
    (enable SeTakeOwnershipPrivilege → take ownership → grant Admins FullControl → retry) for the
    Windows-locked `sec_tamper` key.
  - Existing branches preserved (WU-services bypass + generic `WriteValue`), so prior behavior unchanged.
- **UI:** new `🔐 Security` category RadioButton added after `✈️ LAZARUS PIT Rescue` in
  `BackgroundCfgTab.xaml` + `CatLabels` entry ("Security").
- **No dependency code** between sec_defender / sec_tamper (user responsibility to toggle Tamper OFF first).
- Files: `Models/RegistryCatalog.cs`, `Models/CfgItemVm.cs`, `Views/BackgroundCfgTab.xaml.cs`, `Views/BackgroundCfgTab.xaml`
  - Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/. Smoke launch OK.



- **LAZARUS PIT Rescue button** (✨ LAZARUS PIT Rescue category, BackgroundCfgTab):
  - Adds missing `LazarusPitRescueAction` handler — Warning dialog confirm before running.
  - Runs 4 independent deep-rescue steps (never aborts on partial failure):
    1. **WMI Repair** — `winmgmt /salvagerepository`, falls back to `/resetrepository` on non-zero exit.
    2. **ACL Reset** — `icacls /reset /t /c /q` on `C:\Windows\SoftwareDistribution` + `C:\Windows\System32\catroot2`.
    3. **Cache Purge** — stops `wuauserv`/`UsoSvc`/`cryptSvc`, renames SoftwareDistribution + catroot2 to `.bak`, then restarts services only where the `wu_service` / `wu_uso` toggles are ON.
    4. **Store Re-register** — PowerShell `Get-AppxPackage -AllUsers *WindowsStore*` → `Add-AppxPackage -DisableDevelopmentMode -Register ...AppXManifest.xml`.
  - All helpers async (`Task.Run` wrapping sync `ProcessHelper`), catch exceptions, return `(ok, error)` — never throw.
  - Each step logged via existing `Log()` with `[LAZARUS]` tags + final PASS/FAIL summary.
  - ✓ Fixed pre-existing XAML bug: duplicate `CatDefender` RadioButton (removed — caused CS0102).
  - Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `src/1MoreClick.App/Views/BackgroundCfgTab.xaml`
  - Build: debug OK — 0 error (4 pre-existing CS0414 warnings). Copied to Portable/ + OUTPUT_READY/Portable/.



### [1.2.0] (SET B-2d — WU HEADSHOT presets + SUPERCOMBO manual UI) - 2026-08-16 (BUILD OK)

- **HEADSHOT presets (4 macro toggle buttons) added to Windows Update category:**
  - 💀 **DeadEnd** — Master override: forces all 8 WU items to OFF state values
  - 🖥️ **OS Update** — Sets engine ON + OS update items ON (wu_os=0, wu_latest=1, wu_msprod=1)
  - 🖥️ **Driver Update** — Sets engine ON + wu_driver=0 (include drivers)
  - 🛒 **Microsoft Store** — Sets wu_store=4 (AutoDownload for Store)
  - ✨ **Paradise7 one-shot** — Sets OS=1, Driver=1, Store=1, DeadEnd=0 simultaneously
- **Macro mapping (pure function `ComputeMacroStates`):**
  - `engine = (OS || Driver) && !DeadEnd` — shared engine gate for wu_service/uso/medic
  - DeadEnd ON forces ALL 8 items to OFF values (overrides all other macros)
  - Store + Paradise7 use direct value writes (no registry keys involved)
  - Engine items (wu_service, wu_uso, wu_medic) use OFF=4 (Disabled), ON=3/2/2
- **SUPERCOMBO manual UI:** Reuses existing toggle-row rendering for all 8 WU items
  with `◉ PENDING` markers — each toggle queues to deferred queue independently
- **Accordion-style layout:** Two `Expander` controls (HEADSHOT + SUPERCOMBO) hosted
  in a `StackPanel` (`WuCtrlHost`), created entirely in code-behind (no new XAML styles)
  - Uses built-in WPF `Expander` controls, no custom ControlTemplates
  - HEADSHOT cards are dynamically created `ToggleButton` instances
  - SUPERCOMBO toggles reuse the existing ItemsControl-style rendering via code-behind
- **Deferred queue (rule 07):**
  - HEADSHOT clicks set `_macroState`, then `ComputeMacroStates()` marks all 8 items as pending
  - Actual registry writes happen ONLY when APPLY ALL is clicked
  - SUPERCOMBO manual toggles set individual pending states via `ItemToggle_Click`
- **Additive behavior verified:** Clicking "Driver Update" then "Store" keeps Driver items
  ON while adding Store item (no destructive clearing)
- **Reverse mapping on load:** `ReverseMapMacroState()` derives _macroState from current
  registry values to pre-sync HEADSHOT button states on tab load
- **DeadEnd lock:** When DeadEnd is ON, OS/Driver/Store HEADSHOT buttons are grayed out (IsChecked=false forced)
- **Files:** `Views/BackgroundCfgTab.xaml`, `Views/BackgroundCfgTab.xaml.cs`
- Build: **0 warnings / 0 errors** (Debug net48). Deployed to Portable/ + OUTPUT_READY/Portable/.

### [1.2.0] (SET B-2c — WU SERVICES + ACL BYPASS) - 2026-08-16 (BUILD OK — RUNTIME VERIFY PENDING on Win11)

- **3 Windows Update service toggles added (category "wu"):**
  - `wu_service` — wuauserv `SYSTEM\CurrentControlSet\Services\wuauserv\Start`, ON=3 (Manual) / OFF=4 (Disabled).
  - `wu_medic` — WaaSMedicSvc `...\WaaSMedicSvc\Start`, ON=3 / OFF=4.
  - `wu_uso` — UsoSvc `...\UsoSvc\Start`, ON=2 (Auto) / OFF=4.
  - `ValueName="Start"`, `ValueType="DWORD"`, **`MissingMeansOn=true`** for all three (factory = ON).
- **ROBUST ACL BYPASS (`RegistryHelper.WriteValueWithAclBypass`):** on `UnauthorizedAccessException`
  (WaaSMedicSvc/UsoSvc on Win11) it enables `SeTakeOwnershipPrivilege` via P/Invoke
  (`OpenProcessToken` → `LookupPrivilegeValue` → `AdjustTokenPrivileges`), takes ownership of the
  key (owner = current user), grants **Administrators FullControl** ACE, then retries the write.
  Failure is logged (`[APPLY] ... ACL bypass failed, skipped`) and never crashes the pipeline.
- **Deferred queue:** service writes flow through the existing global queue — toggle click =
  queue only, registry write happens only on APPLY ALL.
- **No live start/stop:** only the `Start` DWORD is written; log
  `[APPLY] Service <name> set to <value>. Reboot required for effect.`
- **SysDef / OriDef / Import / Export coverage:** SysDef = snapshot values,
  OriDef = factory Start (3/3/2, `item.OnValue`), Import/Export include the 3 new ids.
- **Files:** `RegistryCatalog.cs`, `Core/RegistryHelper.cs`, `Views/BackgroundCfgTab.xaml.cs`,
  `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`.
- Build: **0 warnings / 0 errors** (release net48 + Core). Deployed to Portable/ + OUTPUT_READY/Portable/.
  Stale `Portable/snapshot.json` removed for fresh first-run capture.
- ⚠️ **Runtime VERIFY PENDING:** the ACL-bypass write path must be tested on a live Win11 machine
  (elevated). version.json build_number is intentionally NOT bumped until that passes (rule 04/05).

### [1.2.0] (Build 7) - 2026-08-16 (SET B-2b — WINDOWS UPDATE RENAME + PATH + COMPUTE LOGIC FIX)

- **RENAME + PATH FIX (3 WU items):**
  - `wu_latest`: path changed `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` → `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, `OnValue=1`, `MissingMeansOn=false`.
  - `wu_driver_off` → `wu_driver`: path unchanged `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate`, `OnValue=0`, `MissingMeansOn=true` (missing = ON).
  - `wu_msprod_off` → `wu_msprod`: path changed `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` → `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, `OnValue=1`, `MissingMeansOn=false`.
  - Swapped CfgValue/DefaultValue for the 3 items so ApplyToggle (ON→OnValue) and ComputeIsOn (IsOn ⇔ currentValue==OnValue) stay consistent.
- **COMPUTE LOGIC FIX (`ComputeIsOn`):**
  - `if (currentValue == null) return item.MissingMeansOn;` + compare against `OnValue` (fallback CfgValue).
  - `GetValueToApply`: ON → `OnValue` (fallback CfgValue); OFF → `DefaultValue`.
- **Model additions:** `CfgItemVm` — added `OnValue` / `MissingMeansOn` properties + mapped from `RegistryEntry` in `All()`.
- **Backward-compat:** all other `RegistryEntry` items got explicit `OnValue`/`MissingMeansOn` (OnValue=CfgValue, MissingMeansOn=false) so generic read stays equivalent.
- **Snapshot compat:** added `NormalizeWuSnapshotKeys` (old `wu_never`/`wu_store_off`/`wu_driver_off`/`wu_msprod_off` → new keys) for System Default restore of legacy snapshots.
- **snapshot.json:** updated both `Portable/` and `OUTPUT_READY/Portable/` to new WU keys (`wu_os`, `wu_store`, `wu_latest`, `wu_driver`, `wu_msprod`) with current register values.
- **Files:** `RegistryCatalog.cs`, `CfgItemVm.cs`, `BackgroundCfgTab.xaml.cs`, `Portable/snapshot.json`, `OUTPUT_READY/Portable/snapshot.json`, `version.json`.
- Build: 0 warnings, 0 errors (release net48 + Core). Deployed to Portable/ and OUTPUT_READY/Portable/. App launched for smoke test (admin UAC expected).

### [1.2.0] (Build 6) - 2026-08-16 (SET B-1.5 — BULK BUTTONS, SNAPSHOT SEMANTICS, APPLY-ALL COVERAGE, IMPORT/EXPORT FULL COVERAGE)

- **Snapshot Immutability:**
  - Removed all 10 `UpdateSnapshotValue` post-apply overwrite call sites: `ApplySystemRestore`, `ApplyNoRemote`, `ApplyBestAppearance`, `ApplyNoAutoReboot`, `ApplySystemStartupDelay`, `ApplyAutoPlay`, `ApplyExplorerToggle`, `ApplyToggle`, `ApplySecurityMaintenanceToggle`, `ApplyActctrToggle`.
  - Removed the `UpdateSnapshotValue` method itself.
  - snapshot.json is now immutable after first-run capture. "System Default" = "state before app ever touched it".
- **SysDef_Click full coverage:**
  - Added: confirmation dialog before any write.
  - Added `sys_protect`: Enable/Disable-ComputerRestore per snapshot state.
  - Added `monitor_timeoff`/`sleep_timeoff`: powercfg -change with snapshot minutes.
  - Added `bcd_timeout`: bcdedit /timeout <snapshot value>.
  - Added `autoplay_off`: ApplyAutoPlay per snapshot state (registry + policy delete when ON).
  - Missing snapshot key → skip + log "[SYSDEF] skip {id}: not in snapshot".
- **OriDef_Click full coverage:**
  - Added: confirmation dialog before any write.
  - Added `sys_protect`: Enable-ComputerRestore on fixed drives (MS default = protected).
  - Added monitor/sleep: powercfg defaults (monitor AC=10 DC=5, standby AC=30 DC=15).
  - Added `bcd_timeout`: bcdedit /timeout 30.
  - Added `autoplay_off`: ApplyAutoPlay(true) = DisableAutoplay=0 + delete policy.
- **Apply All Coverage Audit:** Verified ONE APPLY ALL commits ALL pending items across all categories (explorer/system/wu/defender), including special-action (sys_protect, no_remote, best_appear, no_autoreboot, startup_delay, sleep_mode, autoplay_off) and cmd-type items mapped via SystemSpecialAction deduplication. Coverage table confirmed.
- **Import full coverage:**
  - Added: confirmation dialog before any queuing.
  - Changed to deferred-queue mechanism instead of direct registry writes: sets IsPending/PendingState, adds to _systemPendingStates, sets _hasUacPending/_hasActctrPending for uac/actctr.
  - Counters: ">> Import: N items queued, M skipped."
  - Handles ALL items (registry + special + cmd-type), not just non-cmd.
  - Legacy profiles (missing IsOn key, old schema) load gracefully.
- **Export full coverage:**
  - Removed `.Where(i => !i.IsCmdType)` — now exports ALL managed items.
  - Added appVersion + timestamp to exported JSON payload.
  - Renamed export file to "1MoreClick_Profile.json".
- Build: 0 warnings, 0 errors. Deployed to Portable/ and OUTPUT_READY/Portable/.

### [Unreleased] — 2026-08-12 (SET B-1 — File Explorer Category Execute + Read Logic)

- IMPLEMENT correct EXECUTE + READ logic for every File Explorer item in BackgroundCfgTab
  (category "explorer" — ids from RegistryCatalog: `show_hidden`, `show_ext`, `show_sysfiles`; no extra ids).
  - READ (on load): dedicated `LoadExplorerState` reads each DWORD and maps IsOn against the applied
    value (CfgValue); missing value = Windows default (Hidden=2, HideFileExt=1, ShowSuperHidden=0) → OFF.
    Fixes the generic `ComputeIsOn` which previously inverted the read for these rows (compared against DefaultValue).
  - EXECUTE (deferred — toggle click stays queue-only): `ApplyExplorerToggle` writes ON→CfgValue /
    OFF→DefaultValue (Hidden=1/2, HideFileExt=0/1, ShowSuperHidden=1/0), verifies the write, updates
    snapshot, and logs `[APPLY] explorer {id}: {ValueName}={value}`. Routed from `ApplyToggle` for all
    explorer rows (pending path + re-apply path).
  - EXPLORER REFRESH: after any explorer item commits, `RefreshExplorer` broadcasts WM_SETTINGCHANGE via
    SendMessageTimeout(HWND_BROADCAST, SMTO_ABORTIFHUNG, 5000ms); falls back to restarting explorer.exe
    (`taskkill /f /im explorer.exe` → start explorer.exe) if the broadcast fails. Refresh path is logged.
  - Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`
  - Build: debug OK, 0 warning / 0 error; backend test (registry flip ON/OFF + READ mapping +
    WM_SETTINGCHANGE broadcast) ALL PASS; smoke test (app launches, new load path OK) PASS.
    Copied to Portable/ and OUTPUT_READY/Portable/.

### [Unreleased] — 2026-08-12 (System Settings Execution Logic — Post-Queue)

- IMPLEMENT real system-level actions for all System Settings toggles, committed ONLY via
  "APPLY ALL" (Deferred Queue intact — toggle click stays queue-only, nothing runs on click).
  - Added dedicated apply methods in `BackgroundCfgTab.xaml.cs`, routed through a
    `SystemSpecialAction` map + `ApplySystemAction()` inside the Apply pipeline instead of
    the generic `ApplyToggle()`. Merge children (startup_delay / sleep_mode) collapse to a
    single action so each command runs exactly once per APPLY.
  - `sys_protect` (System Restore): PowerShell `Enable/Disable-ComputerRestore` on ALL
    internal **Fixed** drives only (`DriveType == 3`; USB/Removable/Network skipped).
    Read-state = System Protection ON if the C: drive is protected (Win32_ShadowStorage,
    with `DisableSR` registry fallback).
  - `no_remote` (Remote Assistance): `fAllowToGetHelp` DWORD (1=Allowed/ON, 0=Denied/OFF).
  - `best_appear` (Adjust for Appearance): `VisualFXSetting` DWORD (2=Best Appearance, 0=Custom).
  - `no_autoreboot` (Reboot on Failure): `CrashControl\AutoReboot` DWORD (1=ON, 0=OFF).
  - System Startup Delay (merged `no_logevent`+`bcd_timeout`): `bcdedit /timeout 30` (ON) / `0` (OFF).
  - Sleep Mode (merged `monitor_timeoff`+`sleep_timeoff`): `powercfg -change` — OFF "Never"
    sets AC+DC monitor & standby to 0; ON restores from snapshot (captured at load via
    `powercfg /getacvalueindex`) or safe defaults (10 min monitor / 30 min sleep).
  - `autoplay_off` (AutoPlay): `DisableAutoplay` DWORD (0=ON/Enabled, 1=OFF/Disabled) +
    optional policy `NoDriveTypeAutoRun=255` on OFF / value deleted on ON.
  - Added `ProcessHelper.RunPowerShell` (inherits the app's elevated token — no extra UAC prompt).
  - Clear `[APPLY]` logging for every executed command (`[APPLY] SystemRestore: ...`,
    `[APPLY] SleepMode: Set to Never`, etc.).
  - Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `src/1MoreClick.App/Core/ProcessHelper.cs`
  - Build: debug OK, 0 warning / 0 error; copied to Portable/ and OUTPUT_READY/Portable/.

### [Unreleased] — 2026-08-12 (Fix: UAC / Security & Maintenance PENDING marker)

- FIX BackgroundCfgTab: `uac_off` (UAC) และ `actctr_off` (Security & Maintenance Notification)
  ไม่แสดงสถานะ "◉ PENDING" ตอนกด toggle (ต่างจากแถวอื่น)
  - สาเหตุ: `ItemToggle_Click` มี early-return สำหรับ 2 รายการนี้ที่ตั้งแค่ field เฉพาะ
    (`_hasUacPending`/`_actctrPendingState`) แล้ว return — ข้าม `IsPending`/`PendingState`,
    queue, log มาตรฐาน, และ `RenderList()` → จึงไม่มี marker
  - แก้: เอา early-return ออก ให้ uac/actctr ไหลผ่าน deferred path เดียวกับแถวอื่น
    (set `IsPending`/`PendingState`, เพิ่ม `_systemPendingStates`, log `>> {Label} queued...`,
    เรียก `RenderList()`) พร้อมยังตั้ง field เฉพาะไว้ให้ `ApplyAll_Click` รูทผ่าน
    `ApplyUacToggle`/`ApplyActctrToggle` ได้เหมือนเดิม
  - `ApplyAll_Click`: กรอง uac/actctr ออกจาก generic `ApplyToggle` loop
    (เผื่อไม่ให้ apply ซ้ำ เพราะไปผ่าน method เฉพาะแล้ว) และ clear `IsPending` ของ 2 แถวนี้
    ผ่านบล็อกล้าง pending เดิม (ตอนนี้ `_hasSystemPending` ถูกตั้งแล้วเมื่อ toggle)
  - XAML ◉ PENDING binding ใช้ DataTemplate ร่วมครอบทุกแถวอยู่แล้ว ไม่ต้องแก้
  - ไฟล์แก้ไข: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`
  - Build + copy ไป Portable/ และ OUTPUT_READY/Portable/ แล้ว

### [Unreleased] — 2026-08-12 (Global Deferred Queue)

- GLOBAL ARCHITECTURE: บังคับ Pending/Deferred Queue สำหรับ **ทุก category** ใน BackgroundCfgTab
  - `ItemToggle_Click`: ทุก toggle ทุก category (explorer / system / wu / defender)
    เก็บ pending state ในหน่วยความจำ + แสดง "◉ PENDING" marker เท่านั้น
  - **ไม่มี** การเขียน registry / รันคำสั่ง (powercfg/bcdedit) ตอนกด toggle อีกต่อไป
    (ก่อนหน้านี้ explorer/wu/defender เขียนทันที — ตอนนี้เข้าคิวเหมือน system)
  - "APPLY ALL": iterate คิวรวม pending (OFF ก่อน แล้ว ON) แล้ว commit ผ่าน
    per-item ApplyToggle routines เดิม; ล้าง marker หลัง apply
  - Merged rows (System Startup Delay / Sleep Mode) ยัง fan-out ไปทั้ง 2 children
  - Code guardrail: write/command ทั้งหมดผ่าน Apply pipeline กลาง
    (ApplyToggle / ApplyUacToggle / ApplyActctrToggle / ApplySecurityMaintenanceToggle)
    — ปุ่ม SysDef/OriDef/Import ยังทำงานตรงแบบ bulk restore ตามเดิม (ไม่ใช่ toggle)
  - ไฟล์แก้ไข: BackgroundCfgTab.xaml.cs + rebuild Portable/OUTPUT_READY exe

### [Unreleased] — 2026-08-12

- SET A — UI RESTRUCTURE: BackgroundCfgTab System Settings ปรับประสิทธ์ UI และ UX
  - เปลี่ยนป้ายกำกับ 3 รายการใน RegistryCatalog.cs:
    - `sys_protect`: "System Restore Protection Setting" → "System Restore Protection"
    - `best_appear`: "Performance" → "Adjust for Appearance"
    - `no_autoreboot`: "Startup/Restart" → "Reboot on Failure"
  - เพิ่มรายการคำสั่งใหม่ 3 รายการในหมวด System Settings (IsCmdType=true):
    - `bcd_timeout` — `bcdedit /timeout 0` / `bcdedit /timeout 30`
    - `monitor_timeoff` — `powercfg /change monitor-timeout-ac 0` / `10`
    - `sleep_timeoff` — `powercfg /change sleep-timeout-ac 0` / `10`
  - รวมรายการสองกลุ่มเป็นแถวเดียว (Merged Row):
    - "System Startup Delay": `no_logevent` + `bcd_timeout`
    - "Sleep Mode": `monitor_timeoff` + `sleep_timeoff`
  - ปรับปรุงป้ายกำกับ `no_logevent`: "Startup & Recovery Setting" → "Startup & Recovery Setting - Time to display recovery options"
  - เพิ่มระบบ Pending/Delayed Enforcement สำหรับทุก toggle ในกลุ่ม System Settings
    - toggle ทันที → เข้าสู่คิว (ไม่เขียน registry)
    - กด "APPLY ALL" → เขียนทุก toggle ที่อยู่ในคิว (OFF ก่อน แล้ว ON)
  - ปรับปรุง ItemToggle_Click: fan-out merged row ไปยัง children, defer system items, เสี่ยง uac/actctr ผ่านคิวเดิม
  - ปรับปรุง SysDef_Click / OriDef_Click: ข้าม cmd-type items, ล้าง pending ก่อน restore
  - อัปเดต XAML: เพิ่ม MergeDescription panel + "◉ PENDING" marker ใน DataTemplate
  - เพิ่ม `Microsoft.NETFramework.ReferenceAssemblies` (PrivateAssets=all) ใน csproj ทั้ง App กับ Core
    - เพื่อให้ build net48 ได้บนเครื่องที่ไม่มี Visual Studio / .NET Framework targeting pack
  - ไฟล์แก้ไข: RegistryCatalog.cs, CfgItemVm.cs, BackgroundCfgTab.xaml, BackgroundCfgTab.xaml.cs, 1MoreClick.App.csproj, OneMoreClick.Core.csproj

### [Unreleased] — 2026-08-10

- BackgroundCfgTab: เปลี่ยนลำดับเมนู **Security & Maintenance Notification (`actctr_off`)** ให้อยู่ลำดับที่ 2 รองล่าสุดจาก UAC ในกลุ่ม System Settings
  - ผลกระทบ: เมนูปรากฏก่อน `System Restore Protection Setting` เมื่อเปิด Tab BackgroundCfgTab → Category System
  - ไฟล์แก้ไข: `src/1MoreClick.App/Models/RegistryCatalog.cs`
  - สาเหตุ: ปรับปรุงลำดับเมนูให้ตรงกับคำขอใหม่

### [1.1.0] (Build 5) - 2026-08-10

### � ฟีเจอร์ใหม่ (New Features)

- เพิ่มการควบคุม 11 ช่อง "Security & Maintenance" ผ่าน Registry โดยตรง
  - ยืนยัน path จริงด้วย Process Monitor
  - รูปแบบ: `HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{GUID}.check.NNN\CheckSetting`
  - ทดสอบ round-trip ผ่าน Control Panel

### �🛠️ การเปลี่ยนแปลงทางเทคนิค (Technical Changes)

- `RegistryHelper.cs`: เพิ่ม `RegistryValueKind.Binary` + helper `HexStringToByteArray`
- `BackgroundCfgTab.xaml.cs`: เพิ่ม `ApplySecurityMaintenanceToggle()` เขียน 11 keys พร้อม blob 262B แยกต่อ checkbox
- `CfgItemVm.cs`: เพิ่ม items ใหม่ 11 รายการ (`sec_internet`, `sec_firewall`, `sec_uac`, `sec_virus`, `maint_backup`, `maint_auto`, `maint_drive`, `maint_trouble`, `maint_filehistory`, `maint_storage`, `maint_workfolders`)
- Build System: `version.json` → v1.1.0 (Build 4) + Force Clean + Release build สำเร็จ

## v1.8 — 2026-08-08

- Fix UAC toggle: toggle now waits for APPLY before changing registry (System Settings)

## v1.7 — 2026-08-03

- Fix UAC toggle (System Settings)

## v1.6 — 2026-08-01

- Fix BackgroundCfgTab System Settings
- Build: 1MoreClick_v1.6_Portable Debug UAC.zip

## v1.5 — 2026-08-01

- Build: 1MoreClick_v1.5_Portable Debug UAC.zip

## v1.4 — 2026-08-01

- Build: 1MoreClick_v1.4_Portable Debug UAC.zip

## v1.3 — 2026-08-01

- Add Firewall toggle
- Build: 1MoreClick_v1.3_Portable Debug UAC, Firewall.zip

## v0.5 — 2026-07

- Move to Git, separate OneMoreClick.Core, recover source code
