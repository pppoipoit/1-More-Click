TODO — 1MoreClick
- [x] **Fix — sys_protect (System Restore Protection) read+write broken on Win11 (owner test b96)** — RESOLVED 2026-11-07 (v1.6.15 b100)
  - [x] Owner verified Read/Write behavior 100% correct (Enable-ComputerRestore array + vssadmin resize 5% / Disable-ComputerRestore array)
  - [x] Log messages updated to reflect Hybrid approach (b100)
  - [x] Edit 0 — AreAllFixedDrivesProtected(): per-drive ShadowStorage read
  - [x] Edit 1 — ApplySystemRestore(): owner-approved methodology
  - [x] Edit 2 — LoadSystemSpecialState: log "AllDrivesProtection"
  - [x] OS routing (Rule 09): button enabled on all supported OS
  - [x] DeferredQueue (Rule 07): unchanged
  - [x] Files: BackgroundCfgTab.xaml.cs (UTF-16 BE BOM preserved)
  - [x] Build: 0 errors; deployed b100
  - [ ] Build: force-clean obj/bin (Rule 03) — **pending on owner machine (no VS/MSBuild for .NET 4.8 on this runner)**
  - [ ] Smoke: Portable/1MoreClick.exe PROCESS_ALIVE + no crash.log
  - [ ] Owner verify (Win11): toggle ON → APPLY ALL → System Properties → all internal drives = On (screenshot); toggle OFF → APPLY ALL → all drives = Off + WARNING log
  - [ ] Load truth: machine ON → loads toggle ON; machine OFF → loads toggle OFF (no fake either way)
  - [ ] Regression: uac_off queue+apply still works (Rule 07)

- [x] **Phase 3: Win7RegistryAdapter Integration + Real OS Gate (Rule 09)** — 2026-11-05 (BUILD OK 0 err → v1.6.14 b96)
  - [x] ApplyToggle: Win7RegistryAdapter remap for uac_off (same key) + wu_os (AUOptions value remap 0→4, 1→1)
  - [x] RenderList IsCompatible: Added HasWin7Support check — real OS gates UI (Win7 gray-out items without mapping)
  - [x] ApplyUacToggle: Explicit Win7RegistryAdapter guard (confirms EnableLUA)
  - [x] Real OS Gate in Apply paths: ApplyToggle, securityBatch, specialActions — drop writes + tsundere log + UI revert
  - [x] ActionCenterHandler: Retains independent Win7 path (EnableBalloonTips) — not via adapter
  - [x] Build: force-clean obj/bin (Rule 03), dotnet Release — 0 errors / 0 warnings
  - [x] Smoke: Portable/1MoreClick.exe launch → OS detection OK (Win11 Tier=FULL), no crash.log
  - [x] Files: BackgroundCfgTab.xaml.cs (UTF-16 BE BOM preserved), version.json ×3 b96, CHANGELOG.md, TODO.md
  - [ ] Owner: verify Win7 gray-out behavior on real Win7 / verify wu_os remap on Win7

- [x] **Fix: actctr_off — Enable Win7 Action Center support (not blocked) + OS-specific routing** — 2026-11-08 (BUILD OK 0 err → v1.6.15 b101)
  - [x] Removed Win7 defense-in-depth guard in `ApplyActctrToggle()` — no longer blocked on Win7
  - [x] Added OS-specific routing: Win7 → `ApplyWin7ActionCenterToggle()` (Action Center registry), Win10/11 → existing `_actionCenterHandler.Toggle()`
  - [x] Implemented `ApplyWin7ActionCenterToggle()`: writes CheckFiles+Enabled DWORDs for all 11 Action Center checkboxes under HKLM\...\Action Center\Checks\{GUID}.check.N
  - [x] Implemented `ReadWin7ActionCenterState()`: reads Network Firewall CheckFiles; factory default = ON
  - [x] Updated `ComputeActctrIsOn()` with OS-specific routing (Win7 → ReadWin7ActionCenterState, else → _actionCenterHandler.ComputeIsOn)
  - [x] RegistryCatalog: actctr_off SupportedOS adds "win7" to both All and SecurityMaintenance dictionaries
  - [x] Win7RegistryAdapter: actctr_off returns true (Win7 Action Center path supported)
  - [x] Build: force-clean obj/bin — 0 errors / 4 pre-existing CS0414 warnings
  - [x] Deploy: exe + version.json → Portable/ + OUTPUT_READY/Portable/
  - [ ] Owner: interactive UI verify — Win7: Action Center checkboxes ON/OFF; Win11: Security & Maintenance checkboxes ON/OFF
  - [ ] Owner: regression — uac_off toggle still works; other Security category items unaffected

- [x] **UI: expanded Mood&Tone panel +9px header breathing room (match ThemeBox 02 mock, constraint-limited)** — 2026-11-10 (BUILD OK 0 err → v1.6.15 b101)
  - [x] Row 1 Margin top 12→21 inside MoodTonePanel (expanded-only content); collapsed card untouched
  - [x] +60px requested but VIOLATES gap>=16px constraint (measured gap 25px→-35px). Max compliant = +9px, gap=16px
  - [x] Row-to-row gaps (18/18/18), side padding (12), tone→arrow (10), arrow→panel bottom (8) unchanged
  - [x] MoodToneUnionShadow.Height = card+panel ActualHeight still wraps taller union; no clipping (slot 330≥284)
  - [x] Zero layout shift: START Y=642 identical collapsed vs expanded (UIA verified)
  - [x] Build: 0 errors / 4 pre-existing CS0414 warnings; Deploy: Portable/ + OUTPUT_READY/Portable/
  - [x] Version: held at b101 per Rule 04

- [ ] **Fix: actctr_off Win7 mechanism switch: wscsvc service control (owner directive)** — pending owner Win7 test
  - [ ] Replaced ApplyWin7ActionCenterToggle / ReadWin7ActionCenterState with wscsvc service control (sc config + net start/stop)
  - [ ] Read path: HKLM\SYSTEM\CurrentControlSet\Services\wscsvc\Start DWORD: 4→OFF, 2/3/missing→ON
  - [ ] Log format: `[ACTCTR-WIN7] wscsvc config -> disabled|delayed-auto : OK|FAIL` / `[ACTCTR-WIN7] wscsvc stop|start : OK|OK-SKIP|FAIL`
  - [ ] Win10/11 REV6 blob path 100% unchanged
  - [ ] Build: 0 errors / 4 pre-existing CS0414 warnings — PASS
  - [ ] Deploy: Portable/ + OUTPUT_READY/Portable/ — PASS
  - [ ] Version: held at b101 per Rule 04
  - [ ] Owner: verify on real Win7 (OFF apply + ON apply log lines)

- [x] **Fix: actctr_off REV6 (FINAL) — EXACT owner-provided CheckSetting blobs (no delete, no dummy)** — 2026-10-20 (force-clean build 0 err + verify PASS → v1.6.14 b95)
   - [x] `SecurityMaintenanceBlobs.cs` ใหม่: exact bytes 11×2 จาก checks_OFF.reg (DPAPI 262B/390B) + checks_ON.reg (#ACBlob 36B/163B)
   - [x] `ComputeActctrIsOn()`: ใช้ IsCheckedState() — absent/ON blob = checked; DPAPI/dummy = unchecked
   - [x] `ApplyActctrToggle()`: ON เขียน checked blob, OFF เขียน unchecked blob — read-back verify 11/11 — **ไม่ลบค่า, ไม่เขียน dummy 16B**
   - [x] ลบ legacy writes (HideSCAHealth, notification-channel Enabled) ออกจาก toggle นี้ทั้งหมด
   - [x] `ApplySecurityMaintenanceToggle()`: ใช้ blob เดียวกันกับ actctr_off (consistency)
   - [x] Verify `scripts/_tmp/verify_rev6.ps1`: Phase 0 (cs==owner) + ON/OFF/ON restore → 11/11 verified → **FAIL=0**
   - [x] Smoke `Portable/1MoreClick.exe` PROCESS_ALIVE 6s → killed, NO crash.log
   - [x] DeferredQueue/uac_off regression: source audit clean (ApplyActctrToggle ยัง 3 จุดเดิม)
   - [ ] Owner: interactive UI verify — Tab 4 → System Settings → S&M Notification → toggle OFF → 11 blobs 262B; toggle ON → 11 blobs 36B (#ACBlob); uac_off ยังทำงาน

- [x] **Refactor: actctr_off — 4-group toggle architecture (spec 08 compliance)** — 2026-10-18 (BUILD OK 0 err → v1.6.12 b93)
   - [x] GRP1: Master channel `Windows.SystemToast.SecurityAndMaintenance\Enabled` (corrected key name from b92 typo `SecurityAndManagement`); constants `ActctrNotifBaseKey` `ActctrNotifValueName`
   - [x] GRP2: 11 sub-channels `...\SecurityAndMaintenance\{sub}\Enabled` with `ActctrSubChannelKeys` dictionary (Internet Security, Network Firewall, UAC, Virus Protection, Windows Backup, Automatic Maintenance, Drive Status, Windows Troubleshooting, File History, Storage Spaces, Work Folders)
   - [x] GRP3: 11 CheckSetting blobs `...\Security and Maintenance\Checks\{GUID}.check.{N}\CheckSetting` (BINARY) from RegistryCatalog `SecurityMaintenance` entries; `maint_windowsupdate` grayed via `ActctrGrayedIds`
   - [x] GRP4: Legacy `HideSCAHealth` — `ActctrPolicyKey`+`ActctrValueName` (backward compat, unchanged)
   - [x] `ComputeActctrIsOn()`: 3-tier read (GRP1 master → GRP2 subs all 11 → GRP4 HideSCAHealth); missing = factory = ON
   - [x] `ApplyActctrToggle()`: writes ALL 4 groups with read-back verification (`ValueEquals` helper); turnOn→Enabled=1/sub=1/Checked/HideSCAHealth=0, turnOff→Enabled=0/sub=0/Unchecked/HideSCAHealth=1; Win7 guard preserved
   - [x] `ApplySecurityMaintenanceToggle()`: individual `sec_*`/`maint_*` dispatch via `ApplyToggle` (L2825-2828) — GRP3-only single blob write with verification
   - [x] `DebugActctrLog()`: writes per-group write/verify trace to `debug_actctr.log`
   - [x] DeferredQueue (Rule 07): `ApplyActctrToggle` called ONLY from `ApplyAll_Click`(L1264)/`SysDef_Click`(L3392)/`OriDef_Click`(L3578); toggle click remains queue-only
   - [x] Regression: uac_off `ApplyUacToggle`/`ComputeUacIsOn`/`_hasUacPending`/`UacPolicyValues` untouched (source audit + build success)
   - [x] Registry simulation test: `scripts/_tmp/verify_actctr_runtime.ps1` — GRP1 PASS, GRP2 11/11 PASS, GRP3 11/11 PASS (all 11 GUIDs from `SecurityMaintenance` dict tested), GRP4 PASS, FAIL=0
   - [x] Exe string scan: `SecurityAndMaintenance` (corrected) FOUND, `Windows.SystemToast.SecurityAndMaintenance` FOUND, `HideSCAHealth` FOUND, `debug_actctr.log` path FOUND, `CheckSetting` (UTF-16LE at offset 0x32007) FOUND
   - [ ] Owner: interactive UI verify — Tab 4 → System Settings → Security & Maintenance Notification → toggle OFF → APPLY ALL → regedit shows HideSCAHealth=1 + Enabled=0 + 11 subs Enabled=0 + 11 blobs Unchecked; toggle back ON → APPLY ALL → HideSCAHealth=0 + Enabled=1 + 11 subs Enabled=1 + 11 blobs Checked; uac_off still works

- [x] **Auto_Pilot UI redesign verify (Screen 1 empty + Screen 2 builder) + tree label fix** — 2026-09-27 (BUILD OK 0 err / UIA verify PASS → v1.6.11 b91)
  - [x] `tests/_verify_a.ps1`: Screen 1 geometry ผ่านหมด (browse ขวา/ในคอลัมน์, START w=893, single instance) + Browse dialog → path → load (`afterLoad_createPlistBtns=1`) → `SCRIPT_A_DONE`
  - [x] `tests/_verify_b.ps1`: Screen 2 ครบ (header/panels/tree/breadcrumb/footer=1 ทุกปุ่ม) + pixel `PX_split_visible=True` / `PX_leftcard_distinctColors=52 rendered=True` + regression 4 tabs OK → `SCRIPT_B_ALL_DONE`
  - [x] Fix `FolderDisplayName` (DriveInfo กับทุก path → ลูกโฟลเดอร์แสดงชื่อไดรฟ์ซ้ำ "OS (C:)") — verify: `$Recycle.Bin/001/inetpub/Intel/...`
  - [x] Shots เทียบ `assets/mock/autopilot.jpg` ผ่าน; force-clean build 0 err; version.json **1.6.11/b91**; exe ×2 deployed; backup `v20260927_1619` + `ForegroundTab.xaml.cs_20260927_1615.bak`

- [x] **3-in-1 FIX: msinfo32 rendering + scrollbar spec + gpedit label/ON-greyed correction** — 2026-09-22 (BUILD OK 0 err / runtime verified)
  - [x] (A) `i_am_groot` UNION 15/15 cards (msinfo32 = 15th card, fixed by 862f63c — re-verified); scrollbar = canonical puzzle-tab `CustomScrollViewer` + `CustomScrollBar` faded thumb (0.5/0.7/0.9), visible on overflow
  - [x] (B) `gpedit_home` label → "Enable Group Policy Editor (Windows Home Edition)" (owner spec) — `RegistryCatalog.cs` L426, verified in UI
  - [x] (C) gpedit ON+greyed on Windows 10 Pro for Workstations — root cause ×2: (1) `IsGpeditHomeItem` branch อยู่ใน `!IsCmdType` gate = dead code → ย้ายก่อน gate; (2) RenderList OS-gate ทับ IsCompatible → เพิ่ม edition gate `!IsWindowsProOrHigher`
  - [x] Runtime: `[LOAD] gpedit_home: Windows Pro+ detected...IsOn=true (greyed out)` + toggle `STATE=On EN=False` + tsundere tooltip บน hover; msinfo32 launch pid จริง; backup `v20260922_1315`
  - [x] Files: `RegistryCatalog.cs`, `BackgroundCfgTab.xaml.cs`, `docs/architecture.md`, exe ×2
- [x] **F2 verify: msinfo32 renders in Utilities tab + scrollbar matches puzzle-tab faded spec** — 2026-09-22 (BUILD OK 0 err / eyes-open PASS)
  - [x] `i_am_groot` UNION 15/15 cards; `Microsoft System Info` click → `ExecuteBtn` → `msinfo32` pid 20000 + System Information window; shots `v_top/bottom/clicked/run.png`
  - [x] `CustomScrollViewer` + `CustomScrollBar` (Opacity 0.5/0.7/0.9) + `ComputedVerticalScrollBarVisibility`; UIA `scrollbars=0` = no overflow = correct
  - [x] Files: `UtilitiesTab.xaml` (explicit Auto), `docs/architecture.md`; backup `v20260922_1259`; exe 2,052,608 bytes 13:00 both `Portable/` + `OUTPUT_READY/Portable/`; version.json b90 unchanged
- [x] **T8: margin/padding polish (StartupTab)** — COMMITTED (cleanup session 2026-09-20, ไม่ build / ไม่ bump version)
  - [x] งาน margin/padding ใน `src/1MoreClick.App/Views/StartupTab.xaml` เสร็จสมบูรณ์ — Owner ยืนยัน COMPLETE แล้ว (commit เท่านั้น)
  - [x] Cleanup working tree: ลบ `build_log.txt` (temp garbage); อัปเดต `.gitignore` (เพิ่ม `build_log.txt`, `assets/mock/`); TODO/CHANGELOG อัปเดต
  - [x] ไม่แตะโค้ด logic, DeferredQueue (กฎ 07), version.json


- [x] **Rename tab identifiers (i_am_groot / auto_pilot)** — Owner request readability (BUILD OK, 0 err)
  - [x] `MainWindow.xaml`: tab label `iamgroot` → `i_am_groot` (L41), `autopilot` → `auto_pilot` (L68) — เฉพาะ `Text` attribute, ไม่แตะ `x:Name`/`Tag`/logic
  - [x] หมายเหตุ: ในโค้ดไม่มี `aautopilot` ตัวสะกดซ้ำ — ตัวจริงคือ `autopilot`; historical entries v1.6.7 ใน CHANGELOG/TODO เก็บชื่อเก่าเดิม
  - [x] ไม่แตะ DeferredQueue (กฎ 07), ไม่ bump version



- [x] **Phase 3: Win7RegistryAdapter (legacy registry fallback layer)** — Win7 Safe-Mode UI + Legacy Compatibility Layer (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `Core/Win7RegistryAdapter.cs` (new): static pure-mapping `TryGetWin7Equivalent(featureKey, out win7Path, out win7ValueName)` + `HasWin7Support` — **ไม่เขียนรีจิสทรีเอง ไม่เช็ค OS เอง** (caller ถาม `OSCapabilityService.Current.IsWin7` ก่อน); fail-closed: ไม่รู้จัก id ใดๆ → false
  - [x] Mappings: `uac_off` → true (path เดิม `Policies\System\EnableLUA` — คีย์เดียวกันทุก OS), `wu_os` → true (`Auto Update\AUOptions` — ค่าเลข 4=ON/1=OFF ต่างจาก `NoAutoUpdate`), `actctr_off` → **false** (HideSCAHealth มีแต่ Win10/11)
  - [x] `BackgroundCfgTab.xaml.cs` 4 จุด (UTF-16 BE BOM `FE FF` preserved): WU verify read remap + `ApplyToggle` effKey/effVal remap (`wu_os` แปลงค่า AUOptions 4/1) + `ApplyActctrToggle` guard (log tsundere `[Win7] ... บากะ!` + return ไม่เขียน) + `ApplyUacToggle` guard (true = เขียนต่อเหมือนเดิม); Win10/11 path **100% ไม่แตะ**; DeferredQueue (กฎ 07) ไม่ถูกแตะ
  - [x] Tests: adapter mapping ผ่าน reflection **13/13 PASS** + regression `b1c_b2_regression_test.cs` **45/45 ALL PASS** (uac_off/actctr/WU/DeferredQueue ครบ) + smoke ALIVE (title 1.6.9 b89)
  - [x] ไม่แตะ `OSCapabilityService.cs` (Phase 1) / ไฟล์ UI (Phase 2) / `RegistryCatalog.cs` / ไม่ bump version
  - [x] Owner: runtime verify บนเครื่อง Windows 7 จริง — uac_off เขียน EnableLUA ได้, wu_os เขียน AUOptions=4/1, actctr_off โดนบล็อก + log `[Win7]`, toggle อื่นบน Win11 เหมือนเดิม

- [x] **Phase 1: OSCapabilityService (runtime feature detection)** — Win7 Safe-Mode UI + Legacy Compatibility Layer (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `Core/OSCapabilityService.cs`: singleton `Current` + idempotent `Initialize()` — flags `IsWin7`/`IsWin10OrNewer`/`IsWin11OrNewer`/`SupportsDwmColoring`/`SupportsGpEditHome` + `Tier` (`Full`/`Functional`/`SafeMode`); detect ผ่าน `RtlGetVersion` (fallback `Environment.OSVersion`); event `Logged` + `StartupLogLines`
  - [x] `App.xaml.cs`: ต่อ sink + `Initialize()` ใน `OnStartup` ก่อน MainWindow; log 4 ทาง (stdout + `startup_os.log` + CONOUT$/WriteConsoleW + Trace); UTF-16 LE + BOM (`FF FE`) + CRLF เดิมครบ ไม่แตะ crash-log pipeline
  - [x] Tests: `tests/phase1_oscapability_test.cs` **39/39 PASS** (รันกับ `1MoreClick.exe` ตัวจริง); smoke OK (`startup_os.log` 2 บรรทัด: tsundere + detail, Tier=FULL บน Win11 26100)
  - [x] ไม่แตะ UI files, ไม่สร้าง Win7RegistryAdapter, ไม่ bump version
  - [x] Owner/Phase 2: bind `Current`/`StartupLogLines` ลง UI (`SupportsDwmColoring`→ข้าม `UpdateTitleBarChrome`, Tier→Safe-Mode theme + disable toggle บางตัว) — Terminal block Line A/B/C
  - [x] Owner/Phase 3: `Win7RegistryAdapter` — เสร็จแล้ว ดูบล็อก Phase 3 ด้านบน

- [x] **FIX B1c + B2: actctr_off (HideSCAHealth) + Windows Update category** — v1.6.9 b89 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] **B1c:** `ApplyActctrToggle` เลิก blob → เขียน `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer\HideSCAHealth` (DWORD 32-bit, 1=ปิด 0=เปิด) + อ่านกลับ verify จริง (`ValueEquals`); ล้มเหลว = `BLOCKED:` + คืน toggle กลับ (ไม่โกหก UI)
  - [x] **B1c:** `ComputeActctrIsOn()` อ่าน `HideSCAHealth`: `1→OFF`, `0→ON`, ไม่มีค่า = factory = ON; ลบ placeholder/11-subkey/`CheckSetting` blob ออกจากเส้นทาง apply ทั้งหมด
  - [x] **B1c DeferredQueue (กฎ 07):** apply จาก 3 จุดเท่านั้น `ApplyAll_Click`/`SysDef_Click`/`OriDef_Click`; `ItemToggle_Click` = queue-only (ไม่มี registry write) — ผ่าน source audit
  - [x] **B2 Fix #1:** `wu_os` (`NoAutoUpdate`) เติม `win11` ใน `SupportedOS` → แถว OS Update กดได้บน Windows 11 (เดิม `IsCompatible=false` → จาง+กดไม่ได้)
  - [x] **B2 Fix #3:** `wu_latest` + `wu_msprod` เปลี่ยน `MicrosoftDefault` เป็น `null` → OriDef ลบค่า (factory=absent) ตาม `Windows Update Category List.md` แทนเขียน 0
  - [x] **uac_off regression:** catalog + `UacPolicyValues` + `ComputeUacIsOn` + `ApplyUacToggle` + `RestoreUacFromSnapshot` + `_hasUacPending` wiring เหมือนเดิมทุกจุด (ไม่มี cross-contamination กับ actctr)
  - [x] Tests: `tests/b1c_b2_regression_test.cs` **45/45 PASS** (รันกับ `1MoreClick.exe` ที่ build จริง + registry จริง: HideSCAHealth round-trip 1→1, 0→0 แล้วคืนค่าเดิม `<absent>`)
  - [x] Build Release 0 err / 4 pre-existing CS0414; deploy `Portable/` + `OUTPUT_READY/Portable/`; `version.json` 1.6.9/b89 ×3; smoke OK (ALIVE, title "1 More Click v1.6.9 (b89)", CRASH_EVENTS=0)
  - [x] Owner: runtime verify Actctr toggle → APPLY ALL → regedit `HideSCAHealth=1` + แจ้งเตือน Action Center หาย (ต้อง sign-out/explorer restart) แล้ว toggle กลับ = `0`


- [x] **LAZ6: optional Deep Repair stage 2 + silent Store cache reset** — v1.6.8 b88 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `ProcessHelper.RunCommand(cmd, timeoutMs, onOutput)` overload — custom timeout + process-tree kill (`taskkill /t /f`) + live line streaming (cap 2000, thread-safe, 150-char message เหมือนเดิม); overload เดิมไม่แตะ
  - [x] LAZ6 confirm dialog: checkbox `Deep Repair (DISM + SFC, 30-60 min)` default **UNCHECKED** + caption 1s elapsed (DispatcherTimer UI thread); RUN RESCUE capture flag บน UI thread; `RunLazarusRescueAsync(bool deepRepair, Action onStage2Started)`
  - [x] `RunDeepRepairAsync(bool restartWuauserv, bool restartUsoSvc)` — (a) DISM streamed 3600s → (b) sfc streamed 1800s → (c) net stop wuauserv/UsoSvc/cryptSvc (not-started = OK-SKIP) → (d) CONTENTS-only wipe SoftwareDistribution + catroot2 (per-child SKIP, ตัวโฟลเดอร์เก็บไว้) → (e) gated restart → (f) `n/m sub-steps OK`; try/catch ทุกขั้น ไม่มี reboot API
  - [x] `wsreset.exe -i` silent Store cache reset (60s) หลัง AppX re-register + log `[LAZARUS] Store cache reset: OK/FAIL`; result dialog แสดง `Deep Repair included.`
  - [x] Tests: `tests/laz6_stage2_test.cs` **17/17 PASS** (รวม wsreset จริง: silent + marker ถูกลบ, timeout tree-kill 1.7s, truncation parity old==new) + static safety audit **24/24 PASS** (children-only delete, ไม่มี shutdown API)
  - [x] Build Release 0 err / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b88 ×3; smoke OK (pid=14792, title "1 More Click v1.6.8 (b88)", CRASH_EVENTS=0)
  - [x] Owner: runtime verify Deep Repair จริง 6 ขั้น (30-60 นาที ห้าม interrupt) + log Store cache reset + regression rescue 4 ขั้นเดิม


- [x] **LAZ5: component-level WU repair (LAZ5-REPAIR)** — v1.6.8 b87 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] New `scripts/LAZ5-REPAIR.ps1` (elevated, #Requires-RunAsAdministrator): DISM RestoreHealth 600s -> sfc /scannow -> stop 4 svcs -> force-delete SD/* + catroot2/* (no backup) -> regsvr32 x7 -> start back -> [LAZ5] pipeline log + file; PSParser 1191 tokens 0 errors
  - [x] WARN owner 10-20 min do NOT interrupt; DO NOT: registry/toggles/tabs/theme; version.json b87 x3
  - [ ] Owner: run elevated (10-20 min) + check [LAZ5] pipeline log

- [x] **LAZ3: fresh snapshot + warnings + cache robustness** — v1.6.8 b84 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] EnsureRescueSnapshot: ตัด HasSnapshot() branch — ทุก RUN เขียน `snapshots\lazarus_rescue_<ts>.json` ใหม่ + log path
  - [x] Confirm dialog warning line (TextMuted, small): "Warning: Windows Update cache will be moved to a backup folder. Pending updates may need to re-download."
  - [x] Post-run notice modal `LazarusResultDialog` (AccentBrush info icon + OK) — 2 ข้อความตาม allPassed; ไม่มี reboot API ใดๆ
  - [x] CachePurge robustness: "not started"→OK-SKIP / cryptSvc lock→catroot2 SKIP (ไม่ FAIL) / start 2186→รอ 3s retry ครั้งเดียว
  - [x] Owner: runtime verify — ตะครุบ rescue จริง (snapshot ใหม่ทุก run, notice modal, log OK-SKIP/SKIP/retry)

- [x] **LAZ1: LAZARUS PIT danger zone + confirm dialog** — v1.6.7 b80 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ThemeLibrary tokens: Danger `#C4373C`/`#E06C75` + DangerBg `#F6D5D6`/`#4A2B2C` (light/dark, ไม่ผูก accent/mood); palette writers (ApplySet1/ApplySet2) เขียน `DangerBrush`/`DangerBgBrush` live; Styles.xaml fallback brushes
  - [x] Sidebar: ถอด CatRescue radio ออก; เพิ่ม 1px separator + standalone danger button (CornerRadius 12, DangerBg bg, 2px DangerBrush border, lifebuoy ring+4-spokes Path DangerBrush, "LAZARUS PIT" bold DangerBrush)
  - [x] `LazarusConfirmDialog`: scrim (no blur) + card BgMainBrush radius 16 app shadow; triangle icon/title/desc/bullets/ปุ่ม CANCEL outline + RUN RESCUE filled DangerBrush white radius full; แดงเฉพาะ icon + RUN; CANCEL/Esc/overlay = ปิดไม่ทำอะไร; SetResourceReference ทุก surface → live theme switch recolors
  - [x] RUN RESCUE: snapshot ก่อน (reuse `SnapshotManager`/`snapshot.json` ถ้ามี ไม่งั้น export ไป `snapshots\lazarus_rescue_<ts>.json` + log path) → rescue 4 ขั้นเดิม UNCHANGED → log ผ่าน `Log()` เดิม → dialog ปิดหลังจบ
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b80 ×3; smoke launch OK (pid=4680 b80)
  - [x] Owner: runtime verify dialog ทั้ง light/dark/set2 + live theme switch ขณะ dialog เปิด + CANCEL/Esc/overlay + snapshot path log


- [x] **T6g: banner artwork per theme (owner PNGs)** — v1.6.7 b78 (BUILD OK, 0 err / 4 pre-existing warn) — ✅ **Owner Verified** (2026-09-20)
  - [x] แทนที่ live-font banner TextBlocks (Bundy/Janetta) ด้วย `<Image x:Name="BannerArt" Stretch=Uniform>`
  - [x] SET1: `accent_0{index+1}_{dark|light}.png` (8 ไฟล์), SET2: `{mood}_0{tone+1}.png` (16 ไฟล์, no suffix)
  - [x] `UpdateBannerArt()` เรียกจาก 7 theme state change points (ApplySet1Palette, ApplySet2Palette, ThemeBtn_Click, Accent_Click, Mood_Click, ToneSwatch_Click, LoadAndApplyPersistedTheme)
  - [x] Fallback: `accent_01_{dark|light}.png` ถ้าไฟล์ไม่พบ (ไม่ crash, report missing names)
  - [x] PNG 24 ไฟล์คัดลอกจาก `assets/banner/` → `Resources/Images/banner/`
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b78 ×3
  - [x] Owner: runtime verify banner สลับถูกตาม accent/mood/tone/light/dark/system — ✅ **Owner Verified**


- [x] **T6c: hero fake-chip code block (owner mock, abs positioning)** — v1.6.7 b72 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Block 5 layers ใน hero panel (Grid 400×100 + explicit margins + Panel.ZIndex): chip Border BgBarBrush 275×34 @16,28 radius 8 [Z0]; LineA `= [...] => {` @16,16 เหเหนือ chip ทับขอบบน [Z1]; LineB dot AccentBrush 10×10 @46,40 (=chip+30) + `WORK_SMART && {"NOT_HARD"}=;` @64,36 [Z1]; LineC `}` @16,74 [Z1]
  - [x] Text overflow ของ fake box = THE LOOK — ไม่เพิ่ม padding
  - [x] Pixelify Sans embedded (Resources/Fonts + csproj), family "Pixelify Sans" verified GlyphTypeface — no FONT-DEBT
  - [x] Theme-aware brushes live (TextMuted/TextPrimary/AccentBrush dot)
  - [x] Verify harness 39/39 PASS; Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b72 ×3
  - [x] Owner: runtime verify — LineA ทับขอบบน chip, dot สี Accent live, LineB อยู่กลาง chip, `}` อยู่ล่าง, overflow เป็น look, recolor ทุก tone/mood/theme
- [x] **T6d: terminal block polish per owner mock** — v1.6.7 b74 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Container 400×110 (was 100); chip 275×40 (was 34) BgBarBrush→TextMutedBrush Opacity=0.15; LineA @(26,6) font 16 (was 15); dot @(46,49) + LineB @(64,46) font 15 (was 14) vertically centered in chip (center Y=54); LineC @(46,80) font 16 (was 15) indent chip+30 close under chip ~6px
  - [x] Checklist fixed: (1) chip contrasts page bg + taller 40; (2) gap LineA→chip ~8px; (3) dot+LineB centered in chip; (4) LineC indented + close under; (5) fonts +1-2px
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b74 ×3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe — PROCESS_ALIVE 5s
- [x] **T5k: arrow restored + theme box spacing rebalanced** — v1.6.7 b71 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ROOT CAUSE (proven harness `T5k_diag.cs`): arrow หายเพราะ container render surface ถูก clip ที่ขล RenderSize — b70 panel arrow y 321-339 > 324 → ink=4/84; sweep H=333+ → ink กลับมา; union/ZIndex/ClipToBounds ไม่ใช่ตัวการ
  - [x] FIX: container 324→372 + bottom margin −48 (flow 288 เดิม = zero shift) → surface ครอบ expanded 366px → expanded arrow ink=57, collapsed ink=63 (ดูทั้ง 2 state)
  - [x] SPACING TABLE: header→row1 = 24 (pad12 + row1 top margin 12); rows 18/18/18; row4→arrow 10; arrow→bottom 8; side pad 12
- [x] FIT: tone row + arrow inside box, panel bottom 365 < container 372, UNION shadow = card+panel (resize after arrow)
  - [x] GAP-TO-START: panel 276 → bottom 365; START margin 44→58 → gap = **17px** (≥16)
  - [x] KEEP: single-box look, arrow-only toggle, zero layout shift (346==346), selection logic, opacity 0.2, bk/wh, live ActualHeight margin, banner
  - [x] ไม่แตะ: ThemeLibrary, tabs อื่น, dialogs, banner, colors
  - [x] Verify harness `T5k_verify.cs` **27/27 PASS**; Build Release 0 errors; deployed Portable/ + OUTPUT_READY/Portable/; version.json b71 ×3
  - [x] Owner: runtime verify — collapsed arrow ชี้ลง 90px card, expanded arrow ชี้ขึ้น ใต้ tone row, gap-to-START 17px, expand/collapse ไม่ shift

- [x] **T5j: unified theme box + bottom arrow + symmetric rows** — v1.6.7 b70 (BUILD OK, 0 err / 0 warn)
  - [x] KILL THE SEAM: expanded → card Effect=null + Border `1,1,1,0` + radius `16,16,0,0`; panel Effect=null + Border `1,0,1,1` + radius `0,0,16,16` — ไม่มีเส้นที่รอยต่อ; collapsed → ClearValue คืน NeoCard effect + Border=1 + radius 16
  - [x] UNION SHADOW: underlay `MoodToneUnionShadow` (ZIndex -1, 320w, BgBarBrush, radius 16, NeoCard params Opacity 0.125, Height live = card+panel ActualHeight) — **deviation:** ใส่ Effect บน fixed-324 Grid ตรง ๆ ไม่ได้ (T5i: effect surface = RenderSize 324 → clip panel overflow 28px = arrow หาย) → shadow ของ union อยู่ที่ underlay แทน
  - [x] ARROW AT BOTTOM: `MoodToneArrowBtnPanel` ใต้ row 4 (180° ชี้ขึ้น, Margin-top 14, handler เดิม); expanded → card arrow ซ่อน (ไม่มี duplicate ที่ joint); collapsed → card arrow ชี้ลง
  - [x] ROWS UP + SYMMETRIC G=14: panel Padding 12; row1 `0,2,0,14` (artwork→row1 = 12+2 = 14); row2/row3 bottom 14; row4→arrow 14
  - [x] GAP-TO-START: panel 262px → expanded bottom 352 → JustRunIt Margin top 32→**44** → gap = (324+44)−352 = **16px** (≥16)
  - [x] KEEP: arrow-only toggle, zero layout shift, selection logic, opacity 0.2, bk/wh switch, live ActualHeight margin, banner T6
  - [x] ไม่แตะ: ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 0 warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b70 ×3
  - [x] Owner: runtime verify — expanded กล่องเดียวไม่มีเส้นรอยต่อ, เงาเดียวรอบ union, arrow ใต้ row 4 ไม่ซ้ำ, gaps 14, gap-to-START 16px, expand/collapse ไม่ shift



- [x] **T6: banner with real fonts (Bundy Yellow + Janetta Silloam)** — v1.6.7 b69 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Embed 3 fonts → `Resources/Fonts/` + `<Resource>` (กลไกเดียวกับ SignPainter): `BndyYlwHS.ttf` ("Bundy Yellow HollowShadowed" — ฝังแต่ไม่ใช้), `BndyYlwSolid.ttf` ("Bundy Yellow" = SOLID — **ตัวที่ใช้**), `Janetta Silloam.ttf` ("Janetta Silloam")
  - [x] Banner 2 บรรทัดแทน "1 MORE CLICK" เดิม: L1 "1 MORE"(Bundy 60/TextPrimary)+"TIME"(Janetta 54/TextPrimary); L2 "NO"(Janetta 54/TextPrimary)+"MORE CLICK"(Bundy 60/AccentBrush LIVE)
  - [x] Baseline sync วัดจริง (FormattedText .NET48): Bundy@60=54.0px / Janetta@54=48.6px → Janetta TranslateY +5.4, Bundy 0 (ทั้ง 2 บรรทัด)
  - [x] COLOR SYNC: "MORE CLICK" = DynamicResource AccentBrush → recolor live ทุก tone/accent/mood light+dark + restore-from-registry (ไม่แตะ palette writers)
  - [x] คงเดิม: subtext 2 บรรทัด + BUILD_STATUS chip; ไม่แตะ theme panel, tabs, dialogs, logic, ThemeLibrary
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b69 ×3
  - [x] Owner: runtime verify — ฟอนต์ถูกต้อง 2 บรรทัด, baseline ตรงกัน, MORE CLICK recolor live ทุก mood/tone

- [x] **T3e: darker muted text for earth/ocean** — v1.6.7 b68 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] PROBLEM: unselected tab labels (iamgroot/jumper/puzzle/autopilot) + puzzle sidebar category labels ใช้ `PillBtn` unselected `TextSecondaryBrush` (light `#475569` / dark `#94A3B8`) — อ่านยากบน SET2 earth `#C9C5BD` / ocean `#7FA3B8` เพราะ palette writers ไม่เขียน TextSecondaryBrush
  - [x] `ThemeLibrary.cs`: token `TextMuted` — set1 light/smooth `#475569` (คงเดิม), set1 dark/neon `#94A3B8` (คงเดิม), earth `#4E5A64`, ocean `#2E4356`; expose `Palette.TextMuted` + `Set1Palette.TextMuted`
  - [x] `Styles.xaml`: PillBtn unselected Foreground → `{DynamicResource TextMutedBrush}` (selected/hover ไม่แตะ; UTF-16 LE BOM preserved)
  - [x] `StartupTab.xaml.cs`: ApplySet1Palette + ApplySet2Palette เขียน `TextMutedBrush` (load/restore เรียกทั้งคู่ → ครอบคลุม)
  - [x] ไม่แตะ: selected styles, TextPrimary, OnAccent, backgrounds, logic, tabs อื่น
  - [x] CLI harness `scripts/_tmp/T3e_harness.cs` 42/42 PASS; Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b68 ×3
  - [x] Owner: runtime verify — mood earth/ocean → unselected tab + sidebar category labels อ่านชัดบนพื้น Base

- [x] **T-SHADOW: halve shadow intensity app-wide** — v1.6.7 b67 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] 9 DropShadowEffect opacity × 0.5: Styles.xaml NeoCard(0.5→0.25) NeoBtn(0.5→0.25) NeoBtn-pressed(0.5→0.25) ToggleSwitch(1→0.5) ItemRow(1→0.5); StartupTab.xaml hero(0.8→0.4) START(0.9→0.45); ForegroundTab.xaml(0→0 skip); BackgroundCfgTab.xaml.cs(0.3→0.15)
  - [x] BlurRadius/ShadowDepth/Direction/Color unchanged; visual only — ไม่แตะ logic, ThemeLibrary, other tabs, dialogs, banner, colors, layout
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b67 ×3

- [x] **T4: persist theme selection across restarts** — v1.6.7 b66 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Storage: registry `HKCU\Software\1MoreClick\Theme` — `activeSet` (SZ set1/set2), `mode` (SZ light/dark/system), `accentIndex` (DWORD 0-3 = Teal/Blue/Red/Purple), `mood` (SZ), `toneIndex` (DWORD 0-3)
  - [x] ON LOAD (`LoadAndApplyPersistedTheme`): read + validate/clamp (rule 06 fallback defaults set1+light+accent0+smooth+tone0), apply exactly like last live click — set1 path → SetAccent+ApplySet1Palette+UpdateThemeButtonStates; set2 path → ApplySet2Palette+ClearThemeButtonHighlight+ClearAccentHighlight+UpdateMoodButtonStates+RefreshToneSwatches
  - [x] ON EVERY selection change (ThemeBtn_Click / Accent_Click / Mood_Click / ToneSwatch_Click): `SavePersistedTheme` writes state; Accent_Click tracks `_activeAccentIndex`
  - [x] CLI harness `scripts/_tmp/T4_harness.cs` 33/37 PASS; runtime harness `scripts/_tmp/T4_runtime.cs` 21/21 PASS (A set2+neon+tone3, B set1+light+Blue, C no-registry default)
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b66 ×3
  - [x] Owner: runtime verify — neon+orange → close → reopen → title orange + on-accent dark gray; set1 blue → close → reopen → set1 blue active + set2 rows faded 0.2


- [x] **T5i: unclip tone row + START lower** — v1.6.7 b65 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ROOT CAUSE: ไม่มี Height/MaxHeight/clip บน MoodTonePanel/StackPanel — cap จริง = fixed-324 container Grid (slot 324−88=236 < content 242) + NeoCard DropShadowEffect clip ตาม bounds → tone circles ถูกตัดที่ขอบล่าง
  - [x] UNCLIP: MoodTonePanel Margin 0,88,0,0 → **0,88,0,-16** (slot 252 ≥ 242) — panel size ตามเนื้อหา ครบ 4 แถว + bottom padding 16 + border ล่าง; overflow = overlay (ZIndex 10) — Grid ยัง fix 324 → zero layout shift
  - [x] CODE-BEHIND: const `PanelUnclipBottomMargin = -16` + toggle Margin bottom ใช้ const (ไม่งั้น cap กลับมาทุกครั้งที่กด toggle); live ActualHeight top margin คงเดิม
  - [x] START LOWER: JustRunIt Margin 0,24,0,16 → **0,32,0,16** — gap panel-bottom(332) → START-top(356) = **24px**
  - [x] KEEP: Padding 24,16,24,16 + row gaps 16 uniform, collapsed card 88px, single-box cornerRadius, arrow-only toggle, arrow rotation, selection logic, opacity 0.2, bk/wh live switch
  - [x] ไม่แตะ: ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b65 ×3
  - [x] Owner: runtime verify — tone row ไม่โดน clip; gap-to-START ≈24px; collapsed 88; expand/collapse ไม่ shift


- [x] **T5h: START down + raise boxes + airier symmetric panel** — v1.6.7 b64 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] START DOWN: right StackPanel Margin 24,-24,0,0 → **24,0,0,0** (START กลับตำแหน่ง pre-T5g; negative margin ย้ายออกจาก StackPanel)
  - [x] BOXES UP: raise ย้ายไป fixed-324 Grid — Margin (ไม่มี) → **0,-36,0,0** (column offset -24 → -36, START ไม่โดน)
  - [x] AIRIER: row gaps แถว 1-3 12 → **16px** uniform (แถวสุดท้าย 0); Padding ทดลอง 20/20 → gap-to-START 10px < 16 → **trim กลับ 16/16** ตาม spec (ไม่ต้องลด gaps 14)
  - [x] GAP-TO-START = **18px** ≥16px spec (panel 242px = rows 160 + gaps 48 + padding 32 + border 2; bottom=330; START top=324+24=348)
  - [x] KEEP: collapsed card 88px, single-box cornerRadius, arrow-only toggle, zero layout shift, arrow rotation, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin
  - [x] ไม่แตะ: StartupTab.xaml.cs, ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b64 ×3
  - [x] Owner: runtime verify — START กลับตำแหน่งเดิม; กล่องขึ้น -36; gaps 16px; gap-to-START ≥16; collapsed 88; expand/collapse ไม่ shift


- [x] **T5g: raise theme column + symmetric panel spacing** — v1.6.7 b63 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] COLUMN UP 24px: right StackPanel Margin 24,0,0,0 → **24,-24,0,0** (Center alignment ไม่มี top margin ให้ลด → negative margin ยก card+panel+START ขึ้นพร้อมกัน)
  - [x] PANEL SYMMETRIC: `MoodTonePanel` Padding 24,16,24,12 → **24,16,24,16** (บน=ล่าง=16); row gaps แถว 1-3 → **12px** uniform, แถวสุดท้าย (tone) → **0**
  - [x] GAP-TO-START ≈30px ≥16px spec (panel ≈230px, top=88, bottom≈318 ใน container 324 + START margin 24) — ไม่ overlap, ไม่ต้อง trim
  - [x] KEEP: collapsed card 88px, single-box cornerRadius, arrow-only toggle, zero layout shift, arrow rotation, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin
  - [x] ไม่แตะ: StartupTab.xaml.cs, ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b63 ×3
  - [x] Owner: runtime verify — คอลัมน์ขวาสูงขึ้น 24px; padding บน=ล่าง=16; gaps 12px; gap-to-START ≥16; collapsed 88; START ไม่ขยับ


- [x] **T5f: compact Mood&Tone card + panel spacing** — v1.6.7 b62 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] CARD SHORTER: collapsed 100 → **88** (Padding 16,12,16,12 → **16,8,16,8**; artwork bottom gap 20 → 16 — artwork 56 + arrow ยัง fit, gap เล็กเหนือ arrow คงเหลือ)
  - [x] PANEL COMPACT: `MoodTonePanel` Padding 24 → **24,16,24,12**; row margins rows 1-4 ทั้ง 4 แถว 16 → **8** — Height=Auto ครบ 4 แถว ไม่มี clipping; fallback margin 0,100 → 0,88
  - [x] KEEP: single-box look (CornerRadius mechanism), arrow-only toggle, zero layout shift (START ไม่ขยับ), arrow rotation 180°, selection logic, opacity 0.2, bk/wh live switch, live margin (ActualHeight)
  - [x] ไม่แตะ: StartupTab.xaml.cs, ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b62 ×3
  - [x] Owner: runtime verify — collapsed สูง 88; expand panel compact + rows ครบ; single-box ต่อเนื่อง; START ไม่ขยับ


- [x] **T5e: Mood&Tone single-box pulldown polish** — v1.6.7 b61 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ARTWORK UP: `MoodToneArt` bottom gap 16 → 20 (ยกขึ้นใกล้ arrow)
  - [x] CARD SHORTER: collapsed 120 → **100** (Padding 24 → 16,12,16,12)
  - [x] ARROW-ONLY TOGGLE: artwork = plain Image (คลิกไม่ได้); `MoodToneArrowBtn` = Button hit area 28×18 โปร่งใสรอบ triangle, Cursor=Hand, Focusable=False, ไม่มี hover highlight
  - [x] SINGLE-BOX: expanded → card CornerRadius (16,16,0,0) + panel (0,0,16,16) + gap 0 (Margin top = ActualHeight); collapsed → card 16 เต็ม (local value override NeoCard setter, ไม่แตะ ThemeLibrary)
  - [x] PANEL COMPLETE: Height=Auto — rows 1-4 ครบ ไม่มี clipping (tone row ไม่ถูกตัด); fallback margin 0,100
  - [x] KEEP: zero layout shift (START ไม่ขยับ), arrow rotation 180°, selection logic, opacity 0.2, bk/wh live switch
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 989,696 B, MD5 37F5B0C2222CF5171963D82C640D841F); version.json b61 ×3
  - [x] Owner: runtime verify — click เฉพาะ arrow; expand แล้วเห็นกล่องเดียวต่อเนื่อง; tone row เต็ม; START ไม่ขยับ


- [x] **T5d: in-window overlay + color match + artwork size** — v1.6.7 b60 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] WPF `<Popup>` REMOVED → rows 1-4 moved verbatim into `Border MoodTonePanel` = child of fixed-324 Grid, VerticalAlignment=Top, Panel.ZIndex=10, Visibility=Collapsed
  - [x] Panel attached to the window (drag while expanded → follows); Margin top = MoodToneCard.ActualHeight → exactly below card, no sideways/downward offset
  - [x] ClipToBounds=False explicit on all ancestors (root Grid / right StackPanel / 324 Grid); 324 Grid ZIndex=10 → overlay draws above START
  - [x] Same background: panel now `Style={StaticResource NeoCard}` = identical brush token + border/shadow as collapsed card (was own BgMainBrush — color jump fixed)
  - [x] Artwork Height 44 → 56, shifted UP (VerticalAlignment=Top, Margin 0,0,0,16) — clears bottom-center arrow
  - [x] KEEP: zero layout shift (START never moves), arrow rotation, selection logic, opacity 0.2, bk/wh live switch
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 989,696 B, SHA 8F6618294D2D79C5); version.json b60 ×3
  - [x] Owner: runtime verify — drag window while expanded → panel follows; expand → same color as card; artwork bigger + clear of arrow

- [x] **T5c: Mood & Tone header as owner artwork** — v1.6.7 b59 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] 3 TextBlocks (Mood/&/Tone) DELETED → `<Image x:Name="MoodToneArt" Height="44" Stretch="Uniform" centered>`
  - [x] Owner PNGs `Mood_Tone_bk.png`/`Mood_Tone_wh.png` copied assets/icon/ → Resources/ + `<Resource>` in csproj
  - [x] bk/wh switch = `UpdateMoodToneArt(bool isDark)` in StartupTab.xaml.cs — called from ApplySet1Palette (`ThemeManager.IsDark`) + ApplySet2Palette (`mood=="neon"`) — same code path that writes TextPrimaryBrush
  - [x] KEEP: arrow triangle + rotation, transparent template, Popup expand logic, fixed 324 container, zero layout shift
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 989,696 B); version.json b59 ×3
  - [x] Owner: runtime verify — bk↔wh switches live on Light/Dark/System; popup + arrow unchanged


- [x] **T5b: Mood & Tone pulldown polish** — v1.6.7 b58 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] NO hover/focus highlight: `Focusable=False`, `FocusVisualStyle={x:Null}`, custom Template = ContentPresenter only (no blue selection box)
  - [x] ZERO layout shift: NeoCard wrapped in fixed-height container `Height="324"` (b56 pre-pulldown card height), NeoCard `VerticalAlignment=Top`
  - [x] Expanded rows moved to `Popup` (`MoodTonePopup`) anchored below button, overlays downward — START/window stay pixel-identical
  - [x] Button/card moved up: "Mood & Tone" text sits at old panel-header Y
  - [x] Arrow = solid filled triangle `Data="M0,0 L12,0 L6,7 Z"` Fill=TextPrimaryBrush, centered at bottom edge (Margin 0,0,0,6), rotates 180° when expanded; chevron next to text REMOVED
  - [x] Typography: Mood 34 (TranslateY -6) / & 48 / Tone 34 (TranslateY +6), SignPainter, Foreground=TextPrimaryBrush
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 976,896 B); version.json b58 ×3
  - [x] Owner: runtime verify — hover button → no highlight; expand/collapse → START + window pixel-identical; panel overlays downward

- [x] **T5: Mood & Tone pulldown (hide theme panel)** — v1.6.7 b57 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Header "Mood & Tone" SignPainter 28 → transparent button with chevron Path
  - [x] Rows 1-4 wrapped in `MoodTonePanel` StackPanel, default `Visibility="Collapsed"`
  - [x] Click button → toggle panel + rotate chevron 180°
  - [x] Click again → hides. Nothing else auto-closes.
  - [x] Collapsed: NeoCard shrinks to just the button (Height=Auto)
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b57 ×3
  - [x] Owner: runtime verify — default only button visible; click → rows appear; click again → hides; all selections work while open


- [x] **T3d: popup theming + OK highlight** — v1.6.7 b54 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Dialog background `BgSurfaceBrush` → `BgMainBrush`; title bar + content panel (Body) → `BgBarBrush`; message body → `BgLogBrush` + `TextPrimaryBrush` (MakeMessage)
  - [x] `MakeDialogButton(label, isPrimary)`: primary = `AccentBrush` bg/border + `OnAccentBrush` fg (ALWAYS highlighted); secondary/cancel = plain `BgBarBrush` + `TextPrimaryBrush`
  - [x] Primary wiring: ModernMessageDialog ปุ่มแรก / CloseGuardDialog Apply-now / TamperBlockDialog + TamperEnableDialog ปุ่มเปิด Windows Security — ทั้งหมด primary=true; Later/Discard/Cancel plain
  - [x] ครอบคลุมทุก popup ในแอป (ModernPopup.Info/Error/Confirm, crash dialog, TP popups, CloseGuard) — ไม่แตะข้อความ/ตรรกะ/ThemeLibrary/layout
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b54 ×3; UTF-16 LE BOM preserved
  - [x] Owner: runtime verify ทั้ง light + dark + set2 (OK = accent + contrast ชัด, Cancel เรียบ, พื้น dialog ตรงธีม)


- [x] **T3b2: tone click clears row-2 accent highlight (LOGIC ONLY)** — v1.6.7 b53 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `ToneSwatch_Click` (set1/set2 ทั้งคู่ — handler เดียว): หลัง `ApplySet2Palette()` + `RefreshToneSwatches()` → `ClearAccentHighlight()` deselect ทั้ง 4 accent swatches row-2
  - [x] เพิ่ม `CollectAccentSwatches()` — หา 4 ปุ่ม accent จาก visual tree (XAML row-2 anonymous buttons, Tag Teal/Blue/Red/Purple) + จำ base fill จาก XAML
  - [x] เพิ่ม `ClearAccentHighlight()` — unselected look: base fill ปกติ + BorderBrush Transparent + BorderThickness 0 + Opacity 1.0 (เทียบเท่า ClearThemeButtonHighlight ของ row-1)
  - [x] ไม่แตะ: ThemeLibrary, StartupTab.xaml, tabs อื่น, popups, banner, Mood_Click
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b53 ×3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (กด tone swatch → วง accent row-2 ไม่ค้าง selected)


- [x] **T3b3: fade 80% + tone clears set1 + on-accent wiring** — v1.6.7 b55 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] PART 1 logic: non-selected opacity 0.7→0.8 (mood+tone; set1→both rows 0.8); tone click clears row-1 (no re-highlight) + selected tone 1.0/อื่น 0.8; mood click clear row-1 + selected 1.0; row1/row2 click (set1) → mood+tone 0.8; selected button Foreground=OnAccentBrush
  - [x] PART 2 XAML: AccentBtn + PillBtn IsChecked → OnAccentBrush; START button + LightThemeBtn → OnAccentBrush; mood×4+tone×4 Opacity 0.7→0.8; Utilities/Locations icon tiles + selected row text + SideIcon → OnAccentBrush (DataTrigger IsSelected)
  - [x] MainWindow.xaml.cs: UpdateTitleBarChrome() ผ่าน DWM (caption/border/text) ตาม AccentBrush/OnAccentBrush live; เรียกตอนโหลด + ทุก palette change
  - [x] ไม่แตะ: popup buttons, row-2 swatches, theme panel internals, log box, ThemeLibrary, banner fonts, SelectionTextBrush
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b55 ×3; UTF-16 LE BOM preserved
  - [x] Smoke launch OK (pid=2004 title=[1 More Click v1.6.7 (b55)])
  - [x] Owner: runtime verify live title strip + frame ตาม accent (smooth+yellow→yellow+brown text; neon green→green+dark text); opacity 0.8/1.0 ตาม spec

> Last Updated: 2026-09-06
- [x] **b51: swap smooth mood icon to vivid artwork (assets only)** — v1.6.7 b51 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Overwrite-copy `assets/icon/smooth 2.png` → `assets/icon/smooth.png` + `assets/logo/smooth.png` + `src/1MoreClick.App/Resources/MoodIcons/smooth.png` (byte-identical, SHA256 `C2C8AB14...` ตรงกันทั้ง 4)
  - [x] Owner file `assets/icon/smooth 2.png` คงอยู่; ไม่แตะ XAML / .cs / ThemeLibrary / theme logic / asset อื่น
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b51 ×3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (mood "smooth" icon = artwork ใหม่)

- [x] **T3c: app-wide theme token wiring (XAML only)** — v1.6.7 b50 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] STEP 1: Styles.xaml SET1 light fallback `BgMainBrush #E9ECF0` / `BgBarBrush #F5F7F9` / `BgLogBrush #F8FAFB`
  - [x] STEP 2: tab bar + panels/cards → `DynamicResource BgBarBrush` (MainWindow, 4 tabs' sidebars/panels, queue item card, BUILD_STATUS chip, NeoCard + ItemRow styles)
  - [x] STEP 3: pipeline log (BackgroundCfgTab + ForegroundTab) → `BgLogBrush` bg + `TextPrimaryBrush` fg; TerminalBox style rewired
  - [x] STEP 4: row-1 selected theme button icon `Fill = {DynamicResource OnAccentBrush}` ผ่าน Path.Style DataTrigger (XAML-only, .cs คงเดิม)
  - [x] ไม่แตะ: accent circles row2, PENDING/BLOCKED text colors, popups, banner, fonts, layout, ThemeLibrary, StartupTab logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b50 ×3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (SET1/SET2 palette ต้อง recolor พื้น tabs/panels/log ทั้งแอป)

- [x] **T3b: theme state machine + SET2 live apply (StartupTab only)** — v1.6.7 b49 (BUILD OK, 0 err / 0 warn)
  - [x] Keys: AccentBrush / OnAccentBrush / BgMainBrush / BgBarBrush / BgLogBrush / TextPrimaryBrush (direct app-resources override)
  - [x] Behavior 1 load: set1 + first accent `#FF0D9488` + OnAccentBrush #FFFFFF; mood/tone ทุกตัว 0.7
  - [x] Behavior 2 row1/row2: set1 palette (resolved isDark) + accent hex + OnAccentBrush #FFFFFF; highlight logic คงเดิม
  - [x] Behavior 3 mood: set2 + clear row1 highlight + no app color change; selected mood 1.0 / อื่น 0.7; tone ทุกวง 0.7
  - [x] Behavior 4 tone: apply ทันที `GetPalette(mood, tone, mood=="neon")` (SET2 RULE); selected tone 1.0; mood คง 1.0
  - [x] SelRing ลบทิ้งทั้ง template 4 จุด; opacity rule global 0.7/1.0
  - [x] Build Release 0 errors / 0 warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b49 ×3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (click path: load → mood → tone → row1 → row2 → mood → tone)
- [x] **T3a2: ThemeLibrary data fix (DATA ONLY, no UI)** — v1.6.7 b48 (BUILD OK, 0 err)
  - [x] neon tone3 `#FF8C00` → `#FF6D00` (vivid orange)
  - [x] OnAccent REPLACE เป็นตาราง hard-coded (no formula): smooth `FFFFFF/363636/363636/363636`, neon `363636/363636/FFFFFF/363636`, earth `FFFFFF/363636/363636/363636`, ocean `FFFFFF/363636/363636/FFFFFF`
  - [x] SET1 OnAccent = `#FFFFFF` ×4 exposed via `GetSet1Palette(isDark)` (property เพิ่มใน Set1Palette)
  - [x] CLI harness verify 52/52 PASS (scripts/_tmp/T3a2_harness.cs); XAML + other .cs + UI wiring untouched
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b48 ×3
- [x] **T3a: ThemeLibrary tokens v2 (DATA ONLY, no UI)** — v1.6.7 b47 (BUILD OK, 0 err)
  - [x] neon tone3 `#9D00FF` → `#FF8C00`
  - [x] OnAccent per tone: default `#FFFFFF`; neon tone0 + tone1 → `#363636` (`Palette.OnAccent`)
  - [x] SET1 surfaces (fixed): light `#E9ECF0/#F5F7F9/#F8FAFB` + TextPrimary `#363636`; dark `#363636/#404040/#2A2A2A` + TextPrimary `#898989` — `GetSet1Palette(isDark)`
  - [x] SET2 surfaces (per mood, BgMain = Base): smooth `#F8F2E6/#FAF7F0`, neon `#454545/#2E2E2E`, earth `#D6D3CC/#EFEAE2`, ocean `#8FB0C2/#EAF2F6` — `Palette.BgBar`/`BgLog`
  - [x] GetPalette signature unchanged, returns BgMain/BgBar/BgLog/Accent/AccentSoft/OnAccent/TextPrimary/Base (+legacy BgSurface/TextSecondary)
  - [x] CLI harness verify 39/39 PASS (scripts/_tmp/T3a_harness.cs); XAML + other .cs untouched
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b47 ×3
- [x] **T2-FIX2: owner visual feedback round (b46)** — v1.6.7 b46 (BUILD OK, 0 err)
  - [x] FIX 1: header "Mood & Tone" SignPainter FontSize 20→28
  - [x] FIX 3: row 2 accent circles → UniformGrid Columns=4 Width=232 (same plane as rows 3-4), buttons centered
  - [x] FIX 4: mood tentative state — after mood click selected Opacity=0.7, after tone click =1.0 (`_moodConfirmed`)
  - [x] FIX 5: swatch gradient "/" direction StartPoint(0,0)→EndPoint(1,1), hard stops Base@0.5 tone@0.5
  - [x] FIX 5.1: removed permanent 2px Base ring; swatch opacity 0.6; selected keeps outer ring 1.5px TextPrimary
  - [x] FIX 8: mood click → clear row-1 highlight (no AccentBrush change); tone click → AccentBrush = tone hex + restore highlight
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b46 ×3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (tentative mood opacity + split direction + header size)
- [x] **T2-REDO v3: theme panel redesign + FINAL color table** — v1.6.7 b45 (BUILD OK, 0 err)
  - [x] STEP 0: ThemeLibrary FINAL table — TONES (owner-verified), BASE exposed (`Palette.Base`), DarkBg all moods #363636, dark TextPrimary #898989, GetPalette Accent=Tones[toneIndex]
  - [x] STEP 1: MoodIcons png ×4 + SignPainter ttf → Resources/<Resource>; family resolved "SignPainter HouseScript" via GlyphTypeface — no FONT-DEBT
  - [x] STEP 2: header "Mood & Tone" SignPainter 20px top-center
  - [x] STEP 3: row 1 MDI icons weather-sunny/weather-night/desktop-classic (@mdi/svg, never guessed); selected = AccentBrush highlight + white icon, unselected = transparent + TextPrimary
  - [x] STEP 4: accent circles 24px UniformGrid 4 col — Accent_Click kept
  - [x] STEP 5: mood row = 48px image buttons UniformGrid 4 col (radios removed), selected Opacity 1 / others 0.55
  - [x] STEP 6: tone row = 32px circles UniformGrid 4 col Width=232 (aligned with row 3); ring 2px Base + gradient hard stops Base@0.5→tone@0.5; selected outer ring 1.5px TextPrimary
  - [x] Fixed undeclared `accentBrush` compile error in RefreshToneSwatches (in-progress state)
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b45 ×3
  - [x] Owner: runtime verify (font render + mockup match) via Portable/1MoreClick.exe
- [x] **Fix: Mood/Tone rows (T2) not visible at runtime** — v1.6.7 b44 (BUILD OK)
  - [x] Root cause proven: deployed exe's `views/startuptab.baml` lacked T2 rows — pre-T2 compiled BAML = 4,125 bytes vs T2 = 5,411 bytes (identical blob between old deployed exe and clean rebuild)
  - [x] Container walk: rows 3-4 inside NeoCard StackPanel; StartupTab/card/MainWindow all auto-height, no fixed Height/MaxHeight/Clip/Visibility/Grid-row clamp; code-behind doesn't hide rows
  - [x] Force-clean rebuild + redeploy Portable/ + OUTPUT_READY/Portable/ (identical SHA, 273,408 B); version.json b43→b44 ×3
  - [ ] Owner: run Portable/1MoreClick.exe elevated → confirm Mood (row 3) radios + Tone (row 4) swatches visible under accent swatches in theme panel
- [x] **Fix: vertical thumb direction lock (Explorer-standard)** — v1.6.7 b42 (BUILD OK)
  - [x] Vertical Track PART_Track: IsDirectionReversed false → True (wheel down => thumb DOWN + content UP; drag thumb down => content UP)
  - [x] Horizontal Track PART_TrackH: IsDirectionReversed=false (unchanged, correct for horizontal)
  - [x] Content scroll direction unchanged; colors/shape/opacity unchanged from b41
  - [x] Same behavior in toggle lists (BackgroundCfgTab) AND pipeline log (TerminalBox)
  - [x] Build 0 errors / 4 pre-existing warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b42 x3
- [x] **Global semi-transparent themed scrollbar (Explorer-standard)** — v1.6.7 b41 (BUILD OK)
  - [x] CustomScrollBar style in Styles.xaml: arrow RepeatButtons → Path ▲/▼, rounded Thumb CornerRadius 4, Width 12
  - [x] Thumb Opacity 0.5 / hover 0.7 / drag 0.9 via DynamicResource AccentBrush
  - [x] Track: light semi-transparent BgSurfaceBrush Opacity 0.5 (#99555B61 base)
  - [x] Implicit Style TargetType="ScrollBar" themes ALL scrollable surfaces (ScrollViewer, combo popups, log panel)
  - [x] Wheel direction: standard Explorer (IsDirectionReversed=false); no invert code found in codebase
  - [x] Build 0 errors / 4 pre-existing warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b41 x3
  - [x] verify.ps1: all 13 markers pass (__INC__, __DOWN__, __HORZ__, __TRIG__, __IMPLICIT__, CustomScrollBar: Win11, #99555B61, Width="12", LineUpCommand, LineDownCommand, PART_TrackH, BasedOn, no old Width="6")
- [x] **Fix: merged parent row visual sync at LOAD + OriDef + APPLY ALL** — v1.6.7 b40 (BUILD OK)
  - [x] Root cause: merged parent rows are virtual VMs (created fresh in RenderList from MergedRowDefs) — child-only writes never propagated → visible " System Startup Delay" stays OFF despite bcd_timeout live=True
  - [x] Truth semantics: parent used children.All() แต่ ApplySystemStartupDelay เขียนเฉพาะ bcdedit /timeout + พลิก VM flag ของ no_logevent (LogEvent registry คง default) → All()=False เสมอ → เปลี่ยนเป็น children.Any() (children ถูก queue พร้อมกันเสมอ; queue path ไม่กระทบ)
  - [x] new RefreshMergedParentRows() — recompute merged rows จาก children live states + two-step write force PropertyChanged + [UI-SYNC] log; wired 3 จุด:  หลัง LoadRegistryStates() /  หลัง OriDef-REFRESH loop /  หลัง APPLY ALL post-apply RenderList()
  - [x] DeferredQueue + uac_off/actctr_off untouched (toggle = queue only, write on Apply All); manual OFF→APPLY / ON→APPLY ไม่ regression)
  - [x] Build 0 errors/0 warnings (dotnet SDK, clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/ (exe 265,216 bytes identical, version.json b40 both)
  - [ ] Owner: fresh-boot log — LOAD section merged row ON (timeout=30) + [UI-SYNC] parent log; OriDef → row stays ON immediately; uac_off regression pass
- [x] **Fix: bcd_timeout live query at LOAD phase (LoadRegistryStates)** — v1.6.7 b39 (BUILD OK)
  - [x] Root cause: b37/b38 QueryBcdTimeout was wired into snapshot-restore loop / ORIDEF-REFRESH / EXPORT only — LoadRegistryStates had no bcd_timeout branch → generic cmd fallback "(command type, assumed off)"
  - [x] LoadRegistryStates: bcd_timeout branch BEFORE `if (!item.IsCmdType)` → QueryBcdTimeout() live, IsOn = timeout > 0, logs `[LOAD] bcd_timeout: live=<bool> (timeout=<int>)` + `[ERROR]` on null (never silent)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (b39); DeferredQueue + uac_off/actctr_off untouched
  - [ ] Owner: fresh-boot log — LOAD section shows [BCDEDIT-QUERY] Executing/ok/length + `[LOAD] bcd_timeout: live=True (timeout=30)`; OriDef → System Startup stays ON; uac_off regression pass
- [x] **Fix: debug QueryBcdTimeout — bcdedit /enum live query works at LOAD + post-OriDef** — v1.6.7 b38 (BUILD OK)
  - [x] Root cause proven: `bcdedit /timeout` (no value) is SET-only → always errors → query null; not an env-var or capture bug (but both hardened anyway)
  - [x] QueryBcdTimeout: expanded path + `bcdedit /enum` + full-output `ProcessHelper.RunCommandFull` (RunCommand 150-char truncation would also break /enum parsing) + dual-format parse (/enum `timeout 30` + display-text fallback)
  - [x] Debug logs: [BCDEDIT-QUERY] Executing/ok/length/raw output + [ERROR] bcd_timeout query failed at LOAD
  - [x] EXPORT bcd_timeout branch routed through QueryBcdTimeout (same broken query before); live semantics aligned: ON = timeout > 0
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/; DeferredQueue + uac_off untouched
  - [ ] Owner: paste fresh-boot log with FULL [BCDEDIT-QUERY] raw output + [LOAD] + post-OriDef [ORIDEF-REFRESH] lines
- [x] **Fix: TP popup both directions + dequeue gate + bcdedit path + crash log** — v1.6.7 b36 (BUILD OK)
  - [x] ShowTamperEnablePopup() wired into FlagTamperEnableBlocked() (line 2310) — popup fires on CASE B
  - [x] item.IsPending gate at line 4147 prevents dequeue of blocked TP items during re-apply
  - [x] bcdedit full paths at all 4 sites (lines 1569, 3002, 3171, 3449)
  - [x] App.xaml.cs crash handlers + [BOOT] crash.log detection (line 659)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/
  - [x] Backup created at backups/BackgroundCfgTab.xaml.cs_20260830_0000.bak
- [x] **Fix: System Restore direct registry + UI sync + crash handler** — v1.6.7 b35 (BUILD OK)
  - [x] sys_protect: Enable-ComputerReplace cmdlet has Win11 bug (runs, no registry change) → replaced with direct DisableSR write via WriteValueWithAclBypass (ON=0 factory, OFF=1; C: only, other drives stay disabled)
  - [x] Post-write Get-ItemProperty verify logged ([SYSPROTECT] lines); mismatch → chip BLOCKED (truthful)
  - [x] IsSystemDriveProtected: DisableSR read FIRST (authoritative), ShadowStorage demoted to fallback
  - [x] OriDef sys_protect → ApplySystemRestore(true) (single code path)
  - [x] UpdateToggleUI helper: forces PropertyChanged even when value unchanged + clears PENDING + merged-row resync; OriDef-REFRESH loop routes through it → [UI-SYNC] logs
  - [x] Crash handler: App.xaml.cs global Dispatcher/AppDomain handlers → crash.log full stack trace + user dialog; [BCDEDIT]/[SYSPROTECT] correlation logs before each command
  - [x] TP self-defense blocking = correct behavior, no change (PM)
  - [x] Guardrails: DeferredQueue untouched, uac_off regression-safe (same queue path, zero code touched)
  - [x] Build 0 errors (4 pre-existing CS0414 warnings); deployed Portable/ + OUTPUT_READY/Portable/ (b35)
  - [x] Backend proof: elevated PowerShell DisableSR=0 write + Get-ItemProperty verify OK (non-elevated shell correctly denied)
  - [ ] Owner runtime verify: OriDef → System Restore ON (DisableSR=0) + System Startup ON (timeout=30) + [UI-SYNC] lines; crash.log created on forced crash
- [x] **Fix: label-truth flip for no_remote / no_autoreboot** — v1.6.7 b34 (BUILD OK)
  - [x] Both items had POSITIVE labels but NEGATIVE mappings (OnValue=0) → factory registry=1 displayed OFF = UI lied
  - [x] Catalog flipped: OnValue=1, CfgValue=1, DefaultValue=0, MissingMeansOn=true; MicrosoftDefault=1 kept
  - [x] Labels/ids unchanged; ApplyNoRemote/ApplyNoAutoReboot write paths already isOn?1:0 (consistent)
  - [x] OriDef writes 1 for both → toggles display ON after OriDef; SysDef raw-value restore unaffected
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (b34)
  - [ ] Owner runtime verify (single round): fresh load registry=1 → both ON; post-OriDef both ON + [VERIFY] actual=1
- [x] **Fix: WYSIWYG export overlays pending queue** — v1.6.5 b32 (BUILD OK)
  - [x] Export reads LIVE state per item, then OVERLAYS deferred queue — items with a pending state export their PENDING value (IsOn + Value) so toggle positions == exported JSON
  - [x] Per-item log format: `[EXPORT] <id>: live=<bool>, pending=<bool|none>, exported=<bool>`
  - [x] Old WARNING banner replaced by `>> Export includes N pending (unapplied) toggle(s) as their pending state.` (only when N > 0)
  - [x] Import path unchanged (wrapper + legacy root-list); profileVersion stays 1.2.0
  - [x] Build 0 errors (4 pre-existing CS0414 warnings); deployed Portable/ + OUTPUT_READY/Portable/ (254,464 bytes @ 2026-08-29 19:03, b32)
  - [x] New export log strings verified inside deployed exe binary
  - [x] Backend round-trip test with shipped Newtonsoft.Json.dll (tests/export_roundtrip_test.cs): wrapper serialize→parse OK + legacy root-list OK → PASS
  - [ ] Owner runtime verify: toggle 3 items WITHOUT APPLY → Export → JSON shows the 3 toggled values + [EXPORT] live/pending/exported triples; after APPLY → Export again → same values (live matches)
- [x] **Fix: Export/Import integrity (stale export + round-trip)** — v1.6.5 b31 (BUILD OK)
  - [x] Export reads LIVE state per item (new ComputeLiveIsOnForExport — mirrors LoadRegistryStates READ branches, read-only); stale cached i.IsOn removed
  - [x] Safe live cmd queries: bcdedit /timeout (bcd_timeout), powercfg idle min (monitor/sleep_timeoff); sec_devdrive/sec_exclusion last-applied + type=cmd logged
  - [x] Per-item log `[EXPORT] <id>: registry=<val>, IsOn=<bool>, type=<reg|cmd>` + pending-queue WARNING banner
  - [x] profileVersion bumped to 1.2.0 (item shape {Id, Category, IsOn, Value} unchanged)
  - [x] Import round-trip fixed: accepts wrapper {items:[...]} AND legacy root-list; deferred-queue import path untouched
  - [x] Export file verify: size + LastWriteTime within 5s logged
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (255,488 bytes @ 2026-08-29 17:37:17, b31)
  - [x] Backend round-trip test (shipped Newtonsoft.dll): wrapper/legacy/serialize→parse all OK
  - [ ] Owner runtime verify: toggle 3 items → APPLY → Export → JSON matches live registry; Export→Import→APPLY restores profile
- [x] **Fix: DeadEnd ON color → neutral dark gray** — v1.6.4 b30 (BUILD OK)
  - [x] DeadEnd/Paradise7 active card label + locked-row hint → `Colors.DarkGray` (#FFA9A9A9 frozen); AccentBrush teal removed; BLOCKED chips (~L420) untouched
  - [x] ShockingPink/NeonGreen definitions kept in Styles.xaml (future use)
  - [x] Build 0 warnings / 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ via PostBuildCopyPortable
  - [ ] Owner runtime verify: DeadEnd ON shows gray/black (not teal/green/pink)
- [x] **Fix: TP popup URI to threatsettings page** — v1.6.4 b29 (BUILD OK)
  - [x] All TP-popup launch paths ([DEP] + [POPUP] + legacy dialog) chain windowsdefender://threatsettings → ms-settings:windowsdefender → windowsdefender:// root; success log "[POPUP] Opened Virus & threat protection settings page"
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        5AC8632680E88FFF0EEB98337901B724C71D36A0A6C8B61593DF4606FC2F3F9D, 250,880 bytes @ 2026-08-27 16:50:33, b29)
  - [ ] Owner runtime verify: button opens the "Virus & threat protection SETTINGS" page with "Manage settings" visible
- [x] **Fix: TP popup URI + DeadEnd color revert** — v1.6.4 b28 (BUILD OK)
  - [x] TP popup opens `windowsdefender://threat` directly — [DEP] + [POPUP] + legacy dialog paths; ms-settings fallback intact
  - [x] DeadEnd/Paradise7 active card label + locked-row hint → `AccentBrush` (theme teal/green default); BLOCKED chips (~L414) untouched
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        7018C0002F63F1EFA1B098F9E93113460468E9B4F011870414EA23C1AF821C68, 250,368 bytes @ 2026-08-27 16:11:52, b28)
  - [ ] Owner runtime verify: TP popup lands on Virus & threat protection page; DeadEnd ON glows teal/green (not pink)
- [x] **Title bar versioning + popup palette revert** — v1.6.4 b27 (BUILD OK)
  - [x] MainWindow Title reads version+build_number from version.json ("1 More Click v1.6.4 (b27)") — hardcoded "v5.7" removed
  - [x] Popups use theme defaults only (CloseGuard apply btn, TP glyph, MessageDialog glyph/fallback, Info/Error/Confirm accents)
  - [x] DeadEnd/Paradise7 extreme locks + BLOCKED chips KEEP ShockingPink (lines ~341/~414 untouched)
  - [x] ShockingPink/NeonGreen definitions kept in Styles.xaml
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        25141F722A9182295432746A9A071DCE189A8DEC481AFD116AE54E104B0AFD4D, 250,368 bytes, b27)
  - [ ] Owner runtime verify: title marker + open every popup type on elevated Win11
- [x] **ALL popups → Tsundere Thai + Modern style** — v1.6.4 b27 (BUILD OK)
  - [x] ZERO MessageBox.Show left in src (verified by scan) — 14 call sites converted
  - [x] New `ModernMessageDialog : ModernDialogBase` + static `ModernPopup` helpers (Info/Error/Confirm)
  - [x] BackgroundCfgTab: ctor/ApplyAll/SysDef/OriDef admin warnings, UAC fail+restart, Explorer-restart,
        legacy ShowTamperProtectionDialog (reuses TamperBlockDialog), SysDef/OriDef/Import/Lazarus confirms — all Thai tsundere, varied phrasing
  - [x] App.xaml.cs startup non-admin warning + MainWindow tab-open exception → ModernPopup.Error
  - [x] ShockingPink error/warning glyphs, NeonGreen confirm primary buttons
  - [x] TP popup opens Virus & threat protection directly: windowsdefender://Threats FIRST,
        fallback ms-settings:windowsdefender ([DEP] + [POPUP] paths)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        0D090369DA36AAEED82D947C6ED60BEC65FEB4D2894336C5A9F1331C317BBF7E, 250,368 bytes, b27)
  - [ ] Owner runtime verify: open every dialog type on elevated Win11 (OriDef confirm, SysDef confirm,
        Import, Lazarus Pit, TP block, CloseGuard, non-admin start warning)
- [x] **Fix Defender popup trigger covers ALL OFF-block reasons** — v1.6.3 b26 (BUILD OK)
  - [x] MarkDefenderTpBlock fires on "Tamper" / "engine still active" / "TP must be OFF" / unauthorized ACL error
  - [x] MsMpEng runtime-check + RTP revert branches now re-arm the popup (were silent before = owner repro case)
  - [x] OriDef DeadEnd clear verified already in place since b25 (flags cleared, board unlocked, UI synced, wiring OK)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical exe, b26)
  - [ ] Owner runtime verify: Defender OFF blocked (any reason) → TamperBlockDialog; OriDef while DeadEnd ON unlocks board
- [x] **Fix TP popup trigger + OriDef/DeadEnd conflict + Tsundere UI Polish** — v1.6.2 b25 (BUILD OK)
  - [x] MarkDefenderTpBlock covers master + TamperDependentIds (whole Defender family)
  - [x] TamperDependencyDialog + TamperActiveDialog merged → TamperBlockDialog (tsundere Thai),
        button opens ms-settings:windowsdefender first, fallback windowsdefender://Threats
  - [x] OriDef while DeadEnd/Paradise7 ON: extremes cleared, board unlocked, UI synced to factory
  - [x] ModernDialogBase: no default chrome, AllowsTransparency, rounded 8, shadow 10/3/0.3, custom title bar
  - [x] CloseGuardDialog tsundere Thai (บันทึกเลย/ทิ้งไป/คิดก่อน), Apply-now = NeonGreen
  - [x] ShockingPink #FFFF007F + NeonGreen #FF39FF14 added to Styles.xaml + applied (extreme locks, BLOCKED chips, warning glyph, success action)
  - [x] Button/card shadows reduced 50% (Opacity 1 → 0.5 in NeoCard/NeoBtn)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256 AE50BF41CC4449DC…, b25)
  - [ ] Owner runtime verify: TP popup click-through + OriDef round-trip on elevated Win11
- [x] **TP auto-open popup — Defender OFF blocked by Tamper Prot. self-defense** — v1.6.1 b24 (BUILD OK)
  - [x] APPLY ALL: `defender` OFF write blocked by "TP self-defense ACTIVE" → modal
    once per session: Title "Tamper Protection Active", [Open Windows Security] →
    `ms-settings:windowsdefender` (fallback `windowsdefender://Threats`), [Later]
  - [x] Reuses `ClassifyWriteFailure` message; never fires on "Defender engine
    still active" branch; no auto-restart / force-close
  - [x] Later/close → toggle STAYS PENDING (re-queued OFF in `_systemPendingStates` +
    `_hasSystemPending`) → next APPLY ALL retries after manual TP disable
  - [x] Log: `[POPUP] TP self-defense detected, opened Windows Security.` /
    `[POPUP] TP self-defense detected — user chose Later; Defender toggle stays PENDING.`
  - [x] Only on APPLY ALL (DeferredQueue compliant); WU / HEADSHOT / lock / revmap untouched
  - [x] Build 0; deployed Portable/ + OUTPUT_READY/Portable/ (identical, b24)
  - [ ] Owner runtime test on live Win11: popup auto-opens once, Open button works,
    Later keeps PENDING, retry-after-manual-disable; uac_off / wu_os regression green
- [x] **WU semantics alignment — wu_os inversion + MissingMeansOn** — v1.6.1 b23 (BUILD OK)
  - [x] `wu_os` INVERTED: ON = updates enabled = write `NoAutoUpdate=0` (or absent), IsOn when
    registry==0/absent; OFF = updates blocked = write 1; `MissingMeansOn=true`
  - [x] `MissingMeansOn=true` for `wu_store` (absent = auto-download ON); `wu_driver` already true
  - [x] `wu_latest` / `wu_msprod` keep `MissingMeansOn=false` (factory = extras OFF)
  - [x] `MicrosoftDefault=0` added to `wu_os` (OriDef restores MS factory); the write/load/revmap
    path untouched (all generic over catalog OnValue/DefaultValue/MissingMeansOn/MicrosoftDefault)
  - [x] VERIFY (semantic harness, 19/19 PASS): DeadEnd APPLY writes NoAutoUpdate=1; Paradise7
    APPLY writes 0; OriDef → wu_os/driver/store/services ON, wu_latest/msprod OFF; all-ON→P7,
    all-OFF→DeadEnd
  - [x] docs/headshot_reference.md SUPERCOMBO table updated + marked `(fixed)`
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/
    (identical, version.json 1.6.1/b23 both)
  - [ ] Owner runtime test on live Win11: DeadEnd/Paradise7 round-trip + OriDef factory display

- [x] **OriDef semantics fix — restore MICROSOFT factory defaults, not snapshot** — v1.6.1 b22 (BUILD OK)
  - [x] `RegistryEntry`/`CfgItemVm`: new `MicrosoftDefault` field (object, null ⇒ DELETE)
  - [x] Catalog: show_hidden=2, show_ext=1, show_sysfiles=0, wu_store AutoDownload=4,
    wu_driver ExcludeWUDriversInQualityUpdate=0, sec_defender DisableAntiSpyware=0,
    sec_tamper TamperProtection=4
  - [x] OriDef = new `RestoreOriDefFactoryValue`: MicrosoftDefault → write +
    `[ORIDEF] <id>: Microsoft factory = <v>`; absent → `no factory value defined -> DELETE`;
    per-item `[VERIFY] desired=<factory|absent>, actual=<v>`; summary OK/BLOCKED intact
  - [x] OriDef no longer reads snapshot (grep clean: snapshotOri/oriSnapshotKeys gone)
  - [x] SysDef unchanged (snapshot via RestoreRegistryValue — now SysDef-only);
    command-type items factory behavior unchanged; Export/Import untouched
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ +
    OUTPUT_READY/Portable/ (identical bytes, version.json 1.6.1/b22 both)
  - [ ] Owner runtime test on live Win11: OriDef log shows `Microsoft factory = 4/0/0/…`
    for the 7 catalog items + DELETE lines for factory-absent items; uac_off/actctr regression

- [x] B-5 — Explorer additions: Shortcut Arrow Removal + Classic Context Menu (BUILD OK)
  - [x] lnk_arrow_off: HKCU\...\Explorer\IsShortcut STRING — ON = "" (arrow removed), OFF = delete value (arrow restored); win10+win11
  - [x] ctx_classic: HKCU\...\CLSID\{86ca1aa0-...}\InprocServer32 default "" — ON = create (classic), OFF = DeleteKeyTree whole CLSID key (modern Win11); grayed on win10
  - [x] DeferredQueue compliant: SystemSpecialAction routing — toggle click queues only, APPLY ALL writes; per-item try/catch never aborts batch; ApplyToggle safety net
  - [x] Bulk coverage: SysDef (snapshot ABSENT ⇒ delete), OriDef (factory restore), Export/Import automatic via generic loops
  - [x] Logs: [EXPLORER] Shortcut arrow / Context menu lines + per-item [VERIFY]; APPLY ALL info message "Explorer settings changed..." + no auto-restart Explorer
  - [x] RegistryHelper additions: KeyExists + DeleteKeyTree (idempotent, never throws — same style as DeleteValue)
  - [x] Housekeeping: scratch files deleted (commit_msg*, diff_*, *.py helpers, tmp/, unlocked) + .gitignore patterns added
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/; v1.6.0 b21
  - [ ] Owner runtime test on live Win11: arrow round-trip, classic menu round-trip, restart-required message shows once, uac_off regression still passes

- [x] B-3 P7 — regression fix: restore tamper row + master cascade lock + Dev Drive gating (BUILD OK, runtime verify pending)
  - [x] R1: Security category renders EXACTLY 11 KB rows incl. Tamper — sec_devencrypt moved to existing System Settings category (owner decision Option 3); id/key/SysDef/OriDef/Export/Import unchanged; ACL-bypass write preserved
  - [x] R2: master OFF → queue subs OFF via SAME deferred queue + LOCK+GRAY (IsLocked, opacity 0.3); master ON → unlock + cancel only cascade-originated OFF-queues + restore saved states; on-load locks when registry reports Defender disabled ([LOCK] log)
  - [x] R3: Dev Drive Protection WORKING on build >= 22631 (fsutil devdrv setFsFilterPolicy default/detachable via existing command path); grayed ONLY below 22631; denied write → ClassifyWriteFailure → truthful BLOCKED chip; no fake OK
  - [x] R4: APPLY ORDER preserved tamper -> win_defender -> rtp -> rest ([ORDER] log intact); uac_off regression-checked untouched
  - [x] Build 0 errors (clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/; v1.5.2 b20
  - [ ] Owner runtime test on live Win11 23H2+: 11 rows order, cascade lock+gray observable, master ON unlock restores states, devdrive toggle round-trip, devdrive BLOCKED chip truthfulness

- [x] B-3 P6 — Defender master cascade + popup wiring fix + leftover row removal (BUILD OK, superseded by P7 R2 lock restore)
  - [x] Master cascade: Defender OFF auto-queues OFF (slide + ◉ PENDING, never gray): sec_tamper / sec_rtp / sec_cloudprot / sec_samplesubmit / sec_ss_defender / sec_ss_edge / sec_ss_store / sec_pua — via SAME deferred queue; EXIT sec_exclusion + sec_devencrypt untouched; Defender ON cascades nothing
  - [x] A1 gray/lock removed: ApplyMasterSwitchLock / LockSecuritySubItems / UnlockSecuritySubItems / _securityMasterLock deleted
  - [x] Popup re-armed per toggle click — HandleTamperDependency covers ALL guarded ids incl. sec_rtp; one click = at most one popup
  - [x] Leftover bottom "SmartScreen" row gone: RenderList no longer bypasses SecurityHiddenIds filter
  - [x] P6 Task 4: VERIFY-fail rows keep desired position + red BLOCKED chip (no silent snap-back); refocus re-reads + clears chips
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/; v1.5.1 b19
  - [ ] Owner runtime test on live Win11: cascade slide+PENDING, popup per action, BLOCKED chip persist until refocus

- [x] B-3 P5 — sidebar order, security labels/order, tamper dependency UX v2 (BUILD OK, runtime verify pending)
  - [x] Sidebar order: Explorer → System → WU → Windows Security → LAZARUS PIT Rescue (bottom; button conversion later)
  - [x] Security items exact order + exact labels (registry ids/values unchanged)
  - [x] sec_smartscreen hidden from display (superseded by SmartScreen | Defender/Edge/Store/PUA); bulk restore coverage kept
  - [x] Tamper auto-queue OFF via deferred queue when Defender-family item queued OFF while TP reads ON + `[DEP]` log
  - [x] One popup per episode: Open Windows Security (windowsdefender://Threats, fallback ms-settings) / Later
  - [x] Manual flip last-click-wins; window refocus re-reads Tamper registry + UI refresh; APPLY ALL VERIFY/BLOCKED unchanged
  - [x] Fixed dead id drift: MasterSwitchIds/SecurityOrderFirst win_defender -> sec_defender (A1 master lock live again)
  - [x] Build 0 errors (clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/; v1.5.0 b18
  - [ ] Owner runtime test on live Win11: security list order/labels, tamper popup flow, master lock render

- [x] B-3 P4 — merge old "Windows Security" category into "Security" (BUILD OK, runtime verify pending)
  - [x] Unique item enc_off migrated -> sec_devencrypt (exact hive/path/value/ON-OFF/MissingMeansOn preserved)
  - [x] Legacy defender category deleted: CatDefender RadioButton + CatLabels entry + defender_off/tamper_off/smartscreen_off/enc_off catalog rows
  - [x] Sidebar label "Security" -> "Windows Security"
  - [x] Orphan cleanup: SecurityOrderFirst sec_tamper first; IsDefenderSelfDefenseItem dead branches removed
  - [x] Snapshot compat: enc_off -> sec_devencrypt mapping (OriDef delete-if-absent preserved)
  - [x] Verified deferred queue / bulk buttons / export-import coverage; grep no orphans in src/
  - [x] Build 0 errors / 0 warnings (clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/
  - [ ] Owner runtime test on live Win11: Windows Security tab renders merged list, sec_devencrypt toggle round-trip

- [x] B-3 Phase 3 — Windows Security full catalog + truthful hardening — v1.4.0 b17 (BUILD OK)
  - [x] 8 new catalog items (rtp/devdrive-gated/cloudprot/samplesubmit/ss_defender/ss_edge/ss_store/pua/exclusion) with corrected values verified against Microsoft Learn
  - [x] APPLY ALL order tamper -> win_defender -> rtp -> rest + [ORDER] log
  - [x] RTP durability check (3s re-read; revert -> BLOCKED truthful message)
  - [x] A1 defender master lock/unlock + on-load locked render; A2 runtime verify (MsMpEng/WinDefend)
  - [x] Exclusion command-type item (Add/Remove-MpPreference; exclusions_added.json tracks OUR paths only)
  - [x] H1-H4 hardening (SystemRestore per-drive, UAC OriDef log truth, DEBUG-TP reason, [RESTORE] path logs)
  - [x] docs/headshot_reference.md §7 + corrections (fixed) + DisableAntiSpyware deprecation & Smart App Control notes
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/
  - [ ] Owner runtime test on live Win11: 11 rows render, devdrive grayed, exclusion add/remove round-trip, TP-blocked flows show BLOCKED chip

- [x] B-3 Phase 2 — Security bulk coverage + OriDef Delete semantics — v1.3.0 (BUILD OK, runtime verify pending)
  - [x] Security items (sec_defender/sec_tamper/sec_smartscreen) participate in SysDef / OriDef / Export / Import
  - [x] All security + WU-service + RequiresAclBypass restores route through WriteValueWithAclBypass; per-item ClassifyWriteFailure
  - [x] OriDef (and SysDef) DELETE values whose snapshot recorded ABSENT → [RESTORE] log; PRESENT keeps existing behavior
  - [x] Per-item [VERIFY] <id>: desired/actual log + OK(n)/BLOCKED(n) batch summary for SysDef & OriDef
  - [x] BLOCKED status chip (distinct red) on generic row + WU SUPERCOMBO; PENDING hides when BLOCKED; transitions PENDING→BLOCKED→clear
  - [x] Post-apply resilience: try/catch + ClassifyWriteFailure per item; single failure never aborts batch
  - [x] docs/headshot_reference.md: ACL-bypass column on SUPERCOMBO table + dedicated Security items table (ACL + TP) — cells corrected (fixed)
  - [x] Build 0 errors (clean --no-incremental); deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.3.0 b16 — not bumped, runtime verify pending)
  - [ ] Owner retest: OriDef on a value that appeared after first snapshot → DELETE + [RESTORE] log; BLOCKED chip shows red after blocked APPLY and clears when actual==desired; SysDef/OriDef summary OK/BLOCKED visible

- [x] UX-1 — close guard for pending changes — v1.3.0
  - [x] Dirty state derived live from deferred queue (item.IsPending) — covers toggle/merged-row/WU-macro/import entry points without touching them
  - [x] MainWindow.Closing guard: not dirty → silent close; dirty → 3-choice modal "You have N pending changes not applied."
  - [x] Apply now → [CLOSE-GUARD] Apply now → existing APPLY ALL handler → writes → close
  - [x] Discard → [CLOSE-GUARD] Discard → close without writing
  - [x] Cancel (button/Esc/X) → [CLOSE-GUARD] Cancel → close aborted, pending intact
  - [x] Apply loop / render / lock / revmap untouched; writes only on APPLY ALL; no pending persistence to disk
  - [x] Build 0 errors (clean rebuild); deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.3.0 b16)
  - [ ] Owner retest: queue toggles → X → Cancel keeps app open + PENDING intact; Discard closes silently (no registry write); Apply now writes then closes; no-pending close is silent

- [x] BUG FIX — reverse-mapping debug proof + TP message classification — v1.2.8
  - [x] [DEBUG-REVMAP] before/after logs in ReverseMapMacroState (allLoaded/allOff/allOn → Result Paradise7/DeadEnd/P7ext/DEext)
  - [x] [DEBUG-REVMAP-IN] entry log in HeadshotToggle_Click (captures extreme flags BEFORE mutation — pinpoints what wipes DEext)
  - [x] ClassifyWriteFailure: elevated + IsDefenderSelfDefenseItem → "TP self-defense ACTIVE" unconditionally (no IsTamperProtectionActive gate)
  - [x] [DEBUG-TP] Elevated/Item/Category/TPactive/Result log on every classified failure
  - [x] Reverse-map evaluation logic verified correct (all false → DeadEnd ON + lock; all true → Paradise7 ON + lock; null/mixed → both OFF + unlock)
  - [x] Apply loop + render/lock untouched; build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.2.8 b15)
  - [ ] Owner retest: restart all-8-false → DEBUG-REVMAP Result DeadEnd=True + board locked; restart all-8-true → Paradise7=True; TP fail while elevated → self-defense ACTIVE message

- [x] BUG FIX — wu_store OFF/ON mapping consistency + truthful TP blocked message — v1.2.7
  - [x] RegistryCatalog wu_store DefaultValue 4→2 (OFF write was emitting the ON sentinel `4`, so verify/load read it as ON)
  - [x] [VERIFY] <id>: desired=/registry=/actual= log added after every WU apply verification
  - [x] ClassifyWriteFailure covers defender-category TamperProtection writes → exact "TP self-defense ACTIVE" message (elevated), not "run as Administrator"
  - [x] Elevation check unchanged: WindowsIdentity + WindowsPrincipal.IsInRole(Administrator)
  - [x] WU apply-loop phase + render/lock logic untouched; writes still only on APPLY ALL; snapshot.json semantics unchanged
  - [x] Build 0 errors (4 pre-existing CS0414); deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.2.7 b14)
  - [ ] Owner round-trip retest: DeadEnd ON→APPLY (8 WU apply lines, wu_store desired=false actual=false, no PENDING) → restart all 8 false + DeadEnd ON + board locked; Paradise7 ON→APPLY → restart all 8 true + board locked; TP blocked message shows self-defense ACTIVE while elevated

- [x] UX/observability — selectable PIPELINE LOG + visible build marker - 2026-08-20
  - [x] PIPELINE LOG: non-selectable TextBlock → read-only TextBox (IsReadOnly=True, dark bg, green Consolas, wrap, borderless); drag-select + Ctrl+C works
  - [x] Window title shows build marker "1 More Click v5.7 (b<num>)" from version.json
  - [x] First pipeline line logs "[BOOT] build <n> @ <build timestamp>" (ReadBuildNumber/ReadBuildStamp helpers)
  - [x] csproj PostBuildCopyPortable now copies version.json to Portable/ + OUTPUT_READY/Portable (was exe-only gap)
  - [x] Build 0 errors; proof: all 3 exe copies 08/20/2026 06:23 PM / 233,984 identical; ReadBuildNumber()=13, BOOT line forms correctly
- [ ] Interactive round-trip verify on elevated Win11 (selectable log + title marker) — deferred to real UI session (headless harness can't pump WPF message loop)
- [x] BUG FIX — APPLY ALL consumes extreme WU queue while locked (DeadEnd/Paradise7) — v1.2.6
  - [x] WU deferred-queue phase in ApplyAll_Click: iterate 8 pending WU items directly (item.IsPending + _macroDesired), write locked items like normal ones
  - [x] Per-item log line: [APPLY] WU <id> -> ON|OFF + WU changes OK/BLOCKED summary
  - [x] Post-write actual-state refresh; PENDING cleared only when desired == actual
  - [x] Extreme flags stay ON after apply (user turns extreme OFF to unlock)
  - [x] WU ids excluded from system-pending + re-apply pass (consumed exactly once, no double-write)
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes)

- [x] BUG FIX — on-load WU reverse mapping (All-OFF no longer misread as All-ON = Paradise7) — v1.2.5
  - [x] Add debug log "On-load WU states: ..." inside ReverseMapMacroState BEFORE decision (true/false/null per item)
  - [x] Null-state evaluation: allLoaded && all==false → DeadEnd; allLoaded && all==true → Paradise7; null/mixed → both OFF
  - [x] Evaluation confirmed to run after LoadWuState (all 8 registry values in memory)
  - [x] Macro heads (os/driver/store) derived from same loaded states; _macroDesired seed unchanged
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/ (identical hashes)
  - [ ] Interactive round-trip verify (toggle off → apply → relaunch) on elevated Win11 session

- [x] SET B-3 hotfix — TP-aware write path + truthful error reporting
  - [x] All Security-category writes routed through WriteValueWithAclBypass (ApplyToggle + SysDef + OriDef)
  - [x] manifest requireAdministrator confirmed (app.manifest + csproj), portable layout unchanged
  - [x] ApplyToggle returns (ok, msg); per-item try/catch → single failure CONTINUES queue
  - [x] Removed FALSE "run as administrator" dialog → ClassifyWriteFailure (Requires Administrator / TP self-defense ACTIVE / BLOCKED raw)
  - [x] APPLY ALL summary logs OK list + BLOCKED list per batch
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/

- [x] SET B-2d v2 hotfix — extreme lock survives rendering (Paradise7 / DeadEnd)
  - [x] Lock baked into render path: RenderWuUi() headshot loop + RenderSupercomboToggles() (IsEnabled=false + Opacity=0.3)
  - [x] Extreme toggles (DeadEnd/Paradise7) ALWAYS enabled + full opacity
  - [x] UpdateHeadshotButtonStates() sets IsChecked only (no longer wipes lock)
  - [x] ReverseMapMacroState() sets extreme flags before first render
  - [x] ApplyParadise7() sets extreme flag before ComputeMacroStates()
  - [x] Paradise7 label → "Extreme: all 8 ON + lock board"
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/

- [x] SET B-3 Phase 1 — Windows Security category (Defender / Tamper / SmartScreen) — CODE+BUILD OK, runtime verify pending on Win11
  - [x] 3 catalog entries in new "security" category (OnValue/MissingMeansOn per B-2b; SmartScreen = STRING)
  - [x] RequiresAclBypass flag (RegistryEntry + CfgItemVm) → ApplyToggle routes sec_tamper via WriteValueWithAclBypass
  - [x] New "🔐 Security" category RadioButton in BackgroundCfgTab after LAZARUS PIT Rescue (+ CatLabels)
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/; smoke launch OK

- [x] SET B-2e Phase 2 — LAZARUS PIT Rescue (BackgroundCfgTab)
  - [x] Implement missing `LazarusPitRescueAction` handler + confirm dialog
  - [x] WMI Repair (salvage → reset fallback)
  - [x] ACL Reset (icacls on SoftwareDistribution + catroot2)
  - [x] Cache Purge (stop services → rename to .bak → restart gated by toggles)
  - [x] Store Re-register (PowerShell Add-AppxPackage)
  - [x] Remove duplicate CatDefender RadioButton in XAML (CS0102)
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/

- [x] LAZ2 — Cache Purge thread bug fix + Hard-Disable Revive step (BackgroundCfgTab only)
  - [x] Thread fix: Log() marshal ผ่าน Dispatcher; CachePurge รับ toggle states (wu_service/wu_uso) ที่ capture บน UI thread ก่อน background
  - [x] Hard-Disable Revive: engine pass 8 รายการ WU → System Default ผ่าน toggle engine เดิม + raw pass start types (wuauserv/UsoSvc/cryptSvc/WaaSMedicSvc) + coverage log
  - [x] ลำดับใหม่ snapshot -> WMI -> ACL -> Revive -> CachePurge -> Store -> summary
  - [x] Confirm dialog bullet "Re-enables hard-disabled Windows Update (services + policies)"
  - [x] Backend thread test ผ่าน (2 passes, 200 lines, no cross-thread exception) + Build 0 errors
  - [x] Owner: runtime verify rescue ×2 บน Win11 (ต้อง elevated interactive session)

## Priority 1 — Bug Fix (Cline)

- [x] Fix BackgroundCfgTab — System Settings (Claude_Debug_1)
  - [x] UAC toggle
  - [x] Security & Maintenance Notification
  - [x] System Restore Protection
  - [x] Remote Assistance
  - [x] COMPLETED (Resolved in b101) — Performance → "Adjust for Appearance" — best_appear ON writes VisualFXSetting=1 (Best Appearance); OFF path untouched
  - [x] Startup/Restart → rename "Reboot on Failure"
  - [x] System Startup Delay (merge 2 menus)
  - [x] Sleep Mode (merge 2 menus)
  - [x] AutoPlay (Control Panel + gpedit.msc)
  - [ ] Scrollbar direction + size +20%
- [x] Fix BackgroundCfgTab — Windows Update (Claude_Debug_2) — SET B-2b
  - [x] `wu_latest` — path → `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, OnValue=1, MissingMeansOn=false
  - [x] `wu_driver_off` → `wu_driver` — OnValue=0, MissingMeansOn=true
  - [x] `wu_msprod_off` → `wu_msprod` — path → `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, OnValue=1, MissingMeansOn=false
  - [x] ComputeIsOn ใช้ OnValue/MissingMeansOn (missing → MissingMeansOn)
  - [x] GetValueToApply ON → OnValue / OFF → DefaultValue
  - [x] Backward-compat NormalizeWuSnapshotKeys (old keys → new keys) + snapshot.json อัปเดต
- [x] SET B-2c — Windows Update SERVICES (wu_service / wu_medic / wu_uso) + ACL bypass — CODE+BUILD OK, runtime verify pending on Win11
  - [x] 3 service items in RegistryCatalog (ON=3/3/2, OFF=4, MissingMeansOn=true, ValueName=Start)
  - [x] RegistryHelper.WriteValueWithAclBypass: SeTakeOwnershipPrivilege P/Invoke → take ownership → grant Admins FullControl → retry
  - [x] Deferred queue: toggle=queue only, write via ApplyAll; SysDef=snapshot, OriDef=factory (3/3/2), Export/Import include 3 new ids
  - [x] No live start/stop (Start DWORD only) + "[APPLY] Service ... Reboot required" log
  - [x] Build 0 warnings / 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/; stale snapshot removed
- [x] SET B-2d — WU HEADSHOT presets + SUPERCOMBO manual UI — **DONE**
  - [x] 4 macro toggle buttons (DeadEnd, OS Update, Driver Update, Microsoft Store) + Paradise7 one-shot
  - [x] Pure-function macro mapping (engine = (OS || Driver) && !DeadEnd, DeadEnd forces all OFF)
  - [x] Accordion-style layout using Expander controls created in code-behind
  - [x] SUPERCOMBO reuses existing toggle-row rendering for 8 WU items
  - [x] Deferred queue: HEADSHOT clicks mark pending, APPLY ALL commits
  - [x] Additive behavior: Driver Update + Store keeps both active
  - [x] Reverse-mapping on load (ReverseMapMacroState) to sync HEADSHOT buttons
  - [x] DeadEnd lock: grays out OS/Driver/Store buttons when active
  - [x] Build 0 warnings / 0 errors; deployed to Portable/ + OUTPUT_READY
  - [ ] LIVE Win11 ACL-bypass verify (pending — no elevated session available here)
- [x] Global Deferred Queue: ทุก toggle ทุก category (explorer/system/wu/defender) ใช้ pending queue + ◉ PENDING marker — APPLY ALL commit แบบรวม
- [x] Fix uac_off / actctr_off ไม่แสดง ◉ PENDING marker — ให้ไหลผ่าน deferred path เดียวกับแถวอื่น
- [x] SET B-1 — File Explorer (explorer): Execute + Read logic ครบ 3 ids
  - [x] show_hidden — Hidden DWORD (ON=1, OFF=2)
  - [x] show_ext — HideFileExt DWORD inverted (ON=0, OFF=1)
  - [x] show_sysfiles — ShowSuperHidden DWORD (ON=1, OFF=0)
  - [x] READ on load: missing value = Windows default → OFF (แก้ ComputeIsOn ที่อ่านกลับด้าน)
  - [x] Explorer refresh หลัง APPLY: WM_SETTINGCHANGE broadcast → fallback restart explorer.exe
  - [x] Deferred queue คงเดิม — ไม่เขียน registry ตอนกด toggle
- [x] [SET B-1.5] Snapshot Immutability — Remove all post-apply UpdateSnapshotValue calls (10 sites)
- [x] [SET B-1.5] SysDef_Click — Full coverage (sys_protect, monitor/sleep, bcd_timeout, autoplay_off) + confirm dialog
- [x] [SET B-1.5] OriDef_Click — Full coverage (sys_protect, monitor/sleep, bcd_timeout, autoplay_off) + confirm dialog
- [x] [SET B-1.5] Apply All Coverage Audit — Verified all categories/special/cmd items
- [x] [SET B-1.5] Export — Full coverage (all items) + appVersion + timestamp
- [x] [SET B-1.5] Import — Full coverage + deferred queue + confirmation + counters


## Priority 2 — Infrastructure (Cline)

- [ ] Create scripts/backup.ps1 (functional)
- [ ] Create tests/unit/ test files
- [ ] Create tests/integration/ test files
- [ ] Update version.json to match actual build version

## NEW FEATURE BACKLOG (PENDING BUG FIXES)

- [ ] **F1: Enable Group Policy Editor (gpedit.msc) for Windows Home**
  - Target: Tab 4 (BackgroundCfgTab) as a DeferredQueue Toggle.
  - Tech Note: Requires DISM/PowerShell to install `GroupPolicy-ClientTools` package. Needs Warning Popup (takes time, may require reboot).
  - Blocker: Blocked by Bug 1c (`actctr_off`) + Bug 2 (WU category items) in Tab 4 — both must be resolved first per `07_deferred_queue.md` ground-truth rule (all Tab 4 toggles share the same Queue/Apply mechanism as `uac_off`).

- [x] **F2: Launch Microsoft System Info (msinfo32)**
  - Target: Tab 2 (UtilitiesTab) as a standard UtilityItem.
  - Tech Note: Simple `Process.Start("msinfo32.exe")`.
  - Blocker: Blocked by project convention — no new features while Tab 4 critical bugs (1c, 2) remain open.

## PARKED / KNOWN ISSUES

- [x] **Win7: App won't start - missing api-ms-win-core-file-l1-2-1.dll** (Option 1: app-local forwarder DLL - BUILD OK + WIN11 SMOKE OK; real Win7 test PENDING OWNER)
  - **Error:** `The program can't start because api-ms-win-core-file-l1-2-1.dll is missing from your computer.`
  - **Suspected cause:** .NET Framework 4.8 on Windows 7 is missing certain API set DLLs, or build target uses Universal CRT not present on Win7.
  - **Fix:** Shipped app-local forwarder `api-ms-win-core-file-l1-2-1.dll` (x64, 21936 bytes, from build-machine WinSxS amd64_microsoft-windows-m..namespace-downlevel_10.0.26100.1_none_c4588310e9a6e860) into `env\ucrt_x64\`. Existing `PostBuildCopyUcrtDlls` wildcard target deploys it beside `1MoreClick.exe` in `Portable/` + `OUTPUT_READY\Portable/` every build - UCRT count 23 -> 24. No csproj edit, no C# logic touched.
  - **Why safe on both OS families:** Win10/11 kernel API-set schema resolves `api-ms-win-*` contracts before file search - app-local file ignored, zero risk. Win7 has no l1-2-1 schema - loader falls back to normal file search - app-local forwarder satisfies the import.
  - **Forwarder exports:** GetCompressedFileSizeA/W -> kernel32 (present on Win7 [OK]); SetFileIoOverlappedRange -> kernel32 (present from Win8 - matters only if runtime calls it on Win7).
  - **Status:** `dotnet msbuild -c Release` = 0 errors / 4 pre-existing CS0414 warnings; Win11 smoke = launched, alive 5s, Responding, no new errors; **Real Win7 launch = PENDING OWNER**.
  - **Build number:** hold at b101 (Rule 04); version.json unchanged.

- [ ] **TASK B: lnk_arrow_off OFF restore + overlay cache refresh (b101 hold)**
  - **Root cause:** case (b) — registry DELETE of `HKCU\...\Explorer\IsShortcut` works (live probe: BEFORE="" → AFTER=ABSENT), but Explorer icon-cache keeps overlay hidden (visual staleness). Not a code-path bug.
  - **Fix:** `ApplyShortcutArrow()` OFF-success branch keeps non-destructive soft refresh (`WM_SETTINGCHANGE` broadcast + `ie4uinit.exe -show`, logs `[EXPLORER] overlay cache refresh: ie4uinit -show`) and shows a one-time `ModernPopup.Info` tsundere popup instead of forcing Explorer restart / deleting iconcache. Log: `[EXPLORER] Notified user: reboot/logoff recommended for shortcut arrow overlay refresh.`
  - **Read path:** unchanged (present=ON / absent=OFF); post-apply UI shows OFF truthfully.
  - **DeferredQueue:** untouched — toggle click queues only; writes on APPLY ALL via `SystemSpecialAction` (`shortcut_arrow`).
  - **Regression:** ctx_classic + show_hidden/show_ext/show_sysfiles untouched; uac_off/actctr_off/sys_protect/best_appear untouched.
  - **Build:** 0 errors / 4 pre-existing CS0414 warnings; deployed to Portable/ + OUTPUT_READY/Portable/.
  - **Build number:** hold at b101 until owner home test (Rule 04).
  - **[ ] Owner verify:** Toggle OFF → APPLY ALL → confirm arrow returns on desktop/Explorer icons; if still stale, restart Explorer or log off.

## Done

- [x] Recover source code (C# WPF)
- [x] Separate OneMoreClick.Core as library
- [x] Set up Git repository
- [x] Update project documentation
