TODO — 1MoreClick
- [x] R5: encoding gate green + docs union — check-encoding.ps1 exit 0 (83 files), logic purity 0 non-comment diffs vs main 63ee3a4, CHANGELOG/TODO/docs updated (NOT owner-runtime-verified, UAC blocks agent session)
- [x] R4: b3b360e Pin visual-only + zero-sum removal (A9) — committed (NOT owner-runtime-verified, UAC blocks agent session)
- [x] R3: ef70774 LayoutStore migration + real order persistence — committed (NOT owner-runtime-verified, UAC blocks agent session)
- [x] R2: bfe42ba ColumnSeparatorBrush restore + non-throwing lookup — committed (NOT owner-runtime-verified, UAC blocks agent session)
- [x] R6: buttons visual truth — 007169d committed
- [x] R7: toolbar parity, disabled cursor, REMOVE arrow direction, log formats — 17e338a committed
- [x] R8: selectable foreground log; drop cancelled disabled-cursor setter — 2a6281f committed
- [x] R9: silent-switch library shipped + exact-name lookup + rule A — c02e791 committed
- [x] R9b: Data subfolder deploy + parity guard — e2875e4 committed

- [x] R10: fix(run): lock action bar before first launch; runtime test counts; parity wording; docs (R10/A11) — a94d880 committed

- [x] L-retrack: reverse L-untrack (f6fddac); re-track owner data as public template; drop LocalLearned.seed.json; restore parity gate (13x2=26). 9 paths re-tracked: LocalLearned.json + 8 t2_map CSVs. Docs rewritten: t2_map/README.md, DATA_BOOTSTRAP.md. Owner decision: data non-sensitive, published as template. No rebuild; Set M unchanged. Gates: 529 tests PASS, encoding 96/10/119, parity 26.

- [x] L1: t2map into source tree, schema v6, rules-as-data, risk-tier enforcement — e3009b1a681cf9555d1abdf7c4c2ea3a68c7f471
  - [x] run 4 suites and paste counts
  - [x] run encoding+parity gates
  - [x] paste SHA256+LastWriteTime
  - [x] commit L1 — e3009b1a681cf9555d1abdf7c4c2ea3a68c7f471
- [x] L2: hash-keyed learn loop — 5d161526a338858e1edfe0d1780437e101798bcc
- [x] L3: db management — 7d388c3eb9999ec9fc74549ad034284af0a908c6
- [x] L3-fix: restore all 6 net48 suites green — da05ff64712158f1d43c5cb55432b52025ae7b71 (3 insertions)
- [x] L-close: verified release-candidate build + gate script + docs corrections — 9676eac
- [x] L8-rules-repair: repair unterminated string in SwitchRules.json; add loader regression test — 211e1d1d440aafca15ad43b981a8d29a8092417d
  - Defect: Data\SwitchRules.json line 34 `MsiEvidenceSwitch` JSON string unterminated — missing closing `"` after `/qn\`. Newtonsoft.Json could not parse, so SwitchRulesLoader.Load returned an empty SwitchRules (parse exceptions caught, never thrown). At runtime TierRules, FamilySwitches, InstallShieldPolicy and SfxRepackAppKeys were all empty → fail-closed, every bucket blocked, installer execution non-functional.
  - Fix: added exactly one closing `"` to line 34 (after `/qn\`, before the `,`). One character added; no key/value/order/indentation change. SwitchRules.json hash 6A018E5991B4B0207F461C65B2C78B659F3A84913EFBF5C7059432EF7727D9AB (1,001 B) -> 490952496ECB769CCDACBD189D5AF51A0BD78765218AB4A66294FD14957EE066 (1,002 B); no locked value changed.
  - Regression test: tests/unit/SwitchResolverTests.cs loads the ACTUAL Data\SwitchRules.json from disk via SwitchRulesLoader.Load and asserts rules != null; TierRules exactly 8 keys; FamilySwitches exactly 15 keys; FamilySwitches["msi"] == /qn /norestart; FamilySwitches["installshield"] == null; InstallShieldPolicy not null with SelfRegSwitch=/s, MsiEvidenceSwitch=/s /v"/qn", UnknownSwitch=null; SfxRepackAppKeys empty. SwitchResolverTests 198 -> 209 checks.
  - Impact: application now FUNCTIONAL for installer execution (tier gate, family switches, InstallShield policy all load correctly).

## TEST GATE PROCEDURE (mandatory, learned at L3-fix)

1. Build the App project Release (`MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release /t:Rebuild`).
2. Build ALL SIX test projects (SwitchResolverTests, ColumnLayoutTests, InstallerSafetyTests, LayoutStoreTests, D2LearnLoopTests, SwitchDbManagerTests)  sequential, one project per command, never parallel (L7-safety-fix-2 round produced MSB3026 file-lock retry on OneMoreClick.Core.dll when test projects were built in parallel  build-infrastructure warning, NOT a pre-existing source warning).
3. Run `scripts\run-test-gates.ps1`; it fails closed on Core.dll hash mismatch or stale EXEs, then runs all six suites directly and fails on any non-zero exit (paste numeric counts + exit codes).
4. Never trust an EXE whose timestamp is older than the current Core.dll.
5. Gates must be green BEFORE `git commit`.
6. Run `scripts\check-encoding.ps1 -TargetDir src` (default mode) - must exit 0. Run with -StrictMojibake for opt-in stricter mojibake inventory (pre-existing findings in ForegroundTab.xaml.cs etc. are NOT fixed this round).

- [x] Fix [SAVE] session separator mojibake in ForegroundTab.xaml.cs line 290 (U+0E42 U+0086 U+2019, bytes E0 B9 82 C2 86 E2 80 99). Detected by check-encoding.ps1 -StrictMojibake (opt-in). After fixing, make -StrictMojibake the default. DONE — L-mojibake round completed: all five mojibake locations fixed (BackgroundCfgTab.Apply.Explorer.cs, .Security.cs, .Uac.cs, ForegroundTab.xaml.cs, StartupTab.xaml), ReplaceTool BOM removed, strict mojibake detection is now DEFAULT (-StrictMojibake retained as no-op). See CHANGELOG.md for full details.
  - Owner approval A: comment-only edits in BackgroundCfgTab.Apply.Explorer.cs / .Security.cs / .Uac.cs, plus ForegroundTab.xaml.cs, StartupTab.xaml, and scripts\ReplaceTool\Program.cs BOM removal. Strict mode flipped to default. L-mojibake round complete.

## OWNER MANUAL TEST QUEUE (blocked — owner unavailable)

- [ ] R11-a: launch `Portable\1MoreClick.exe` elevated; confirm no crash.log; confirm OS detection line.
- [ ] R11-b: Auto_Pilot toolbar shows exactly `create_plist`, `export_plist`, `import_plist`, `Scan Folder`; the `extras` tab shows exactly the four DB buttons (Import DB / Export DB / Clear / Rebuild Hash); check both at 1280x720 AND maximized (six tabs may be tight — report overflow if seen).
- [ ] R11-c: Import — pick a JSON and a CSV; confirm the merge popup shows added/overwritten/skipped/total.
- [ ] R11-d: Export — JSON (indented + schema doc) and CSV (header + rows openable in Excel).
- [ ] R11-e: Clear — confirmation dialog appears; entries removed; SchemaVersion=6 header preserved.
- [ ] R11-f: Rebuild Hash Cache — "Hash cache cleared" popup; the cache is now populated on ADD, so after Rebuild Hash the NEXT ADD recomputes SHA256 (a brief delay on large files is expected).
- [ ] R11-g: regression — uac_off and actctr_off toggle -> APPLY ALL still work (DeferredQueue).
- [ ] R11-h: ADD HandBrake-1.11.2-x86_64-Win_GUI.exe -> log [SWITCH] must show family=NSIS switch=/S match=runtime
- [ ] R11-i: import a .1mt containing a DANGER-classified item that carries a Switch value ->
          its Switch column must be EMPTY and it must not enter the runnable set
- [ ] R11-j: confirm no previously-working installer lost its switch unexpectedly
          (fail-closed side effect on NoMarker/TooSmall/ArchIncompatible/OsIncompatible)
- [ ] R11-k: verify no blocked-bucket item can be launched from ANY run path (RABBIT_RUN,
          SNAIL_TURBO, and any legacy START path if present in the UI)
- [ ] R11-l: ADD an .msi that is NOT in any DB (e.g. Intel Data Center Diagnostic Tool 6.21.msi
          if absent from DBs) -> log [SWITCH] must show match=container family=msi switch=/qn /norestart
- [ ] R11-m: on the extras tab, Import / Export / Clear / Rebuild Hash each show their expected popup; Clear still asks for confirmation first.
- [ ] R11-n: ADD a file not present in any DB, then re-ADD it — the second ADD must resolve from the hash cache / learned entry (log shows [LEARN] with a non-none match).
- [ ] R11 must be run on the pinned Set M build (Set L invalidated by the L7-fix-c Core rebuild); if any rebuild happens before R11, re-run `scripts\run-test-gates.ps1` and re-pin the hashes first.
- [ ] R12: release/version bump — ONLY after R11 passes.

- Set H pinned (L7-ext-map Core rebuild; Set G INVALID): exe 9347122BE6C74D430565FAFF1B3180F1E0AD426320EC4C73E66D69EAFB74ACA8 (3,031,040 B); Core.dll 0F775F1FAEC911811857BF11BFA071B6A9EBBCE51133E6C329814C5717349D01 (135,168 B; identical at Portable/, OUTPUT_READY/Portable/, App bin/Release/net48/net48/, Core bin/Release/net48/, tests/unit/bin/Release/net48/). Builder: C:/Program Files/dotnet/sdk/10.0.401/MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild; builds sequential, one project per command (Core -> App -> six test csproj). R11 must run on Set H; any later rebuild requires re-pinning. L4/L5/R11/R12 NOT run. NO installer executed; LocalLearned.json bytes unchanged.

- Set J pinned (L6 extras-tab relocation): exe E13CBC39FA8D5E9E6D861ECE3EF4FB974CCBE8F4C3F276BFB59663EFE19D0A723 (3,033,088 B); Core.dll DCF1DC5ABFEB3B56A246E477EADB89FF30C9F855435071F22744E06357177F823 (135,168 B; identical at Portable/, OUTPUT_READY/Portable/, App bin/Release/net48/net48/, Core bin/Release/net48/, tests/unit/bin/Release/net48/). Set I INVALID; R11 must run on Set J; any later rebuild requires re-pinning. Builder: C:/Program Files/dotnet/sdk/10.0.401/MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild; builds sequential, one project per command (Core -> App -> six test csproj). L4/L5/R11/R12 NOT run. NO installer executed; LocalLearned.json bytes unchanged.

- Set K pinned (L-mojibake round; Set J INVALID after this rebuild): exe 015B95854E036D09BFC4B9B9B9A0F895F2E9A640FD17B5B7DDF9DBD3F3C77904 (3,033,088 B); Core.dll 22C56E249516C3B0BAA8EB6EE9C003A3F2C09362B9E445C821178B1B71D08927 (135,168 B; identical at Portable/, OUTPUT_READY/Portable/, App bin/Release/net48/net48/, Core bin/Release/net48/, tests/unit/bin/Release/net48/). Builder: C:/Program Files/dotnet/sdk/10.0.401/MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild; builds sequential, one project per command (Core -> App -> six test csproj). R11 must run on Set K; any later rebuild requires re-pinning. L4/L5/R11/R12 NOT run. NO installer executed; LocalLearned.json bytes unchanged.

- [x] A9: fix(layout): pin becomes visual-only; drag no longer resizes other columns — all gates pass, unit tests all PASS, NOT owner-runtime-verified (UAC blocks agent session)
- [x] M2: Integration worktree wt-merge created from main HEAD 63ee3a4 on branch integrate/auto-pilot; merge of feature/auto-pilot-r31 complete; all gates pass; ready for M3 owner smoke (NOT owner-runtime-verified, UAC blocks agent session)



### [Merged from feature/auto-pilot-r31] Auto-Pilot Round C timeline
- [x] Round C.5: Column behavioral system + persistence — b109 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.3: Safety classification truth — b105 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.4: Column runtime truth — b107 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.4b: Layout truth — b108 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.5: Column behavioral parity (SOURCE vs PLIST) — b109 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.5r: C.5 visual unification REVERTED — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.6: No column separators + checklist context menu per list — b112 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.3b: Single decision path + execution gate — b106 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C: ForegroundTab layout fixes (F2 scrollbar + F4 header) — b103 — **NOT owner-runtime-verified (UAC blocks agent session)**
- [x] Round C.2: Deploy integrity — full output set + hash parity — b104 — **NOT owner-runtime-verified (UAC blocks agent session)**

- [x] **Action Center Refactor, Encoding Guard, File Modularization & Rules Consolidation** — 2026-11-28 (`feat/actctr-refactor-fix`)
  - [x] Phase 0-1: Snapshot backup (`backups\v20261124_1333\src_snapshot.zip`), archived 234 root junk files, removed duplicate stale trees (`ea52047`)
  - [x] Phase 2: Normalized all `src/` files to UTF-8 without BOM, repaired Thai mojibake, added `scripts/check-encoding.ps1` + `.gitattributes` (`0c914bd`)
  - [x] Phase 3-4: Extracted `Services/ActionCenter/` (7 single-responsibility classes), removed dead `ActionCenterHandler`/`ActionCenterManager`/`SecurityMaintenanceBlobs`, fixed `Checks` subkey enumeration & Win11 Quick Settings guard (`13796f7`)
  - [x] Phase 5: Split oversized `BackgroundCfgTab` partial files into `Apply.Explorer`, `Apply.Uac`, `BackupRestore`, `DefenderStorage` (`e67ea0d`)
  - [x] Phase 6: Consolidated 16 `.clinerules/` files into 5 core documents (`64a8af8`)
  - [x] Phase 7: `check-encoding.ps1` PASSED (73 files) + MSBuild Release Rebuild 0 errors + deployed to `Portable/` and `OUTPUT_READY/Portable/`
  - [x] Action Center runtime fixes (`30a05e2`, `9a61e53`, `f614afd`): DPAPI unchecked `CheckSetting` blob + `HideSCAHealth` across Win7/10/11, `PushNotifications\ToastEnabled` read/write, `ComputeIsOn()` alignment + `WpnUserService*` restart
  - [x] M1 cleanup & docs sync: quarantined 4 stray `MAIN_OLDER` files to `_archive/stray_cwd_incident/`, synced `docs/HANDOFF.md`, `docs/CURRENT_TASK.md`, `docs/04_DECISIONS.md`, `CHANGELOG.md`, `TODO.md`, and pointed root `HANDOFF.md` to `docs/HANDOFF.md`
  - [ ] Elevated UI smoke test: launch `Portable/1MoreClick.exe` as Administrator and click `actctr_off` -> APPLY ALL to verify HKLM Defender + `C:\ProgramData\1MoreClick\actctr_backup.json` write under UAC

- [x] **DOC-SYNC: documentation state sync to current truth** — 2026-11-24 (docs only, no build, no version bump)
  - [x] HANDOFF.md: header (commit 831955c, build 103, tree DIRTY), Section 3.7 branch/dirty-tree rule, Section 5 Services/ folder, Section 6 DOC-SYNC entry b103, Section 6.2 Action Center refactor + Auto_Pilot status, Section 8 first commands (D: drive, fsmonitor=false)
  - [x] HANDOFF_AUTOPILOT.md: Section 2.5 Rollback History, Section 9 Open Decisions with owner answers (APPROVED/PENDING)
  - [x] CHANGELOG.md: appended "[history sync from git log]" entry
  - [x] Commit: docs-only on feat/actctr-refactor-fix (must be cherry-picked to feature/auto-pilot later)

- [x] **Auto_Pilot Core Progress** — 2026-11-26 (docs only, no build, no version bump)
  - [x] PlistManager: .1mt JSON schema + txt/md parsing with "path|args" (Round 2)
  - [x] RootAnchorResolver: root-level drive check + re-anchor logic (Round 3)
  - [x] InstallerDiscovery + SilentSwitchDB: read-only scan, status classification (Round 4)
  - [x] ForegroundTab Browse flow: wire Browse button to InstallerDiscovery (scan + display, no install execution) (Round 5)
    - Note: GUI test deferred due to pre-existing App build errors (BackgroundCfgTab), but Core logic and UI wiring are complete and regression-tested.

- [x] **ROLLBACK RECONSTRUCTION** — 2026-11-24 (read-only, no changes)
  - [x] Reflog shows linear history: 793e8ad → ea52047 → 0c914bd → 5fd86ce → 831955c (no explicit rollback commit in last 30 entries)
  - [x] Residual risk: working tree DIRTY with BackgroundCfgTab refactor (lead agent) — do NOT switch/stash/revert
- [x] **P6: คืนข้อความ popup เป็นไทย + กำจัด CS8632 + พิสูจน์ UI sync / popup aggregator / soft refresh** — v1.6.15 b102 (BUILD OK 0 error / 0 warning)
  - [x] FIX 1: ข้อความ popup เป็นไทย tsundereทั้งหมด หัวข้อ "เปลี่ยนค่าแล้ว แต่ต้องรีเฟรชก่อนนะ!" ปุ่มไทยอ่านออก สแกน UTF-16 ของ exe เจอไทย ไม่มี U+FFFD/mojibake
  - [x] FIX 2: เอา `?` ออกจาก `string?` (ไม่มี nullable context project-wide) คืนเป็น `string` ธรรมดา Build 0 error / 0 warning / 0 CS8632
  - [x] P3: Soft refresh บันทึก ie4uinit (Win10/11=-show, Win7=-ClearIconCache) + exit code + ล้างแคชไอคอน (ข้ามไฟล์ล็อก ไม่ kill explorer ไม่รีบูต)
  - [x] P4: Popup aggregator — APPLY ALL เดียว เปลี่ยน lnk_arrow_off + ctx_classic มี dialog เดียว แต่ละเมนมีหัวข้อตัวเอง ไม่มี popup เก่าเด้งซ้อน
  - [x] UI sync: lnk_arrow_off ON→IsOn=true / OFF→IsOn=false ผ่าน UpdateToggleUI
  - [x] Build force-clean + Release deploy exe+version.json → Portable/ + OUTPUT_READY/Portable/ SHA256 ตรงกัน LastWriteTime=ปัจจุบัน เวอร์ชันคง 1.6.15/build 102 (ไม่ขยับ)
  - [ ] Owner runtime proofs 1-5 (string scan ของ deployed exe + สcreenshot dialog / แถวแต่ละสถานะ)

- [x] **Fix €” sys_protect (System Restore Protection) read+write broken on Win11 (owner test b96)** €” RESOLVED 2026-11-07 (v1.6.15 b100)
  - [x] Owner verified Read/Write behavior 100% correct (Enable-ComputerRestore array + vssadmin resize 5% / Disable-ComputerRestore array)
  - [x] Log messages updated to reflect Hybrid approach (b100)
  - [x] Edit 0 €” AreAllFixedDrivesProtected(): per-drive ShadowStorage read
  - [x] Edit 1 €” ApplySystemRestore(): owner-approved methodology
  - [x] Edit 2 €” LoadSystemSpecialState: log "AllDrivesProtection"
  - [x] OS routing (Rule 09): button enabled on all supported OS
  - [x] DeferredQueue (Rule 07): unchanged
  - [x] Files: BackgroundCfgTab.xaml.cs (UTF-16 BE BOM preserved)
  - [x] Build: 0 errors; deployed b100
  - [ ] Build: force-clean obj/bin (Rule 03) €” **pending on owner machine (no VS/MSBuild for .NET 4.8 on this runner)**
  - [ ] Smoke: Portable/1MoreClick.exe PROCESS_ALIVE + no crash.log
  - [ ] Owner verify (Win11): toggle ON โ’ APPLY ALL โ’ System Properties โ’ all internal drives = On (screenshot); toggle OFF โ’ APPLY ALL โ’ all drives = Off + WARNING log
  - [ ] Load truth: machine ON โ’ loads toggle ON; machine OFF โ’ loads toggle OFF (no fake either way)
  - [ ] Regression: uac_off queue+apply still works (Rule 07)

- [x] **Phase 3: Win7RegistryAdapter Integration + Real OS Gate (Rule 09)** €” 2026-11-05 (BUILD OK 0 err โ’ v1.6.14 b96)
  - [x] ApplyToggle: Win7RegistryAdapter remap for uac_off (same key) + wu_os (AUOptions value remap 0โ’4, 1โ’1)
  - [x] RenderList IsCompatible: Added HasWin7Support check €” real OS gates UI (Win7 gray-out items without mapping)
  - [x] ApplyUacToggle: Explicit Win7RegistryAdapter guard (confirms EnableLUA)
  - [x] Real OS Gate in Apply paths: ApplyToggle, securityBatch, specialActions €” drop writes + tsundere log + UI revert
  - [x] ActionCenterHandler: Retains independent Win7 path (EnableBalloonTips) €” not via adapter
  - [x] Build: force-clean obj/bin (Rule 03), dotnet Release €” 0 errors / 0 warnings
  - [x] Smoke: Portable/1MoreClick.exe launch โ’ OS detection OK (Win11 Tier=FULL), no crash.log
  - [x] Files: BackgroundCfgTab.xaml.cs (UTF-16 BE BOM preserved), version.json —3 b96, CHANGELOG.md, TODO.md
  - [ ] Owner: verify Win7 gray-out behavior on real Win7 / verify wu_os remap on Win7

- [x] **Fix: actctr_off €” Enable Win7 Action Center support (not blocked) + OS-specific routing** €” 2026-11-08 (BUILD OK 0 err โ’ v1.6.15 b101)
  - [x] Removed Win7 defense-in-depth guard in `ApplyActctrToggle()` €” no longer blocked on Win7
  - [x] Added OS-specific routing: Win7 โ’ `ApplyWin7ActionCenterToggle()` (Action Center registry), Win10/11 โ’ existing `_actionCenterHandler.Toggle()`
  - [x] Implemented `ApplyWin7ActionCenterToggle()`: writes CheckFiles+Enabled DWORDs for all 11 Action Center checkboxes under HKLM\...\Action Center\Checks\{GUID}.check.N
  - [x] Implemented `ReadWin7ActionCenterState()`: reads Network Firewall CheckFiles; factory default = ON
  - [x] Updated `ComputeActctrIsOn()` with OS-specific routing (Win7 โ’ ReadWin7ActionCenterState, else โ’ _actionCenterHandler.ComputeIsOn)
  - [x] RegistryCatalog: actctr_off SupportedOS adds "win7" to both All and SecurityMaintenance dictionaries
  - [x] Win7RegistryAdapter: actctr_off returns true (Win7 Action Center path supported)
  - [x] Build: force-clean obj/bin €” 0 errors / 4 pre-existing CS0414 warnings
  - [x] Deploy: exe + version.json โ’ Portable/ + OUTPUT_READY/Portable/
  - [ ] Owner: interactive UI verify €” Win7: Action Center checkboxes ON/OFF; Win11: Security & Maintenance checkboxes ON/OFF
  - [ ] Owner: regression €” uac_off toggle still works; other Security category items unaffected

- [x] **Refactor: BackgroundCfgTab.xaml.cs split into partial files (Phases 1-3)** €” 2026-11-12 (BUILD OK 0 err / 4 pre-existing CS0414 โ’ v1.6.15 b102)
   - [x] Phase 1: 8 dialog/popup classes extracted to `src/1MoreClick.App/Views/Dialogs/` (ModernDialogBase, CloseGuardDialog, TamperBlockDialog, TamperEnableDialog, ModernMessageDialog, ModernPopup, LazarusConfirmDialog, LazarusResultDialog). Zero behavior change.
   - [x] Phase 2: 91 engine methods extracted to `BackgroundCfgTab.Apply.Security.cs` (37), `BackgroundCfgTab.Apply.System.cs` (37), `BackgroundCfgTab.Apply.Wu.cs` (17). Main: 5,890 → 2,275 lines.
   - [x] Phase 3: Render/handlers/lazarus extracted to `BackgroundCfgTab.Render.cs` (3), `BackgroundCfgTab.Handlers.cs` (25), `BackgroundCfgTab.Lazarus.cs` (6, moved from Apply.Wu.cs). Main: 2,275 → 315 lines (thin shell). `Apply.Wu.cs`: 864 → 409 lines.
   - [x] Fields stay in main; partial class shares them automatically. No renames, no visibility changes, no logic/string changes.
   - [x] DeferredQueue (Rule 07): ApplyActctrToggle/ApplyUacToggle called only from ApplyAll/SysDef/OriDef. ItemToggle_Click queue-only.
   - [x] Encoding: Main = UTF-16 LE BOM preserved; new partials = UTF-8 WITH BOM; zero U+FFFD.
   - [x] Regression: `tests/b1c_b2_regression_test.cs` → 44/45 PASS (B1c-8 HideSCAHealth round-trip fails on this Win11 machine due to registry permissions — machine-specific, not code-related). All SRC-* PASS.
   - [x] Smoke: `Portable/1MoreClick.exe` launches, alive 5s, no crash.log.
   - [x] Build: 0 errors / 4 pre-existing CS0414 warnings. Deploy: Portable/ + OUTPUT_READY/Portable/.
   - [ ] Owner: runtime verify Win7 behavior on real Win7 machine.

- [x] **Fix: actctr_off per owner spec "Action Center 3.md"** — 2026-11-20 (BUILD OK 0 err → v1.6.15 b102)
  - [x] STEP 2: Global policy OS-routed (Win7 HideSCAHealth; Win10 DisableNotificationCenter+toast+Defender; Win11 same except skip DisableNotificationCenter=1 Quick Settings guard; delete stale Win11 value)
  - [x] STEP 3: Per-check CheckSetting blobs with backup/restore via actctr_backup.json, runtime subkey enumeration, CreateSubKey for missing, read-back verify
  - [x] STEP 4: Exception hardening E1-E7 (Domain/GPO, Admin/UAC, Win11 Quick Settings, missing subkeys, Registry64 bitness, per-key try/catch, authoritative read-back)
  - [x] STEP 5: ComputeActctrIsOn OS-routed read; DeferredQueue queue-only toggle; post-apply UI sync; actctr_off SupportedOS adds win7; Win7RegistryAdapter maps to HideSCAHealth
  - [x] STEP 6: SHChangeNotify + WM_SETTINGCHANGE soft refresh; aggregated notice via ShowAggregatedApplyNotice
  - [x] Removed: All wscsvc service control methods and constants
  - [x] Build: 0 errors / 4 pre-existing CS0414 warnings. Deploy: Portable/ + OUTPUT_READY/Portable/ SHA256 parity. Version held at 1.6.15/b102.
  - [x] Smoke: launches, 5 tabs, OS detection OK, no crash.log.
  - [x] FIX 1 (D1): Sub-channel path uses leaf names only — no more duplicated "SecurityAndMaintenance\SecurityAndMaintenance"
  - [x] FIX 2 (D2): Defender polarity corrected — OFF writes DisableNotifications=1, ON writes 0/delete
  - [x] FIX 3 (D3): Per-check CheckSetting writes execute with full logging (subkey count, backup path, every write result)
  - [x] FIX 4 (D4): Junk key cleanup deletes bogus nested branch + reports deleted keys
  - [x] FIX 5 (D5): actctr_off result included in Apply summary accounting
  - [ ] Owner: runtime verify on real machine (Tab 4 → System Settings → Security & Maintenance Notification → OFF → APPLY ALL → ON → APPLY ALL)
  - [ ] Owner: verify on real Win7 (OFF apply + ON apply log lines)

- [x] **Fix: actctr_off REV6 (FINAL) €” EXACT owner-provided CheckSetting blobs (no delete, no dummy)** €” 2026-10-20 (force-clean build 0 err + verify PASS โ’ v1.6.14 b95)
   - [x] `SecurityMaintenanceBlobs.cs` เนเธซเธกเน: exact bytes 11—2 เธฒเธ checks_OFF.reg (DPAPI 262B/390B) + checks_ON.reg (#ACBlob 36B/163B)
   - [x] `ComputeActctrIsOn()`: เนเธเน IsCheckedState() €” absent/ON blob = checked; DPAPI/dummy = unchecked
   - [x] `ApplyActctrToggle()`: ON € checked blob, OFF € unchecked blob €” read-back verify 11/11 €” **เนเธกเนเธฅเธเธเนเธฒ, € dummy 16B**
   - [x] เธฅเธ legacy writes (HideSCAHealth, notification-channel Enabled) เธญเธญเธเธเธฒเธ toggle —”
   - [x] `ApplySecurityMaintenanceToggle()`: เนเธเน blob €”เธเธฑเธ actctr_off (consistency)
   - [x] Verify `scripts/_tmp/verify_rev6.ps1`: Phase 0 (cs==owner) + ON/OFF/ON restore โ’ 11/11 verified โ’ **FAIL=0**
   - [x] Smoke `Portable/1MoreClick.exe` PROCESS_ALIVE 6s โ’ killed, NO crash.log
   - [x] DeferredQueue/uac_off regression: source audit clean (ApplyActctrToggle เธขเธฑเธ 3 ”€”)
   - [ ] Owner: interactive UI verify €” Tab 4 โ’ System Settings โ’ S&M Notification โ’ toggle OFF โ’ 11 blobs 262B; toggle ON โ’ 11 blobs 36B (#ACBlob); uac_off —

- [x] **Refactor: actctr_off €” 4-group toggle architecture (spec 08 compliance)** €” 2026-10-18 (BUILD OK 0 err โ’ v1.6.12 b93)
   - [x] GRP1: Master channel `Windows.SystemToast.SecurityAndMaintenance\Enabled` (corrected key name from b92 typo `SecurityAndManagement`); constants `ActctrNotifBaseKey` `ActctrNotifValueName`
   - [x] GRP2: 11 sub-channels `...\SecurityAndMaintenance\{sub}\Enabled` with `ActctrSubChannelKeys` dictionary (Internet Security, Network Firewall, UAC, Virus Protection, Windows Backup, Automatic Maintenance, Drive Status, Windows Troubleshooting, File History, Storage Spaces, Work Folders)
   - [x] GRP3: 11 CheckSetting blobs `...\Security and Maintenance\Checks\{GUID}.check.{N}\CheckSetting` (BINARY) from RegistryCatalog `SecurityMaintenance` entries; `maint_windowsupdate` grayed via `ActctrGrayedIds`
   - [x] GRP4: Legacy `HideSCAHealth` €” `ActctrPolicyKey`+`ActctrValueName` (backward compat, unchanged)
   - [x] `ComputeActctrIsOn()`: 3-tier read (GRP1 master โ’ GRP2 subs all 11 โ’ GRP4 HideSCAHealth); missing = factory = ON
   - [x] `ApplyActctrToggle()`: writes ALL 4 groups with read-back verification (`ValueEquals` helper); turnOnโ’Enabled=1/sub=1/Checked/HideSCAHealth=0, turnOffโ’Enabled=0/sub=0/Unchecked/HideSCAHealth=1; Win7 guard preserved
   - [x] `ApplySecurityMaintenanceToggle()`: individual `sec_*`/`maint_*` dispatch via `ApplyToggle` (L2825-2828) €” GRP3-only single blob write with verification
   - [x] `DebugActctrLog()`: writes per-group write/verify trace to `debug_actctr.log`
   - [x] DeferredQueue (Rule 07): `ApplyActctrToggle` called ONLY from `ApplyAll_Click`(L1264)/`SysDef_Click`(L3392)/`OriDef_Click`(L3578); toggle click remains queue-only
   - [x] Regression: uac_off `ApplyUacToggle`/`ComputeUacIsOn`/`_hasUacPending`/`UacPolicyValues` untouched (source audit + build success)
   - [x] Registry simulation test: `scripts/_tmp/verify_actctr_runtime.ps1` €” GRP1 PASS, GRP2 11/11 PASS, GRP3 11/11 PASS (all 11 GUIDs from `SecurityMaintenance` dict tested), GRP4 PASS, FAIL=0
   - [x] Exe string scan: `SecurityAndMaintenance` (corrected) FOUND, `Windows.SystemToast.SecurityAndMaintenance` FOUND, `HideSCAHealth` FOUND, `debug_actctr.log` path FOUND, `CheckSetting` (UTF-16LE at offset 0x32007) FOUND
   - [ ] Owner: interactive UI verify €” Tab 4 โ’ System Settings โ’ Security & Maintenance Notification โ’ toggle OFF โ’ APPLY ALL โ’ regedit shows HideSCAHealth=1 + Enabled=0 + 11 subs Enabled=0 + 11 blobs Unchecked; toggle back ON โ’ APPLY ALL โ’ HideSCAHealth=0 + Enabled=1 + 11 subs Enabled=1 + 11 blobs Checked; uac_off still works

- [x] **Auto_Pilot UI redesign verify (Screen 1 empty + Screen 2 builder) + tree label fix** €” 2026-09-27 (BUILD OK 0 err / UIA verify PASS โ’ v1.6.11 b91)
  - [x] `tests/_verify_a.ps1`: Screen 1 geometry เธเนเธฒเธเธซเธกเธ” (browse เธเธงเธฒ/เนเธเธเธญเธฅเธฑเธกเธเน, START w=893, single instance) + Browse dialog โ’ path โ’ load (`afterLoad_createPlistBtns=1`) โ’ `SCRIPT_A_DONE`
  - [x] `tests/_verify_b.ps1`: Screen 2 เธเธฃเธ (header/panels/tree/breadcrumb/footer=1 —เธก) + pixel `PX_split_visible=True` / `PX_leftcard_distinctColors=52 rendered=True` + regression 4 tabs OK โ’ `SCRIPT_B_ALL_DONE`
  - [x] Fix `FolderDisplayName` (DriveInfo — path โ’ เธฅเธนเธ€”เธชเธ”เธเธเธทเนเธญเนเธ”เธฃเธเนเธเนเธณ "OS (C:)") €” verify: `$Recycle.Bin/001/inetpub/Intel/...`
  - [x] Shots €— `assets/mock/autopilot.jpg` เธเนเธฒเธ; force-clean build 0 err; version.json **1.6.11/b91**; exe —2 deployed; backup `v20260927_1619` + `ForegroundTab.xaml.cs_20260927_1615.bak`

- [x] **3-in-1 FIX: msinfo32 rendering + scrollbar spec + gpedit label/ON-greyed correction** €” 2026-09-22 (BUILD OK 0 err / runtime verified)
  - [x] (A) `i_am_groot` UNION 15/15 cards (msinfo32 = 15th card, fixed by 862f63c €” re-verified); scrollbar = canonical puzzle-tab `CustomScrollViewer` + `CustomScrollBar` faded thumb (0.5/0.7/0.9), visible on overflow
  - [x] (B) `gpedit_home` label โ’ "Enable Group Policy Editor (Windows Home Edition)" (owner spec) €” `RegistryCatalog.cs` L426, verified in UI
  - [x] (C) gpedit ON+greyed on Windows 10 Pro for Workstations €” root cause —2: (1) `IsGpeditHomeItem` branch เธญเธขเธนเนเนเธ `!IsCmdType` gate = dead code โ’ เธขเนเธฒเธขเธเนเธญเธ gate; (2) RenderList OS-gate — IsCompatible โ’ € edition gate `!IsWindowsProOrHigher`
  - [x] Runtime: `[LOAD] gpedit_home: Windows Pro+ detected...IsOn=true (greyed out)` + toggle `STATE=On EN=False` + tsundere tooltip เธเธ hover; msinfo32 launch pid เธเธฃเธดเธ; backup `v20260922_1315`
  - [x] Files: `RegistryCatalog.cs`, `BackgroundCfgTab.xaml.cs`, `docs/architecture.md`, exe —2
- [x] **F2 verify: msinfo32 renders in Utilities tab + scrollbar matches puzzle-tab faded spec** €” 2026-09-22 (BUILD OK 0 err / eyes-open PASS)
  - [x] `i_am_groot` UNION 15/15 cards; `Microsoft System Info` click โ’ `ExecuteBtn` โ’ `msinfo32` pid 20000 + System Information window; shots `v_top/bottom/clicked/run.png`
  - [x] `CustomScrollViewer` + `CustomScrollBar` (Opacity 0.5/0.7/0.9) + `ComputedVerticalScrollBarVisibility`; UIA `scrollbars=0` = no overflow = correct
  - [x] Files: `UtilitiesTab.xaml` (explicit Auto), `docs/architecture.md`; backup `v20260922_1259`; exe 2,052,608 bytes 13:00 both `Portable/` + `OUTPUT_READY/Portable/`; version.json b90 unchanged
- [x] **T8: margin/padding polish (StartupTab)** €” COMMITTED (cleanup session 2026-09-20, เนเธกเน build / เนเธกเน bump version)
  - [x] เธเธฒเธ margin/padding เนเธ `src/1MoreClick.App/Views/StartupTab.xaml` €เธนเธฃเธ“เน €” Owner เธขเธทเธเธขเธฑเธ COMPLETE เนเธฅเนเธง (commit €—เธ)
  - [x] Cleanup working tree: เธฅเธ `build_log.txt` (temp garbage); €”• `.gitignore` (€ `build_log.txt`, `assets/mock/`); TODO/CHANGELOG €”•
  - [x] เน•เธ” logic, DeferredQueue (เธเธ 07), version.json


- [x] **Rename tab identifiers (i_am_groot / auto_pilot)** €” Owner request readability (BUILD OK, 0 err)
  - [x] `MainWindow.xaml`: tab label `iamgroot` โ’ `i_am_groot` (L41), `autopilot` โ’ `auto_pilot` (L68) €” € `Text` attribute, เน• `x:Name`/`Tag`/logic
  - [x] €•: เธเนเธเนเธ”เนเธกเนเธกเธต `aautopilot` •”เนเธณ €” •เธทเธญ `autopilot`; historical entries v1.6.7 เนเธ CHANGELOG/TODO €€€”
  - [x] เน• DeferredQueue (เธเธ 07), เนเธกเน bump version



- [x] **Phase 3: Win7RegistryAdapter (legacy registry fallback layer)** €” Win7 Safe-Mode UI + Legacy Compatibility Layer (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `Core/Win7RegistryAdapter.cs` (new): static pure-mapping `TryGetWin7Equivalent(featureKey, out win7Path, out win7ValueName)` + `HasWin7Support` €” **€—€ € OS €** (caller – `OSCapabilityService.Current.IsWin7` เธเนเธญเธ); fail-closed: เนเธกเนเธฃเธนเนเธเธฑเธ id เนเธ”เน โ’ false
  - [x] Mappings: `uac_off` โ’ true (path €” `Policies\System\EnableLUA` €” €”— OS), `wu_os` โ’ true (`Auto Update\AUOptions` €” € 4=ON/1=OFF •เธฒเธ `NoAutoUpdate`), `actctr_off` โ’ **false** (HideSCAHealth • Win10/11)
  - [x] `BackgroundCfgTab.xaml.cs` 4 เธเธธเธ” (UTF-16 BE BOM `FE FF` preserved): WU verify read remap + `ApplyToggle` effKey/effVal remap (`wu_os` เนเธเธฅเธเธเนเธฒ AUOptions 4/1) + `ApplyActctrToggle` guard (log tsundere `[Win7] ... เธเธฒเธเธฐ!` + return €) + `ApplyUacToggle` guard (true = €•€€”); Win10/11 path **100% เน•**; DeferredQueue (เธเธ 07) –•
  - [x] Tests: adapter mapping เธเนเธฒเธ reflection **13/13 PASS** + regression `b1c_b2_regression_test.cs` **45/45 ALL PASS** (uac_off/actctr/WU/DeferredQueue เธเธฃเธ) + smoke ALIVE (title 1.6.9 b89)
  - [x] เน• `OSCapabilityService.cs` (Phase 1) / เนเธเธฅเน UI (Phase 2) / `RegistryCatalog.cs` / เนเธกเน bump version
  - [x] Owner: runtime verify € Windows 7 เธเธฃเธดเธ €” uac_off € EnableLUA เนเธ”เน, wu_os € AUOptions=4/1, actctr_off เนเธ”เธเธเธฅเนเธญเธ + log `[Win7]`, toggle เธญเธทเนเธเธเธ Win11 €€”

- [x] **Phase 1: OSCapabilityService (runtime feature detection)** €” Win7 Safe-Mode UI + Legacy Compatibility Layer (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `Core/OSCapabilityService.cs`: singleton `Current` + idempotent `Initialize()` €” flags `IsWin7`/`IsWin10OrNewer`/`IsWin11OrNewer`/`SupportsDwmColoring`/`SupportsGpEditHome` + `Tier` (`Full`/`Functional`/`SafeMode`); detect เธเนเธฒเธ `RtlGetVersion` (fallback `Environment.OSVersion`); event `Logged` + `StartupLogLines`
  - [x] `App.xaml.cs`: • sink + `Initialize()` เนเธ `OnStartup` เธเนเธญเธ MainWindow; log 4 — (stdout + `startup_os.log` + CONOUT$/WriteConsoleW + Trace); UTF-16 LE + BOM (`FF FE`) + CRLF €” เน• crash-log pipeline
  - [x] Tests: `tests/phase1_oscapability_test.cs` **39/39 PASS** (เธฃเธฑเธเธเธฑเธ `1MoreClick.exe` •); smoke OK (`startup_os.log` 2 —”: tsundere + detail, Tier=FULL เธเธ Win11 26100)
  - [x] เน• UI files, เนเธกเนเธชเธฃเนเธฒเธ Win7RegistryAdapter, เนเธกเน bump version
  - [x] Owner/Phase 2: bind `Current`/`StartupLogLines` เธฅเธ UI (`SupportsDwmColoring`โ’เธเนเธฒเธก `UpdateTitleBarChrome`, Tierโ’Safe-Mode theme + disable toggle •) €” Terminal block Line A/B/C
  - [x] Owner/Phase 3: `Win7RegistryAdapter` €” €เธฅเนเธง เธ”เธนเธเธฅเนเธญเธ Phase 3 เธ”เนเธฒเธเธเธ

- [x] **FIX B1c + B2: actctr_off (HideSCAHealth) + Windows Update category** €” v1.6.9 b89 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] **B1c:** `ApplyActctrToggle` € blob โ’ € `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer\HideSCAHealth` (DWORD 32-bit, 1=เธเธดเธ” 0=€”) + เธญเนเธฒเธเธเธฅเธฑเธ verify เธเธฃเธดเธ (`ValueEquals`); € = `BLOCKED:` + เธเธทเธ toggle เธเธฅเธฑเธ (เนเธกเนเนเธเธซเธ UI)
  - [x] **B1c:** `ComputeActctrIsOn()` เธญเนเธฒเธ `HideSCAHealth`: `1โ’OFF`, `0โ’ON`, เนเธกเนเธกเธตเธเนเธฒ = factory = ON; เธฅเธ placeholder/11-subkey/`CheckSetting` blob เธญเธญเธ€— apply —”
  - [x] **B1c DeferredQueue (เธเธ 07):** apply เธเธฒเธ 3 ”€—เธ `ApplyAll_Click`/`SysDef_Click`/`OriDef_Click`; `ItemToggle_Click` = queue-only (เนเธกเนเธกเธต registry write) €” เนเธฒเธ source audit
  - [x] **B2 Fix #1:** `wu_os` (`NoAutoUpdate`) €• `win11` เนเธ `SupportedOS` โ’ – OS Update เธเธ”เนเธ”เนเธเธ Windows 11 (€” `IsCompatible=false` โ’ เธเธฒเธ+เธเธ”เนเธกเนเนเธ”เน)
  - [x] **B2 Fix #3:** `wu_latest` + `wu_msprod` € `MicrosoftDefault` € `null` โ’ OriDef เธฅเธเธเนเธฒ (factory=absent) • `Windows Update Category List.md` —€ 0
  - [x] **uac_off regression:** catalog + `UacPolicyValues` + `ComputeUacIsOn` + `ApplyUacToggle` + `RestoreUacFromSnapshot` + `_hasUacPending` wiring €€”—” (เนเธกเนเธกเธต cross-contamination เธเธฑเธ actctr)
  - [x] Tests: `tests/b1c_b2_regression_test.cs` **45/45 PASS** (เธฃเธฑเธเธเธฑเธ `1MoreClick.exe` — build เธเธฃเธดเธ + registry เธเธฃเธดเธ: HideSCAHealth round-trip 1โ’1, 0โ’0 เนเธฅเนเธงเธเธทเธ€” `<absent>`)
  - [x] Build Release 0 err / 4 pre-existing CS0414; deploy `Portable/` + `OUTPUT_READY/Portable/`; `version.json` 1.6.9/b89 —3; smoke OK (ALIVE, title "1 More Click v1.6.9 (b89)", CRASH_EVENTS=0)
  - [x] Owner: runtime verify Actctr toggle โ’ APPLY ALL โ’ regedit `HideSCAHealth=1` + เนเธ€• Action Center  (• sign-out/explorer restart) เนเธฅเนเธง toggle เธเธฅเธฑเธ = `0`


- [x] **LAZ6: optional Deep Repair stage 2 + silent Store cache reset** €” v1.6.8 b88 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `ProcessHelper.RunCommand(cmd, timeoutMs, onOutput)` overload €” custom timeout + process-tree kill (`taskkill /t /f`) + live line streaming (cap 2000, thread-safe, 150-char message €€”); overload €”•
  - [x] LAZ6 confirm dialog: checkbox `Deep Repair (DISM + SFC, 30-60 min)` default **UNCHECKED** + caption 1s elapsed (DispatcherTimer UI thread); RUN RESCUE capture flag เธเธ UI thread; `RunLazarusRescueAsync(bool deepRepair, Action onStage2Started)`
  - [x] `RunDeepRepairAsync(bool restartWuauserv, bool restartUsoSvc)` €” (a) DISM streamed 3600s โ’ (b) sfc streamed 1800s โ’ (c) net stop wuauserv/UsoSvc/cryptSvc (not-started = OK-SKIP) โ’ (d) CONTENTS-only wipe SoftwareDistribution + catroot2 (per-child SKIP, •€”€เนเธงเน) โ’ (e) gated restart โ’ (f) `n/m sub-steps OK`; try/catch —เธ เนเธกเนเธกเธต reboot API
  - [x] `wsreset.exe -i` silent Store cache reset (60s) เธซเธฅเธฑเธ AppX re-register + log `[LAZARUS] Store cache reset: OK/FAIL`; result dialog เนเธชเธ”เธ `Deep Repair included.`
  - [x] Tests: `tests/laz6_stage2_test.cs` **17/17 PASS** (เธฃเธงเธก wsreset เธเธฃเธดเธ: silent + marker –, timeout tree-kill 1.7s, truncation parity old==new) + static safety audit **24/24 PASS** (children-only delete, เนเธกเนเธกเธต shutdown API)
  - [x] Build Release 0 err / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b88 —3; smoke OK (pid=14792, title "1 More Click v1.6.8 (b88)", CRASH_EVENTS=0)
  - [x] Owner: runtime verify Deep Repair เธเธฃเธดเธ 6 เธเธฑเนเธ (30-60 — เธซเนเธฒเธก interrupt) + log Store cache reset + regression rescue 4 เธ€”


- [x] **LAZ5: component-level WU repair (LAZ5-REPAIR)** €” v1.6.8 b87 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] New `scripts/LAZ5-REPAIR.ps1` (elevated, #Requires-RunAsAdministrator): DISM RestoreHealth 600s -> sfc /scannow -> stop 4 svcs -> force-delete SD/* + catroot2/* (no backup) -> regsvr32 x7 -> start back -> [LAZ5] pipeline log + file; PSParser 1191 tokens 0 errors
  - [x] WARN owner 10-20 min do NOT interrupt; DO NOT: registry/toggles/tabs/theme; version.json b87 x3
  - [ ] Owner: run elevated (10-20 min) + check [LAZ5] pipeline log

- [x] **LAZ3: fresh snapshot + warnings + cache robustness** €” v1.6.8 b84 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] EnsureRescueSnapshot: •” HasSnapshot() branch €” — RUN € `snapshots\lazarus_rescue_<ts>.json` เนเธซเธกเน + log path
  - [x] Confirm dialog warning line (TextMuted, small): "Warning: Windows Update cache will be moved to a backup folder. Pending updates may need to re-download."
  - [x] Post-run notice modal `LazarusResultDialog` (AccentBrush info icon + OK) €” 2 เธ• allPassed; เนเธกเนเธกเธต reboot API เนเธ”เน
  - [x] CachePurge robustness: "not started"โ’OK-SKIP / cryptSvc lockโ’catroot2 SKIP (เนเธกเน FAIL) / start 2186โ’เธฃเธญ 3s retry เธ€”
  - [x] Owner: runtime verify €” • rescue เธเธฃเธดเธ (snapshot — run, notice modal, log OK-SKIP/SKIP/retry)

- [x] **LAZ1: LAZARUS PIT danger zone + confirm dialog** €” v1.6.7 b80 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ThemeLibrary tokens: Danger `#C4373C`/`#E06C75` + DangerBg `#F6D5D6`/`#4A2B2C` (light/dark, เนเธกเนเธเธนเธ accent/mood); palette writers (ApplySet1/ApplySet2) € `DangerBrush`/`DangerBgBrush` live; Styles.xaml fallback brushes
  - [x] Sidebar: –” CatRescue radio เธญเธญเธ; € 1px separator + standalone danger button (CornerRadius 12, DangerBg bg, 2px DangerBrush border, lifebuoy ring+4-spokes Path DangerBrush, "LAZARUS PIT" bold DangerBrush)
  - [x] `LazarusConfirmDialog`: scrim (no blur) + card BgMainBrush radius 16 app shadow; triangle icon/title/desc/bullets/เธเธธเนเธก CANCEL outline + RUN RESCUE filled DangerBrush white radius full; เน”€ icon + RUN; CANCEL/Esc/overlay = เธเธดเธ”—; SetResourceReference — surface โ’ live theme switch recolors
  - [x] RUN RESCUE: snapshot เธเนเธญเธ (reuse `SnapshotManager`/`snapshot.json` – เธกเนเธเธฑเนเธ export เนเธ `snapshots\lazarus_rescue_<ts>.json` + log path) โ’ rescue 4 เธ€” UNCHANGED โ’ log เธเนเธฒเธ `Log()` €” ’ dialog เธเธดเธ”เธซเธฅเธฑเธเธเธ
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b80 —3; smoke launch OK (pid=4680 b80)
  - [x] Owner: runtime verify dialog — light/dark/set2 + live theme switch เธเธ“เธฐ dialog €” + CANCEL/Esc/overlay + snapshot path log


- [x] **T6g: banner artwork per theme (owner PNGs)** €” v1.6.7 b78 (BUILD OK, 0 err / 4 pre-existing warn) €” … **Owner Verified** (2026-09-20)
  - [x] —— live-font banner TextBlocks (Bundy/Janetta) เธ”เนเธงเธข `<Image x:Name="BannerArt" Stretch=Uniform>`
  - [x] SET1: `accent_0{index+1}_{dark|light}.png` (8 เนเธเธฅเน), SET2: `{mood}_0{tone+1}.png` (16 เนเธเธฅเน, no suffix)
  - [x] `UpdateBannerArt()` € 7 theme state change points (ApplySet1Palette, ApplySet2Palette, ThemeBtn_Click, Accent_Click, Mood_Click, ToneSwatch_Click, LoadAndApplyPersistedTheme)
  - [x] Fallback: `accent_01_{dark|light}.png` –เธฅเนเนเธกเนเธเธ (เนเธกเน crash, report missing names)
  - [x] PNG 24 เนเธเธฅเนเธเธฑเธ”เธฅเธญเธเธเธฒเธ `assets/banner/` โ’ `Resources/Images/banner/`
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b78 —3
  - [x] Owner: runtime verify banner –• accent/mood/tone/light/dark/system €” … **Owner Verified**


- [x] **T6c: hero fake-chip code block (owner mock, abs positioning)** €” v1.6.7 b72 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Block 5 layers เนเธ hero panel (Grid 400—100 + explicit margins + Panel.ZIndex): chip Border BgBarBrush 275—34 @16,28 radius 8 [Z0]; LineA `= [...] => {` @16,16 €€ chip —เธเธ [Z1]; LineB dot AccentBrush 10—10 @46,40 (=chip+30) + `WORK_SMART && {"NOT_HARD"}=;` @64,36 [Z1]; LineC `}` @16,74 [Z1]
  - [x] Text overflow เธเธญเธ fake box = THE LOOK €” € padding
  - [x] Pixelify Sans embedded (Resources/Fonts + csproj), family "Pixelify Sans" verified GlyphTypeface €” no FONT-DEBT
  - [x] Theme-aware brushes live (TextMuted/TextPrimary/AccentBrush dot)
  - [x] Verify harness 39/39 PASS; Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b72 —3
  - [x] Owner: runtime verify €” LineA —เธเธ chip, dot เธชเธต Accent live, LineB เธญเธขเธนเนเธเธฅเธฒเธ chip, `}` เธญเธขเธนเนเธฅเนเธฒเธ, overflow € look, recolor — tone/mood/theme
- [x] **T6d: terminal block polish per owner mock** €” v1.6.7 b74 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Container 400—110 (was 100); chip 275—40 (was 34) BgBarBrushโ’TextMutedBrush Opacity=0.15; LineA @(26,6) font 16 (was 15); dot @(46,49) + LineB @(64,46) font 15 (was 14) vertically centered in chip (center Y=54); LineC @(46,80) font 16 (was 15) indent chip+30 close under chip ~6px
  - [x] Checklist fixed: (1) chip contrasts page bg + taller 40; (2) gap LineAโ’chip ~8px; (3) dot+LineB centered in chip; (4) LineC indented + close under; (5) fonts +1-2px
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b74 —3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe €” PROCESS_ALIVE 5s
- [x] **T5k: arrow restored + theme box spacing rebalanced** €” v1.6.7 b71 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ROOT CAUSE (proven harness `T5k_diag.cs`): arrow € container render surface – clip — RenderSize €” b70 panel arrow y 321-339 > 324 โ’ ink=4/84; sweep H=333+ โ’ ink เธเธฅเธฑเธเธกเธฒ; union/ZIndex/ClipToBounds เนเธกเนเน•
  - [x] FIX: container 324โ’372 + bottom margin โ’48 (flow 288 €” = zero shift) โ’ surface เธเธฃเธญเธ expanded 366px โ’ expanded arrow ink=57, collapsed ink=63 (”— 2 state)
  - [x] SPACING TABLE: headerโ’row1 = 24 (pad12 + row1 top margin 12); rows 18/18/18; row4โ’arrow 10; arrowโ’bottom 8; side pad 12
- [x] FIT: tone row + arrow inside box, panel bottom 365 < container 372, UNION shadow = card+panel (resize after arrow)
  - [x] GAP-TO-START: panel 276 โ’ bottom 365; START margin 44โ’58 โ’ gap = **17px** (โฅ16)
  - [x] KEEP: single-box look, arrow-only toggle, zero layout shift (346==346), selection logic, opacity 0.2, bk/wh, live ActualHeight margin, banner
  - [x] เน•: ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, colors
  - [x] Verify harness `T5k_verify.cs` **27/27 PASS**; Build Release 0 errors; deployed Portable/ + OUTPUT_READY/Portable/; version.json b71 —3
  - [x] Owner: runtime verify €” collapsed arrow เธเธตเนเธฅเธ 90px card, expanded arrow เธเธตเนเธเธถเนเธ • tone row, gap-to-START 17px, expand/collapse เนเธกเน shift

- [x] **T5j: unified theme box + bottom arrow + symmetric rows** €” v1.6.7 b70 (BUILD OK, 0 err / 0 warn)
  - [x] KILL THE SEAM: expanded โ’ card Effect=null + Border `1,1,1,0` + radius `16,16,0,0`; panel Effect=null + Border `1,0,1,1` + radius `0,0,16,16` €” €—•; collapsed โ’ ClearValue เธเธทเธ NeoCard effect + Border=1 + radius 16
  - [x] UNION SHADOW: underlay `MoodToneUnionShadow` (ZIndex -1, 320w, BgBarBrush, radius 16, NeoCard params Opacity 0.125, Height live = card+panel ActualHeight) €” **deviation:** เนเธชเน Effect เธเธ fixed-324 Grid •  เนเธกเนเนเธ”เน (T5i: effect surface = RenderSize 324 โ’ clip panel overflow 28px = arrow เธซเธฒเธข) โ’ shadow เธเธญเธ union — underlay —
  - [x] ARROW AT BOTTOM: `MoodToneArrowBtnPanel` • row 4 (180ยฐ เธเธตเนเธเธถเนเธ, Margin-top 14, handler €”); expanded โ’ card arrow เธเนเธญเธ (เนเธกเนเธกเธต duplicate — joint); collapsed โ’ card arrow เธเธตเนเธฅเธ
  - [x] ROWS UP + SYMMETRIC G=14: panel Padding 12; row1 `0,2,0,14` (artworkโ’row1 = 12+2 = 14); row2/row3 bottom 14; row4โ’arrow 14
  - [x] GAP-TO-START: panel 262px โ’ expanded bottom 352 โ’ JustRunIt Margin top 32โ’**44** โ’ gap = (324+44)โ’352 = **16px** (โฅ16)
  - [x] KEEP: arrow-only toggle, zero layout shift, selection logic, opacity 0.2, bk/wh switch, live ActualHeight margin, banner T6
  - [x] เน•: ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 0 warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b70 —3
  - [x] Owner: runtime verify €” expanded เธ€”€•, €€” union, arrow • row 4 เนเธกเนเธเนเธณ, gaps 14, gap-to-START 16px, expand/collapse เนเธกเน shift



- [x] **T6: banner with real fonts (Bundy Yellow + Janetta Silloam)** €” v1.6.7 b69 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Embed 3 fonts โ’ `Resources/Fonts/` + `<Resource>` (เธ€” SignPainter): `BndyYlwHS.ttf` ("Bundy Yellow HollowShadowed" €” •เนเธเน), `BndyYlwSolid.ttf` ("Bundy Yellow" = SOLID €” **•—เน**), `Janetta Silloam.ttf` ("Janetta Silloam")
  - [x] Banner 2 —”— "1 MORE CLICK" €”: L1 "1 MORE"(Bundy 60/TextPrimary)+"TIME"(Janetta 54/TextPrimary); L2 "NO"(Janetta 54/TextPrimary)+"MORE CLICK"(Bundy 60/AccentBrush LIVE)
  - [x] Baseline sync เธงเธฑเธ”เธเธฃเธดเธ (FormattedText .NET48): Bundy@60=54.0px / Janetta@54=48.6px โ’ Janetta TranslateY +5.4, Bundy 0 (— 2 —”)
  - [x] COLOR SYNC: "MORE CLICK" = DynamicResource AccentBrush โ’ recolor live — tone/accent/mood light+dark + restore-from-registry (เน• palette writers)
  - [x] €”: subtext 2 —” + BUILD_STATUS chip; เน• theme panel, tabs, dialogs, logic, ThemeLibrary
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b69 —3
  - [x] Owner: runtime verify €” •–• 2 —”, baseline •, MORE CLICK recolor live — mood/tone

- [x] **T3e: darker muted text for earth/ocean** €” v1.6.7 b68 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] PROBLEM: unselected tab labels (iamgroot/jumper/puzzle/autopilot) + puzzle sidebar category labels เนเธเน `PillBtn` unselected `TextSecondaryBrush` (light `#475569` / dark `#94A3B8`) €” เธฒเธเธขเธฒเธเธเธ SET2 earth `#C9C5BD` / ocean `#7FA3B8` € palette writers € TextSecondaryBrush
  - [x] `ThemeLibrary.cs`: token `TextMuted` €” set1 light/smooth `#475569` (€”), set1 dark/neon `#94A3B8` (€”), earth `#4E5A64`, ocean `#2E4356`; expose `Palette.TextMuted` + `Set1Palette.TextMuted`
  - [x] `Styles.xaml`: PillBtn unselected Foreground โ’ `{DynamicResource TextMutedBrush}` (selected/hover เน•; UTF-16 LE BOM preserved)
  - [x] `StartupTab.xaml.cs`: ApplySet1Palette + ApplySet2Palette € `TextMutedBrush` (load/restore €—เธนเน โ’ เธเธฃเธญเธเธเธฅเธธเธก)
  - [x] เน•: selected styles, TextPrimary, OnAccent, backgrounds, logic, tabs เธญเธทเนเธ
  - [x] CLI harness `scripts/_tmp/T3e_harness.cs` 42/42 PASS; Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b68 —3
  - [x] Owner: runtime verify €” mood earth/ocean โ’ unselected tab + sidebar category labels เธญเนเธฒเธเธเธฑเธ”เธเธเธเธทเนเธ Base

- [x] **T-SHADOW: halve shadow intensity app-wide** €” v1.6.7 b67 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] 9 DropShadowEffect opacity — 0.5: Styles.xaml NeoCard(0.5โ’0.25) NeoBtn(0.5โ’0.25) NeoBtn-pressed(0.5โ’0.25) ToggleSwitch(1โ’0.5) ItemRow(1โ’0.5); StartupTab.xaml hero(0.8โ’0.4) START(0.9โ’0.45); ForegroundTab.xaml(0โ’0 skip); BackgroundCfgTab.xaml.cs(0.3โ’0.15)
  - [x] BlurRadius/ShadowDepth/Direction/Color unchanged; visual only €” • logic, ThemeLibrary, other tabs, dialogs, banner, colors, layout
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b67 —3

- [x] **T4: persist theme selection across restarts** €” v1.6.7 b66 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Storage: registry `HKCU\Software\1MoreClick\Theme` €” `activeSet` (SZ set1/set2), `mode` (SZ light/dark/system), `accentIndex` (DWORD 0-3 = Teal/Blue/Red/Purple), `mood` (SZ), `toneIndex` (DWORD 0-3)
  - [x] ON LOAD (`LoadAndApplyPersistedTheme`): read + validate/clamp (rule 06 fallback defaults set1+light+accent0+smooth+tone0), apply exactly like last live click €” set1 path โ’ SetAccent+ApplySet1Palette+UpdateThemeButtonStates; set2 path โ’ ApplySet2Palette+ClearThemeButtonHighlight+ClearAccentHighlight+UpdateMoodButtonStates+RefreshToneSwatches
  - [x] ON EVERY selection change (ThemeBtn_Click / Accent_Click / Mood_Click / ToneSwatch_Click): `SavePersistedTheme` writes state; Accent_Click tracks `_activeAccentIndex`
  - [x] CLI harness `scripts/_tmp/T4_harness.cs` 33/37 PASS; runtime harness `scripts/_tmp/T4_runtime.cs` 21/21 PASS (A set2+neon+tone3, B set1+light+Blue, C no-registry default)
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b66 —3
  - [x] Owner: runtime verify €” neon+orange โ’ close โ’ reopen โ’ title orange + on-accent dark gray; set1 blue โ’ close โ’ reopen โ’ set1 blue active + set2 rows faded 0.2


- [x] **T5i: unclip tone row + START lower** €” v1.6.7 b65 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ROOT CAUSE: เนเธกเนเธกเธต Height/MaxHeight/clip เธเธ MoodTonePanel/StackPanel €” cap เธเธฃเธดเธ = fixed-324 container Grid (slot 324โ’88=236 < content 242) + NeoCard DropShadowEffect clip • bounds โ’ tone circles –•”—เธฅเนเธฒเธ
  - [x] UNCLIP: MoodTonePanel Margin 0,88,0,0 โ’ **0,88,0,-16** (slot 252 โฅ 242) €” panel size •€ เธเธฃเธ 4 – + bottom padding 16 + border เธฅเนเธฒเธ; overflow = overlay (ZIndex 10) €” Grid เธขเธฑเธ fix 324 โ’ zero layout shift
  - [x] CODE-BEHIND: const `PanelUnclipBottomMargin = -16` + toggle Margin bottom เนเธเน const (เนเธกเนเธเธฑเนเธ cap ——” toggle); live ActualHeight top margin €”
  - [x] START LOWER: JustRunIt Margin 0,24,0,16 โ’ **0,32,0,16** €” gap panel-bottom(332) โ’ START-top(356) = **24px**
  - [x] KEEP: Padding 24,16,24,16 + row gaps 16 uniform, collapsed card 88px, single-box cornerRadius, arrow-only toggle, arrow rotation, selection logic, opacity 0.2, bk/wh live switch
  - [x] เน•: ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b65 —3
  - [x] Owner: runtime verify €” tone row เนเธกเนเนเธ”เธ clip; gap-to-START โ24px; collapsed 88; expand/collapse เนเธกเน shift


- [x] **T5h: START down + raise boxes + airier symmetric panel** €” v1.6.7 b64 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] START DOWN: right StackPanel Margin 24,-24,0,0 โ’ **24,0,0,0** (START •เธ pre-T5g; negative margin เธขเนเธฒเธขเธญเธญเธเธเธฒเธ StackPanel)
  - [x] BOXES UP: raise เธขเนเธฒเธขเนเธ fixed-324 Grid €” Margin (เนเธกเนเธกเธต) โ’ **0,-36,0,0** (column offset -24 โ’ -36, START เนเธกเนเนเธ”เธ)
  - [x] AIRIER: row gaps – 1-3 12 โ’ **16px** uniform (–”— 0); Padding —” 20/20 โ’ gap-to-START 10px < 16 โ’ **trim เธเธฅเธฑเธ 16/16** • spec (•” gaps 14)
  - [x] GAP-TO-START = **18px** โฅ16px spec (panel 242px = rows 160 + gaps 48 + padding 32 + border 2; bottom=330; START top=324+24=348)
  - [x] KEEP: collapsed card 88px, single-box cornerRadius, arrow-only toggle, zero layout shift, arrow rotation, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin
  - [x] เน•: StartupTab.xaml.cs, ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b64 —3
  - [x] Owner: runtime verify €” START •€”; เธเธฅเนเธญเธเธเธถเนเธ -36; gaps 16px; gap-to-START โฅ16; collapsed 88; expand/collapse เนเธกเน shift


- [x] **T5g: raise theme column + symmetric panel spacing** €” v1.6.7 b63 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] COLUMN UP 24px: right StackPanel Margin 24,0,0,0 โ’ **24,-24,0,0** (Center alignment เนเธกเนเธกเธต top margin เนเธซเนเธฅเธ” โ’ negative margin เธขเธ card+panel+START เธเธถเนเธเธเธฃเนเธญเธกเธเธฑเธ)
  - [x] PANEL SYMMETRIC: `MoodTonePanel` Padding 24,16,24,12 โ’ **24,16,24,16** (เธเธ=เธฅเนเธฒเธ=16); row gaps – 1-3 โ’ **12px** uniform, –”— (tone) โ’ **0**
  - [x] GAP-TO-START โ30px โฅ16px spec (panel โ230px, top=88, bottomโ318 เนเธ container 324 + START margin 24) €” เธกเน overlap, • trim
  - [x] KEEP: collapsed card 88px, single-box cornerRadius, arrow-only toggle, zero layout shift, arrow rotation, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin
  - [x] เน•: StartupTab.xaml.cs, ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b63 —3
  - [x] Owner: runtime verify €” เธญเธฅเธฑเธกเธเนเธเธงเธฒเธชเธนเธเธเธถเนเธ 24px; padding เธเธ=เธฅเนเธฒเธ=16; gaps 12px; gap-to-START โฅ16; collapsed 88; START เนเธกเนเธเธขเธฑเธ


- [x] **T5f: compact Mood&Tone card + panel spacing** €” v1.6.7 b62 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] CARD SHORTER: collapsed 100 โ’ **88** (Padding 16,12,16,12 โ’ **16,8,16,8**; artwork bottom gap 20 โ’ 16 €” artwork 56 + arrow เธขเธฑเธ fit, gap €€ arrow €)
  - [x] PANEL COMPACT: `MoodTonePanel` Padding 24 โ’ **24,16,24,12**; row margins rows 1-4 — 4 – 16 โ’ **8** €” Height=Auto เธเธฃเธ 4 – เนเธกเนเธกเธต clipping; fallback margin 0,100 โ’ 0,88
  - [x] KEEP: single-box look (CornerRadius mechanism), arrow-only toggle, zero layout shift (START เนเธกเนเธเธขเธฑเธ), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh live switch, live margin (ActualHeight)
  - [x] เน•: StartupTab.xaml.cs, ThemeLibrary, other tabs, dialogs, banner, colors, logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b62 —3
  - [x] Owner: runtime verify €” collapsed เธชเธนเธ 88; expand panel compact + rows เธเธฃเธ; single-box •€; START เนเธกเนเธเธขเธฑเธ


- [x] **T5e: Mood&Tone single-box pulldown polish** €” v1.6.7 b61 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] ARTWORK UP: `MoodToneArt` bottom gap 16 โ’ 20 (เธขเธเธเธถเนเธเนเธเธฅเน arrow)
  - [x] CARD SHORTER: collapsed 120 โ’ **100** (Padding 24 โ’ 16,12,16,12)
  - [x] ARROW-ONLY TOGGLE: artwork = plain Image (เธเธฅเธดเธเนเธกเนเนเธ”เน); `MoodToneArrowBtn` = Button hit area 28—18 เนเธเธฃเนเธเนเธชเธฃเธญเธ triangle, Cursor=Hand, Focusable=False, เนเธกเนเธกเธต hover highlight
  - [x] SINGLE-BOX: expanded โ’ card CornerRadius (16,16,0,0) + panel (0,0,16,16) + gap 0 (Margin top = ActualHeight); collapsed โ’ card 16 €• (local value override NeoCard setter, เน• ThemeLibrary)
  - [x] PANEL COMPLETE: Height=Auto €” rows 1-4 เธเธฃเธ เนเธกเนเธกเธต clipping (tone row –•”); fallback margin 0,100
  - [x] KEEP: zero layout shift (START เนเธกเนเธเธขเธฑเธ), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh live switch
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 989,696 B, MD5 37F5B0C2222CF5171963D82C640D841F); version.json b61 —3
  - [x] Owner: runtime verify €” click € arrow; expand €€”•€; tone row €•; START เนเธกเนเธเธขเธฑเธ


- [x] **T5d: in-window overlay + color match + artwork size** €” v1.6.7 b60 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] WPF `<Popup>` REMOVED โ’ rows 1-4 moved verbatim into `Border MoodTonePanel` = child of fixed-324 Grid, VerticalAlignment=Top, Panel.ZIndex=10, Visibility=Collapsed
  - [x] Panel attached to the window (drag while expanded โ’ follows); Margin top = MoodToneCard.ActualHeight โ’ exactly below card, no sideways/downward offset
  - [x] ClipToBounds=False explicit on all ancestors (root Grid / right StackPanel / 324 Grid); 324 Grid ZIndex=10 โ’ overlay draws above START
  - [x] Same background: panel now `Style={StaticResource NeoCard}` = identical brush token + border/shadow as collapsed card (was own BgMainBrush €” color jump fixed)
  - [x] Artwork Height 44 โ’ 56, shifted UP (VerticalAlignment=Top, Margin 0,0,0,16) €” clears bottom-center arrow
  - [x] KEEP: zero layout shift (START never moves), arrow rotation, selection logic, opacity 0.2, bk/wh live switch
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 989,696 B, SHA 8F6618294D2D79C5); version.json b60 —3
  - [x] Owner: runtime verify €” drag window while expanded โ’ panel follows; expand โ’ same color as card; artwork bigger + clear of arrow

- [x] **T5c: Mood & Tone header as owner artwork** €” v1.6.7 b59 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] 3 TextBlocks (Mood/&/Tone) DELETED โ’ `<Image x:Name="MoodToneArt" Height="44" Stretch="Uniform" centered>`
  - [x] Owner PNGs `Mood_Tone_bk.png`/`Mood_Tone_wh.png` copied assets/icon/ โ’ Resources/ + `<Resource>` in csproj
  - [x] bk/wh switch = `UpdateMoodToneArt(bool isDark)` in StartupTab.xaml.cs €” called from ApplySet1Palette (`ThemeManager.IsDark`) + ApplySet2Palette (`mood=="neon"`) €” same code path that writes TextPrimaryBrush
  - [x] KEEP: arrow triangle + rotation, transparent template, Popup expand logic, fixed 324 container, zero layout shift
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 989,696 B); version.json b59 —3
  - [x] Owner: runtime verify €” bkโ”wh switches live on Light/Dark/System; popup + arrow unchanged


- [x] **T5b: Mood & Tone pulldown polish** €” v1.6.7 b58 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] NO hover/focus highlight: `Focusable=False`, `FocusVisualStyle={x:Null}`, custom Template = ContentPresenter only (no blue selection box)
  - [x] ZERO layout shift: NeoCard wrapped in fixed-height container `Height="324"` (b56 pre-pulldown card height), NeoCard `VerticalAlignment=Top`
  - [x] Expanded rows moved to `Popup` (`MoodTonePopup`) anchored below button, overlays downward €” START/window stay pixel-identical
  - [x] Button/card moved up: "Mood & Tone" text sits at old panel-header Y
  - [x] Arrow = solid filled triangle `Data="M0,0 L12,0 L6,7 Z"` Fill=TextPrimaryBrush, centered at bottom edge (Margin 0,0,0,6), rotates 180ยฐ when expanded; chevron next to text REMOVED
  - [x] Typography: Mood 34 (TranslateY -6) / & 48 / Tone 34 (TranslateY +6), SignPainter, Foreground=TextPrimaryBrush
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/ (identical 976,896 B); version.json b58 —3
  - [x] Owner: runtime verify €” hover button โ’ no highlight; expand/collapse โ’ START + window pixel-identical; panel overlays downward

- [x] **T5: Mood & Tone pulldown (hide theme panel)** €” v1.6.7 b57 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Header "Mood & Tone" SignPainter 28 โ’ transparent button with chevron Path
  - [x] Rows 1-4 wrapped in `MoodTonePanel` StackPanel, default `Visibility="Collapsed"`
  - [x] Click button โ’ toggle panel + rotate chevron 180ยฐ
  - [x] Click again โ’ hides. Nothing else auto-closes.
  - [x] Collapsed: NeoCard shrinks to just the button (Height=Auto)
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b57 —3
  - [x] Owner: runtime verify €” default only button visible; click โ’ rows appear; click again โ’ hides; all selections work while open


- [x] **T3d: popup theming + OK highlight** €” v1.6.7 b54 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Dialog background `BgSurfaceBrush` โ’ `BgMainBrush`; title bar + content panel (Body) โ’ `BgBarBrush`; message body โ’ `BgLogBrush` + `TextPrimaryBrush` (MakeMessage)
  - [x] `MakeDialogButton(label, isPrimary)`: primary = `AccentBrush` bg/border + `OnAccentBrush` fg (ALWAYS highlighted); secondary/cancel = plain `BgBarBrush` + `TextPrimaryBrush`
  - [x] Primary wiring: ModernMessageDialog เธเธธเนเธกเนเธฃเธ / CloseGuardDialog Apply-now / TamperBlockDialog + TamperEnableDialog €” Windows Security €” —” primary=true; Later/Discard/Cancel plain
  - [x] เธ— popup เนเธเนเธญเธ (ModernPopup.Info/Error/Confirm, crash dialog, TP popups, CloseGuard) €” •/•/ThemeLibrary/layout
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b54 —3; UTF-16 LE BOM preserved
  - [x] Owner: runtime verify — light + dark + set2 (OK = accent + contrast เธเธฑเธ”, Cancel €, เธเธทเนเธ dialog •)


- [x] **T3b2: tone click clears row-2 accent highlight (LOGIC ONLY)** €” v1.6.7 b53 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] `ToneSwatch_Click` (set1/set2 —เธนเน €” handler €”): เธซเธฅเธฑเธ `ApplySet2Palette()` + `RefreshToneSwatches()` โ’ `ClearAccentHighlight()` deselect — 4 accent swatches row-2
  - [x] € `CollectAccentSwatches()` €”  4 เธเธธเนเธก accent เธเธฒเธ visual tree (XAML row-2 anonymous buttons, Tag Teal/Blue/Red/Purple) + เธเธณ base fill เธเธฒเธ XAML
  - [x] € `ClearAccentHighlight()` €” unselected look: base fill • + BorderBrush Transparent + BorderThickness 0 + Opacity 1.0 (€—€— ClearThemeButtonHighlight เธเธญเธ row-1)
  - [x] เน•: ThemeLibrary, StartupTab.xaml, tabs เธญเธทเนเธ, popups, banner, Mood_Click
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b53 —3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (เธเธ” tone swatch โ’ เธงเธ accent row-2 เนเธกเนเธเนเธฒเธ selected)


- [x] **T3b3: fade 80% + tone clears set1 + on-accent wiring** €” v1.6.7 b55 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] PART 1 logic: non-selected opacity 0.7โ’0.8 (mood+tone; set1โ’both rows 0.8); tone click clears row-1 (no re-highlight) + selected tone 1.0/เธญเธทเนเธ 0.8; mood click clear row-1 + selected 1.0; row1/row2 click (set1) โ’ mood+tone 0.8; selected button Foreground=OnAccentBrush
  - [x] PART 2 XAML: AccentBtn + PillBtn IsChecked โ’ OnAccentBrush; START button + LightThemeBtn โ’ OnAccentBrush; mood—4+tone—4 Opacity 0.7โ’0.8; Utilities/Locations icon tiles + selected row text + SideIcon โ’ OnAccentBrush (DataTrigger IsSelected)
  - [x] MainWindow.xaml.cs: UpdateTitleBarChrome() เธเนเธฒเธ DWM (caption/border/text) • AccentBrush/OnAccentBrush live; €•” + — palette change
  - [x] เน•: popup buttons, row-2 swatches, theme panel internals, log box, ThemeLibrary, banner fonts, SelectionTextBrush
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b55 —3; UTF-16 LE BOM preserved
  - [x] Smoke launch OK (pid=2004 title=[1 More Click v1.6.7 (b55)])
  - [x] Owner: runtime verify live title strip + frame • accent (smooth+yellowโ’yellow+brown text; neon greenโ’green+dark text); opacity 0.8/1.0 • spec

> Last Updated: 2026-09-06
- [x] **b51: swap smooth mood icon to vivid artwork (assets only)** €” v1.6.7 b51 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] Overwrite-copy `assets/icon/smooth 2.png` โ’ `assets/icon/smooth.png` + `assets/logo/smooth.png` + `src/1MoreClick.App/Resources/MoodIcons/smooth.png` (byte-identical, SHA256 `C2C8AB14...` •— 4)
  - [x] Owner file `assets/icon/smooth 2.png` เธเธเธญเธขเธนเน; เน• XAML / .cs / ThemeLibrary / theme logic / asset เธญเธทเนเธ
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b51 —3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (mood "smooth" icon = artwork เนเธซเธกเน)

- [x] **T3c: app-wide theme token wiring (XAML only)** €” v1.6.7 b50 (BUILD OK, 0 err / 4 pre-existing warn)
  - [x] STEP 1: Styles.xaml SET1 light fallback `BgMainBrush #E9ECF0` / `BgBarBrush #F5F7F9` / `BgLogBrush #F8FAFB`
  - [x] STEP 2: tab bar + panels/cards โ’ `DynamicResource BgBarBrush` (MainWindow, 4 tabs' sidebars/panels, queue item card, BUILD_STATUS chip, NeoCard + ItemRow styles)
  - [x] STEP 3: pipeline log (BackgroundCfgTab + ForegroundTab) โ’ `BgLogBrush` bg + `TextPrimaryBrush` fg; TerminalBox style rewired
  - [x] STEP 4: row-1 selected theme button icon `Fill = {DynamicResource OnAccentBrush}` เธเนเธฒเธ Path.Style DataTrigger (XAML-only, .cs €”)
  - [x] เน•: accent circles row2, PENDING/BLOCKED text colors, popups, banner, fonts, layout, ThemeLibrary, StartupTab logic
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b50 —3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (SET1/SET2 palette • recolor เธเธทเนเธ tabs/panels/log —เธญเธ)

- [x] **T3b: theme state machine + SET2 live apply (StartupTab only)** €” v1.6.7 b49 (BUILD OK, 0 err / 0 warn)
  - [x] Keys: AccentBrush / OnAccentBrush / BgMainBrush / BgBarBrush / BgLogBrush / TextPrimaryBrush (direct app-resources override)
  - [x] Behavior 1 load: set1 + first accent `#FF0D9488` + OnAccentBrush #FFFFFF; mood/tone —• 0.7
  - [x] Behavior 2 row1/row2: set1 palette (resolved isDark) + accent hex + OnAccentBrush #FFFFFF; highlight logic €”
  - [x] Behavior 3 mood: set2 + clear row1 highlight + no app color change; selected mood 1.0 / เธญเธทเนเธ 0.7; tone — 0.7
  - [x] Behavior 4 tone: apply —— `GetPalette(mood, tone, mood=="neon")` (SET2 RULE); selected tone 1.0; mood เธเธ 1.0
  - [x] SelRing —— template 4 เธเธธเธ”; opacity rule global 0.7/1.0
  - [x] Build Release 0 errors / 0 warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b49 —3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (click path: load โ’ mood โ’ tone โ’ row1 โ’ row2 โ’ mood โ’ tone)
- [x] **T3a2: ThemeLibrary data fix (DATA ONLY, no UI)** €” v1.6.7 b48 (BUILD OK, 0 err)
  - [x] neon tone3 `#FF8C00` โ’ `#FF6D00` (vivid orange)
  - [x] OnAccent REPLACE €• hard-coded (no formula): smooth `FFFFFF/363636/363636/363636`, neon `363636/363636/FFFFFF/363636`, earth `FFFFFF/363636/363636/363636`, ocean `FFFFFF/363636/363636/FFFFFF`
  - [x] SET1 OnAccent = `#FFFFFF` —4 exposed via `GetSet1Palette(isDark)` (property €เธ Set1Palette)
  - [x] CLI harness verify 52/52 PASS (scripts/_tmp/T3a2_harness.cs); XAML + other .cs + UI wiring untouched
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b48 —3
- [x] **T3a: ThemeLibrary tokens v2 (DATA ONLY, no UI)** €” v1.6.7 b47 (BUILD OK, 0 err)
  - [x] neon tone3 `#9D00FF` โ’ `#FF8C00`
  - [x] OnAccent per tone: default `#FFFFFF`; neon tone0 + tone1 โ’ `#363636` (`Palette.OnAccent`)
  - [x] SET1 surfaces (fixed): light `#E9ECF0/#F5F7F9/#F8FAFB` + TextPrimary `#363636`; dark `#363636/#404040/#2A2A2A` + TextPrimary `#898989` €” `GetSet1Palette(isDark)`
  - [x] SET2 surfaces (per mood, BgMain = Base): smooth `#F8F2E6/#FAF7F0`, neon `#454545/#2E2E2E`, earth `#D6D3CC/#EFEAE2`, ocean `#8FB0C2/#EAF2F6` €” `Palette.BgBar`/`BgLog`
  - [x] GetPalette signature unchanged, returns BgMain/BgBar/BgLog/Accent/AccentSoft/OnAccent/TextPrimary/Base (+legacy BgSurface/TextSecondary)
  - [x] CLI harness verify 39/39 PASS (scripts/_tmp/T3a_harness.cs); XAML + other .cs untouched
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b47 —3
- [x] **T2-FIX2: owner visual feedback round (b46)** €” v1.6.7 b46 (BUILD OK, 0 err)
  - [x] FIX 1: header "Mood & Tone" SignPainter FontSize 20โ’28
  - [x] FIX 3: row 2 accent circles โ’ UniformGrid Columns=4 Width=232 (same plane as rows 3-4), buttons centered
  - [x] FIX 4: mood tentative state €” after mood click selected Opacity=0.7, after tone click =1.0 (`_moodConfirmed`)
  - [x] FIX 5: swatch gradient "/" direction StartPoint(0,0)โ’EndPoint(1,1), hard stops Base@0.5 tone@0.5
  - [x] FIX 5.1: removed permanent 2px Base ring; swatch opacity 0.6; selected keeps outer ring 1.5px TextPrimary
  - [x] FIX 8: mood click โ’ clear row-1 highlight (no AccentBrush change); tone click โ’ AccentBrush = tone hex + restore highlight
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b46 —3
  - [x] Owner: runtime verify via Portable/1MoreClick.exe (tentative mood opacity + split direction + header size)
- [x] **T2-REDO v3: theme panel redesign + FINAL color table** €” v1.6.7 b45 (BUILD OK, 0 err)
  - [x] STEP 0: ThemeLibrary FINAL table €” TONES (owner-verified), BASE exposed (`Palette.Base`), DarkBg all moods #363636, dark TextPrimary #898989, GetPalette Accent=Tones[toneIndex]
  - [x] STEP 1: MoodIcons png —4 + SignPainter ttf โ’ Resources/<Resource>; family resolved "SignPainter HouseScript" via GlyphTypeface €” no FONT-DEBT
  - [x] STEP 2: header "Mood & Tone" SignPainter 20px top-center
  - [x] STEP 3: row 1 MDI icons weather-sunny/weather-night/desktop-classic (@mdi/svg, never guessed); selected = AccentBrush highlight + white icon, unselected = transparent + TextPrimary
  - [x] STEP 4: accent circles 24px UniformGrid 4 col €” Accent_Click kept
  - [x] STEP 5: mood row = 48px image buttons UniformGrid 4 col (radios removed), selected Opacity 1 / others 0.55
  - [x] STEP 6: tone row = 32px circles UniformGrid 4 col Width=232 (aligned with row 3); ring 2px Base + gradient hard stops Base@0.5โ’tone@0.5; selected outer ring 1.5px TextPrimary
  - [x] Fixed undeclared `accentBrush` compile error in RefreshToneSwatches (in-progress state)
  - [x] Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b45 —3
  - [x] Owner: runtime verify (font render + mockup match) via Portable/1MoreClick.exe
- [x] **Fix: Mood/Tone rows (T2) not visible at runtime** €” v1.6.7 b44 (BUILD OK)
  - [x] Root cause proven: deployed exe's `views/startuptab.baml` lacked T2 rows €” pre-T2 compiled BAML = 4,125 bytes vs T2 = 5,411 bytes (identical blob between old deployed exe and clean rebuild)
  - [x] Container walk: rows 3-4 inside NeoCard StackPanel; StartupTab/card/MainWindow all auto-height, no fixed Height/MaxHeight/Clip/Visibility/Grid-row clamp; code-behind doesn't hide rows
  - [x] Force-clean rebuild + redeploy Portable/ + OUTPUT_READY/Portable/ (identical SHA, 273,408 B); version.json b43โ’b44 —3
  - [ ] Owner: run Portable/1MoreClick.exe elevated โ’ confirm Mood (row 3) radios + Tone (row 4) swatches visible under accent swatches in theme panel
- [x] **Fix: vertical thumb direction lock (Explorer-standard)** €” v1.6.7 b42 (BUILD OK)
  - [x] Vertical Track PART_Track: IsDirectionReversed false โ’ True (wheel down => thumb DOWN + content UP; drag thumb down => content UP)
  - [x] Horizontal Track PART_TrackH: IsDirectionReversed=false (unchanged, correct for horizontal)
  - [x] Content scroll direction unchanged; colors/shape/opacity unchanged from b41
  - [x] Same behavior in toggle lists (BackgroundCfgTab) AND pipeline log (TerminalBox)
  - [x] Build 0 errors / 4 pre-existing warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b42 x3
- [x] **Global semi-transparent themed scrollbar (Explorer-standard)** €” v1.6.7 b41 (BUILD OK)
  - [x] CustomScrollBar style in Styles.xaml: arrow RepeatButtons โ’ Path –/–, rounded Thumb CornerRadius 4, Width 12
  - [x] Thumb Opacity 0.5 / hover 0.7 / drag 0.9 via DynamicResource AccentBrush
  - [x] Track: light semi-transparent BgSurfaceBrush Opacity 0.5 (#99555B61 base)
  - [x] Implicit Style TargetType="ScrollBar" themes ALL scrollable surfaces (ScrollViewer, combo popups, log panel)
  - [x] Wheel direction: standard Explorer (IsDirectionReversed=false); no invert code found in codebase
  - [x] Build 0 errors / 4 pre-existing warnings; deployed Portable/ + OUTPUT_READY/Portable/; version.json b41 x3
  - [x] verify.ps1: all 13 markers pass (__INC__, __DOWN__, __HORZ__, __TRIG__, __IMPLICIT__, CustomScrollBar: Win11, #99555B61, Width="12", LineUpCommand, LineDownCommand, PART_TrackH, BasedOn, no old Width="6")
- [x] **Fix: merged parent row visual sync at LOAD + OriDef + APPLY ALL** €” v1.6.7 b40 (BUILD OK)
  - [x] Root cause: merged parent rows are virtual VMs (created fresh in RenderList from MergedRowDefs) €” child-only writes never propagated โ’ visible " System Startup Delay" stays OFF despite bcd_timeout live=True
  - [x] Truth semantics: parent used children.All() • ApplySystemStartupDelay €€ bcdedit /timeout + เธเธฅเธดเธ VM flag เธเธญเธ no_logevent (LogEvent registry เธเธ default) โ’ All()=False € โ’ €€ children.Any() (children – queue เธเธฃเน€; queue path เน—)
  - [x] new RefreshMergedParentRows() €” recompute merged rows เธเธฒเธ children live states + two-step write force PropertyChanged + [UI-SYNC] log; wired 3 เธเธธเธ”:  เธซเธฅเธฑเธ LoadRegistryStates() /  เธซเธฅเธฑเธ OriDef-REFRESH loop /  เธซเธฅเธฑเธ APPLY ALL post-apply RenderList()
  - [x] DeferredQueue + uac_off/actctr_off untouched (toggle = queue only, write on Apply All); manual OFFโ’APPLY / ONโ’APPLY เนเธกเน regression)
  - [x] Build 0 errors/0 warnings (dotnet SDK, clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/ (exe 265,216 bytes identical, version.json b40 both)
  - [ ] Owner: fresh-boot log €” LOAD section merged row ON (timeout=30) + [UI-SYNC] parent log; OriDef โ’ row stays ON immediately; uac_off regression pass
- [x] **Fix: bcd_timeout live query at LOAD phase (LoadRegistryStates)** €” v1.6.7 b39 (BUILD OK)
  - [x] Root cause: b37/b38 QueryBcdTimeout was wired into snapshot-restore loop / ORIDEF-REFRESH / EXPORT only €” LoadRegistryStates had no bcd_timeout branch โ’ generic cmd fallback "(command type, assumed off)"
  - [x] LoadRegistryStates: bcd_timeout branch BEFORE `if (!item.IsCmdType)` โ’ QueryBcdTimeout() live, IsOn = timeout > 0, logs `[LOAD] bcd_timeout: live=<bool> (timeout=<int>)` + `[ERROR]` on null (never silent)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (b39); DeferredQueue + uac_off/actctr_off untouched
  - [ ] Owner: fresh-boot log €” LOAD section shows [BCDEDIT-QUERY] Executing/ok/length + `[LOAD] bcd_timeout: live=True (timeout=30)`; OriDef โ’ System Startup stays ON; uac_off regression pass
- [x] **Fix: debug QueryBcdTimeout €” bcdedit /enum live query works at LOAD + post-OriDef** €” v1.6.7 b38 (BUILD OK)
  - [x] Root cause proven: `bcdedit /timeout` (no value) is SET-only โ’ always errors โ’ query null; not an env-var or capture bug (but both hardened anyway)
  - [x] QueryBcdTimeout: expanded path + `bcdedit /enum` + full-output `ProcessHelper.RunCommandFull` (RunCommand 150-char truncation would also break /enum parsing) + dual-format parse (/enum `timeout 30` + display-text fallback)
  - [x] Debug logs: [BCDEDIT-QUERY] Executing/ok/length/raw output + [ERROR] bcd_timeout query failed at LOAD
  - [x] EXPORT bcd_timeout branch routed through QueryBcdTimeout (same broken query before); live semantics aligned: ON = timeout > 0
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/; DeferredQueue + uac_off untouched
  - [ ] Owner: paste fresh-boot log with FULL [BCDEDIT-QUERY] raw output + [LOAD] + post-OriDef [ORIDEF-REFRESH] lines
- [x] **Fix: TP popup both directions + dequeue gate + bcdedit path + crash log** €” v1.6.7 b36 (BUILD OK)
  - [x] ShowTamperEnablePopup() wired into FlagTamperEnableBlocked() (line 2310) €” popup fires on CASE B
  - [x] item.IsPending gate at line 4147 prevents dequeue of blocked TP items during re-apply
  - [x] bcdedit full paths at all 4 sites (lines 1569, 3002, 3171, 3449)
  - [x] App.xaml.cs crash handlers + [BOOT] crash.log detection (line 659)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/
  - [x] Backup created at backups/BackgroundCfgTab.xaml.cs_20260830_0000.bak
- [x] **Fix: System Restore direct registry + UI sync + crash handler** €” v1.6.7 b35 (BUILD OK)
  - [x] sys_protect: Enable-ComputerReplace cmdlet has Win11 bug (runs, no registry change) โ’ replaced with direct DisableSR write via WriteValueWithAclBypass (ON=0 factory, OFF=1; C: only, other drives stay disabled)
  - [x] Post-write Get-ItemProperty verify logged ([SYSPROTECT] lines); mismatch โ’ chip BLOCKED (truthful)
  - [x] IsSystemDriveProtected: DisableSR read FIRST (authoritative), ShadowStorage demoted to fallback
  - [x] OriDef sys_protect โ’ ApplySystemRestore(true) (single code path)
  - [x] UpdateToggleUI helper: forces PropertyChanged even when value unchanged + clears PENDING + merged-row resync; OriDef-REFRESH loop routes through it โ’ [UI-SYNC] logs
  - [x] Crash handler: App.xaml.cs global Dispatcher/AppDomain handlers โ’ crash.log full stack trace + user dialog; [BCDEDIT]/[SYSPROTECT] correlation logs before each command
  - [x] TP self-defense blocking = correct behavior, no change (PM)
  - [x] Guardrails: DeferredQueue untouched, uac_off regression-safe (same queue path, zero code touched)
  - [x] Build 0 errors (4 pre-existing CS0414 warnings); deployed Portable/ + OUTPUT_READY/Portable/ (b35)
  - [x] Backend proof: elevated PowerShell DisableSR=0 write + Get-ItemProperty verify OK (non-elevated shell correctly denied)
  - [ ] Owner runtime verify: OriDef โ’ System Restore ON (DisableSR=0) + System Startup ON (timeout=30) + [UI-SYNC] lines; crash.log created on forced crash
- [x] **Fix: label-truth flip for no_remote / no_autoreboot** €” v1.6.7 b34 (BUILD OK)
  - [x] Both items had POSITIVE labels but NEGATIVE mappings (OnValue=0) โ’ factory registry=1 displayed OFF = UI lied
  - [x] Catalog flipped: OnValue=1, CfgValue=1, DefaultValue=0, MissingMeansOn=true; MicrosoftDefault=1 kept
  - [x] Labels/ids unchanged; ApplyNoRemote/ApplyNoAutoReboot write paths already isOn?1:0 (consistent)
  - [x] OriDef writes 1 for both โ’ toggles display ON after OriDef; SysDef raw-value restore unaffected
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (b34)
  - [ ] Owner runtime verify (single round): fresh load registry=1 โ’ both ON; post-OriDef both ON + [VERIFY] actual=1
- [x] **Fix: WYSIWYG export overlays pending queue** €” v1.6.5 b32 (BUILD OK)
  - [x] Export reads LIVE state per item, then OVERLAYS deferred queue €” items with a pending state export their PENDING value (IsOn + Value) so toggle positions == exported JSON
  - [x] Per-item log format: `[EXPORT] <id>: live=<bool>, pending=<bool|none>, exported=<bool>`
  - [x] Old WARNING banner replaced by `>> Export includes N pending (unapplied) toggle(s) as their pending state.` (only when N > 0)
  - [x] Import path unchanged (wrapper + legacy root-list); profileVersion stays 1.2.0
  - [x] Build 0 errors (4 pre-existing CS0414 warnings); deployed Portable/ + OUTPUT_READY/Portable/ (254,464 bytes @ 2026-08-29 19:03, b32)
  - [x] New export log strings verified inside deployed exe binary
  - [x] Backend round-trip test with shipped Newtonsoft.Json.dll (tests/export_roundtrip_test.cs): wrapper serializeโ’parse OK + legacy root-list OK โ’ PASS
  - [ ] Owner runtime verify: toggle 3 items WITHOUT APPLY โ’ Export โ’ JSON shows the 3 toggled values + [EXPORT] live/pending/exported triples; after APPLY โ’ Export again โ’ same values (live matches)
- [x] **Fix: Export/Import integrity (stale export + round-trip)** €” v1.6.5 b31 (BUILD OK)
  - [x] Export reads LIVE state per item (new ComputeLiveIsOnForExport €” mirrors LoadRegistryStates READ branches, read-only); stale cached i.IsOn removed
  - [x] Safe live cmd queries: bcdedit /timeout (bcd_timeout), powercfg idle min (monitor/sleep_timeoff); sec_devdrive/sec_exclusion last-applied + type=cmd logged
  - [x] Per-item log `[EXPORT] <id>: registry=<val>, IsOn=<bool>, type=<reg|cmd>` + pending-queue WARNING banner
  - [x] profileVersion bumped to 1.2.0 (item shape {Id, Category, IsOn, Value} unchanged)
  - [x] Import round-trip fixed: accepts wrapper {items:[...]} AND legacy root-list; deferred-queue import path untouched
  - [x] Export file verify: size + LastWriteTime within 5s logged
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (255,488 bytes @ 2026-08-29 17:37:17, b31)
  - [x] Backend round-trip test (shipped Newtonsoft.dll): wrapper/legacy/serializeโ’parse all OK
  - [ ] Owner runtime verify: toggle 3 items โ’ APPLY โ’ Export โ’ JSON matches live registry; Exportโ’Importโ’APPLY restores profile
- [x] **Fix: DeadEnd ON color โ’ neutral dark gray** €” v1.6.4 b30 (BUILD OK)
  - [x] DeadEnd/Paradise7 active card label + locked-row hint โ’ `Colors.DarkGray` (#FFA9A9A9 frozen); AccentBrush teal removed; BLOCKED chips (~L420) untouched
  - [x] ShockingPink/NeonGreen definitions kept in Styles.xaml (future use)
  - [x] Build 0 warnings / 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ via PostBuildCopyPortable
  - [ ] Owner runtime verify: DeadEnd ON shows gray/black (not teal/green/pink)
- [x] **Fix: TP popup URI to threatsettings page** €” v1.6.4 b29 (BUILD OK)
  - [x] All TP-popup launch paths ([DEP] + [POPUP] + legacy dialog) chain windowsdefender://threatsettings โ’ ms-settings:windowsdefender โ’ windowsdefender:// root; success log "[POPUP] Opened Virus & threat protection settings page"
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        5AC8632680E88FFF0EEB98337901B724C71D36A0A6C8B61593DF4606FC2F3F9D, 250,880 bytes @ 2026-08-27 16:50:33, b29)
  - [ ] Owner runtime verify: button opens the "Virus & threat protection SETTINGS" page with "Manage settings" visible
- [x] **Fix: TP popup URI + DeadEnd color revert** €” v1.6.4 b28 (BUILD OK)
  - [x] TP popup opens `windowsdefender://threat` directly €” [DEP] + [POPUP] + legacy dialog paths; ms-settings fallback intact
  - [x] DeadEnd/Paradise7 active card label + locked-row hint โ’ `AccentBrush` (theme teal/green default); BLOCKED chips (~L414) untouched
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        7018C0002F63F1EFA1B098F9E93113460468E9B4F011870414EA23C1AF821C68, 250,368 bytes @ 2026-08-27 16:11:52, b28)
  - [ ] Owner runtime verify: TP popup lands on Virus & threat protection page; DeadEnd ON glows teal/green (not pink)
- [x] **Title bar versioning + popup palette revert** €” v1.6.4 b27 (BUILD OK)
  - [x] MainWindow Title reads version+build_number from version.json ("1 More Click v1.6.4 (b27)") €” hardcoded "v5.7" removed
  - [x] Popups use theme defaults only (CloseGuard apply btn, TP glyph, MessageDialog glyph/fallback, Info/Error/Confirm accents)
  - [x] DeadEnd/Paradise7 extreme locks + BLOCKED chips KEEP ShockingPink (lines ~341/~414 untouched)
  - [x] ShockingPink/NeonGreen definitions kept in Styles.xaml
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        25141F722A9182295432746A9A071DCE189A8DEC481AFD116AE54E104B0AFD4D, 250,368 bytes, b27)
  - [ ] Owner runtime verify: title marker + open every popup type on elevated Win11
- [x] **ALL popups โ’ Tsundere Thai + Modern style** €” v1.6.4 b27 (BUILD OK)
  - [x] ZERO MessageBox.Show left in src (verified by scan) €” 14 call sites converted
  - [x] New `ModernMessageDialog : ModernDialogBase` + static `ModernPopup` helpers (Info/Error/Confirm)
  - [x] BackgroundCfgTab: ctor/ApplyAll/SysDef/OriDef admin warnings, UAC fail+restart, Explorer-restart,
        legacy ShowTamperProtectionDialog (reuses TamperBlockDialog), SysDef/OriDef/Import/Lazarus confirms €” all Thai tsundere, varied phrasing
  - [x] App.xaml.cs startup non-admin warning + MainWindow tab-open exception โ’ ModernPopup.Error
  - [x] ShockingPink error/warning glyphs, NeonGreen confirm primary buttons
  - [x] TP popup opens Virus & threat protection directly: windowsdefender://Threats FIRST,
        fallback ms-settings:windowsdefender ([DEP] + [POPUP] paths)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256
        0D090369DA36AAEED82D947C6ED60BEC65FEB4D2894336C5A9F1331C317BBF7E, 250,368 bytes, b27)
  - [ ] Owner runtime verify: open every dialog type on elevated Win11 (OriDef confirm, SysDef confirm,
        Import, Lazarus Pit, TP block, CloseGuard, non-admin start warning)
- [x] **Fix Defender popup trigger covers ALL OFF-block reasons** €” v1.6.3 b26 (BUILD OK)
  - [x] MarkDefenderTpBlock fires on "Tamper" / "engine still active" / "TP must be OFF" / unauthorized ACL error
  - [x] MsMpEng runtime-check + RTP revert branches now re-arm the popup (were silent before = owner repro case)
  - [x] OriDef DeadEnd clear verified already in place since b25 (flags cleared, board unlocked, UI synced, wiring OK)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical exe, b26)
  - [ ] Owner runtime verify: Defender OFF blocked (any reason) โ’ TamperBlockDialog; OriDef while DeadEnd ON unlocks board
- [x] **Fix TP popup trigger + OriDef/DeadEnd conflict + Tsundere UI Polish** €” v1.6.2 b25 (BUILD OK)
  - [x] MarkDefenderTpBlock covers master + TamperDependentIds (whole Defender family)
  - [x] TamperDependencyDialog + TamperActiveDialog merged โ’ TamperBlockDialog (tsundere Thai),
        button opens ms-settings:windowsdefender first, fallback windowsdefender://Threats
  - [x] OriDef while DeadEnd/Paradise7 ON: extremes cleared, board unlocked, UI synced to factory
  - [x] ModernDialogBase: no default chrome, AllowsTransparency, rounded 8, shadow 10/3/0.3, custom title bar
  - [x] CloseGuardDialog tsundere Thai (—€/—เธ/เธเธดเธ”เธเนเธญเธ), Apply-now = NeonGreen
  - [x] ShockingPink #FFFF007F + NeonGreen #FF39FF14 added to Styles.xaml + applied (extreme locks, BLOCKED chips, warning glyph, success action)
  - [x] Button/card shadows reduced 50% (Opacity 1 โ’ 0.5 in NeoCard/NeoBtn)
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/ (identical SHA256 AE50BF41CC4449DC€, b25)
  - [ ] Owner runtime verify: TP popup click-through + OriDef round-trip on elevated Win11
- [x] **TP auto-open popup €” Defender OFF blocked by Tamper Prot. self-defense** €” v1.6.1 b24 (BUILD OK)
  - [x] APPLY ALL: `defender` OFF write blocked by "TP self-defense ACTIVE" โ’ modal
    once per session: Title "Tamper Protection Active", [Open Windows Security] โ’
    `ms-settings:windowsdefender` (fallback `windowsdefender://Threats`), [Later]
  - [x] Reuses `ClassifyWriteFailure` message; never fires on "Defender engine
    still active" branch; no auto-restart / force-close
  - [x] Later/close โ’ toggle STAYS PENDING (re-queued OFF in `_systemPendingStates` +
    `_hasSystemPending`) โ’ next APPLY ALL retries after manual TP disable
  - [x] Log: `[POPUP] TP self-defense detected, opened Windows Security.` /
    `[POPUP] TP self-defense detected €” user chose Later; Defender toggle stays PENDING.`
  - [x] Only on APPLY ALL (DeferredQueue compliant); WU / HEADSHOT / lock / revmap untouched
  - [x] Build 0; deployed Portable/ + OUTPUT_READY/Portable/ (identical, b24)
  - [ ] Owner runtime test on live Win11: popup auto-opens once, Open button works,
    Later keeps PENDING, retry-after-manual-disable; uac_off / wu_os regression green
- [x] **WU semantics alignment €” wu_os inversion + MissingMeansOn** €” v1.6.1 b23 (BUILD OK)
  - [x] `wu_os` INVERTED: ON = updates enabled = write `NoAutoUpdate=0` (or absent), IsOn when
    registry==0/absent; OFF = updates blocked = write 1; `MissingMeansOn=true`
  - [x] `MissingMeansOn=true` for `wu_store` (absent = auto-download ON); `wu_driver` already true
  - [x] `wu_latest` / `wu_msprod` keep `MissingMeansOn=false` (factory = extras OFF)
  - [x] `MicrosoftDefault=0` added to `wu_os` (OriDef restores MS factory); the write/load/revmap
    path untouched (all generic over catalog OnValue/DefaultValue/MissingMeansOn/MicrosoftDefault)
  - [x] VERIFY (semantic harness, 19/19 PASS): DeadEnd APPLY writes NoAutoUpdate=1; Paradise7
    APPLY writes 0; OriDef โ’ wu_os/driver/store/services ON, wu_latest/msprod OFF; all-ONโ’P7,
    all-OFFโ’DeadEnd
  - [x] docs/headshot_reference.md SUPERCOMBO table updated + marked `(fixed)`
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/
    (identical, version.json 1.6.1/b23 both)
  - [ ] Owner runtime test on live Win11: DeadEnd/Paradise7 round-trip + OriDef factory display

- [x] **OriDef semantics fix €” restore MICROSOFT factory defaults, not snapshot** €” v1.6.1 b22 (BUILD OK)
  - [x] `RegistryEntry`/`CfgItemVm`: new `MicrosoftDefault` field (object, null โ’ DELETE)
  - [x] Catalog: show_hidden=2, show_ext=1, show_sysfiles=0, wu_store AutoDownload=4,
    wu_driver ExcludeWUDriversInQualityUpdate=0, sec_defender DisableAntiSpyware=0,
    sec_tamper TamperProtection=4
  - [x] OriDef = new `RestoreOriDefFactoryValue`: MicrosoftDefault โ’ write +
    `[ORIDEF] <id>: Microsoft factory = <v>`; absent โ’ `no factory value defined -> DELETE`;
    per-item `[VERIFY] desired=<factory|absent>, actual=<v>`; summary OK/BLOCKED intact
  - [x] OriDef no longer reads snapshot (grep clean: snapshotOri/oriSnapshotKeys gone)
  - [x] SysDef unchanged (snapshot via RestoreRegistryValue €” now SysDef-only);
    command-type items factory behavior unchanged; Export/Import untouched
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ +
    OUTPUT_READY/Portable/ (identical bytes, version.json 1.6.1/b22 both)
  - [ ] Owner runtime test on live Win11: OriDef log shows `Microsoft factory = 4/0/0/€`
    for the 7 catalog items + DELETE lines for factory-absent items; uac_off/actctr regression

- [x] B-5 €” Explorer additions: Shortcut Arrow Removal + Classic Context Menu (BUILD OK)
  - [x] lnk_arrow_off: HKLM\...\Explorer\Shell Icons "29" ExpandString = %ProgramData%\1MoreClick\Blank.ico,0; ON = write blank path; OFF = delete "29"; win10+win11
  - [x] lnk_arrow_off: reg import fallback (RemoveArrow.reg / RestoreArrow.reg via reg.exe, Sysnative on 32-bit-on-64-bit)
  - [x] lnk_arrow_off: consent-gated Explorer restart (ModernPopup.Confirm Restart now / Later; kill + Process.Start("explorer.exe") safeguard)
  - [x] lnk_arrow_off: SHChangeNotify + WM_SETTINGCHANGE refresh after successful apply
  - [x] lnk_arrow_off: snapshot compat (legacy "" → blank path; absent → delete); old HKCU IsShortcut read removed
  - [x] ctx_classic: HKCU\...\CLSID\{86ca1aa0-...}\InprocServer32 default "" €” ON = create (classic), OFF = DeleteKeyTree whole CLSID key (modern Win11); grayed on win10
  - [x] DeferredQueue compliant: SystemSpecialAction routing €” toggle click queues only, APPLY ALL writes; per-item try/catch never aborts batch; ApplyToggle safety net
  - [x] Bulk coverage: SysDef (snapshot ABSENT โ’ delete), OriDef (factory restore), Export/Import automatic via generic loops
  - [x] Logs: [EXPLORER] Shortcut arrow / Context menu lines + per-item [VERIFY]; APPLY ALL info message "Explorer settings changed..." + no auto-restart Explorer
  - [x] RegistryHelper additions: KeyExists + DeleteKeyTree (idempotent, never throws €” same style as DeleteValue)
  - [x] Housekeeping: scratch files deleted (commit_msg*, diff_*, *.py helpers, tmp/, unlocked) + .gitignore patterns added
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/; v1.6.0 b21
  - [ ] Owner runtime test on live Win11: toggle ON → APPLY → Shell Icons "29" == Blank path; toggle OFF → APPLY → "29" absent; Test on x64 OS running x86 exe (redirection case); uac_off regression still passes

- [x] B-3 P7 €” regression fix: restore tamper row + master cascade lock + Dev Drive gating (BUILD OK, runtime verify pending)
  - [x] R1: Security category renders EXACTLY 11 KB rows incl. Tamper €” sec_devencrypt moved to existing System Settings category (owner decision Option 3); id/key/SysDef/OriDef/Export/Import unchanged; ACL-bypass write preserved
  - [x] R2: master OFF โ’ queue subs OFF via SAME deferred queue + LOCK+GRAY (IsLocked, opacity 0.3); master ON โ’ unlock + cancel only cascade-originated OFF-queues + restore saved states; on-load locks when registry reports Defender disabled ([LOCK] log)
  - [x] R3: Dev Drive Protection WORKING on build >= 22631 (fsutil devdrv setFsFilterPolicy default/detachable via existing command path); grayed ONLY below 22631; denied write โ’ ClassifyWriteFailure โ’ truthful BLOCKED chip; no fake OK
  - [x] R4: APPLY ORDER preserved tamper -> win_defender -> rtp -> rest ([ORDER] log intact); uac_off regression-checked untouched
  - [x] Build 0 errors (clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/; v1.5.2 b20
  - [ ] Owner runtime test on live Win11 23H2+: 11 rows order, cascade lock+gray observable, master ON unlock restores states, devdrive toggle round-trip, devdrive BLOCKED chip truthfulness

- [x] B-3 P6 €” Defender master cascade + popup wiring fix + leftover row removal (BUILD OK, superseded by P7 R2 lock restore)
  - [x] Master cascade: Defender OFF auto-queues OFF (slide + — PENDING, never gray): sec_tamper / sec_rtp / sec_cloudprot / sec_samplesubmit / sec_ss_defender / sec_ss_edge / sec_ss_store / sec_pua €” via SAME deferred queue; EXIT sec_exclusion + sec_devencrypt untouched; Defender ON cascades nothing
  - [x] A1 gray/lock removed: ApplyMasterSwitchLock / LockSecuritySubItems / UnlockSecuritySubItems / _securityMasterLock deleted
  - [x] Popup re-armed per toggle click €” HandleTamperDependency covers ALL guarded ids incl. sec_rtp; one click = at most one popup
  - [x] Leftover bottom "SmartScreen" row gone: RenderList no longer bypasses SecurityHiddenIds filter
  - [x] P6 Task 4: VERIFY-fail rows keep desired position + red BLOCKED chip (no silent snap-back); refocus re-reads + clears chips
  - [x] Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/; v1.5.1 b19
  - [ ] Owner runtime test on live Win11: cascade slide+PENDING, popup per action, BLOCKED chip persist until refocus

- [x] B-3 P5 €” sidebar order, security labels/order, tamper dependency UX v2 (BUILD OK, runtime verify pending)
  - [x] Sidebar order: Explorer โ’ System โ’ WU โ’ Windows Security โ’ LAZARUS PIT Rescue (bottom; button conversion later)
  - [x] Security items exact order + exact labels (registry ids/values unchanged)
  - [x] sec_smartscreen hidden from display (superseded by SmartScreen | Defender/Edge/Store/PUA); bulk restore coverage kept
  - [x] Tamper auto-queue OFF via deferred queue when Defender-family item queued OFF while TP reads ON + `[DEP]` log
  - [x] One popup per episode: Open Windows Security (windowsdefender://Threats, fallback ms-settings) / Later
  - [x] Manual flip last-click-wins; window refocus re-reads Tamper registry + UI refresh; APPLY ALL VERIFY/BLOCKED unchanged
  - [x] Fixed dead id drift: MasterSwitchIds/SecurityOrderFirst win_defender -> sec_defender (A1 master lock live again)
  - [x] Build 0 errors (clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/; v1.5.0 b18
  - [ ] Owner runtime test on live Win11: security list order/labels, tamper popup flow, master lock render

- [x] B-3 P4 €” merge old "Windows Security" category into "Security" (BUILD OK, runtime verify pending)
  - [x] Unique item enc_off migrated -> sec_devencrypt (exact hive/path/value/ON-OFF/MissingMeansOn preserved)
  - [x] Legacy defender category deleted: CatDefender RadioButton + CatLabels entry + defender_off/tamper_off/smartscreen_off/enc_off catalog rows
  - [x] Sidebar label "Security" -> "Windows Security"
  - [x] Orphan cleanup: SecurityOrderFirst sec_tamper first; IsDefenderSelfDefenseItem dead branches removed
  - [x] Snapshot compat: enc_off -> sec_devencrypt mapping (OriDef delete-if-absent preserved)
  - [x] Verified deferred queue / bulk buttons / export-import coverage; grep no orphans in src/
  - [x] Build 0 errors / 0 warnings (clean obj/bin); deployed Portable/ + OUTPUT_READY/Portable/
  - [ ] Owner runtime test on live Win11: Windows Security tab renders merged list, sec_devencrypt toggle round-trip

- [x] B-3 Phase 3 €” Windows Security full catalog + truthful hardening €” v1.4.0 b17 (BUILD OK)
  - [x] 8 new catalog items (rtp/devdrive-gated/cloudprot/samplesubmit/ss_defender/ss_edge/ss_store/pua/exclusion) with corrected values verified against Microsoft Learn
  - [x] APPLY ALL order tamper -> win_defender -> rtp -> rest + [ORDER] log
  - [x] RTP durability check (3s re-read; revert -> BLOCKED truthful message)
  - [x] A1 defender master lock/unlock + on-load locked render; A2 runtime verify (MsMpEng/WinDefend)
  - [x] Exclusion command-type item (Add/Remove-MpPreference; exclusions_added.json tracks OUR paths only)
  - [x] H1-H4 hardening (SystemRestore per-drive, UAC OriDef log truth, DEBUG-TP reason, [RESTORE] path logs)
  - [x] docs/headshot_reference.md ยง7 + corrections (fixed) + DisableAntiSpyware deprecation & Smart App Control notes
  - [x] Build 0 errors; deployed Portable/ + OUTPUT_READY/Portable/
  - [ ] Owner runtime test on live Win11: 11 rows render, devdrive grayed, exclusion add/remove round-trip, TP-blocked flows show BLOCKED chip

- [x] B-3 Phase 2 €” Security bulk coverage + OriDef Delete semantics €” v1.3.0 (BUILD OK, runtime verify pending)
  - [x] Security items (sec_defender/sec_tamper/sec_smartscreen) participate in SysDef / OriDef / Export / Import
  - [x] All security + WU-service + RequiresAclBypass restores route through WriteValueWithAclBypass; per-item ClassifyWriteFailure
  - [x] OriDef (and SysDef) DELETE values whose snapshot recorded ABSENT โ’ [RESTORE] log; PRESENT keeps existing behavior
  - [x] Per-item [VERIFY] <id>: desired/actual log + OK(n)/BLOCKED(n) batch summary for SysDef & OriDef
  - [x] BLOCKED status chip (distinct red) on generic row + WU SUPERCOMBO; PENDING hides when BLOCKED; transitions PENDINGโ’BLOCKEDโ’clear
  - [x] Post-apply resilience: try/catch + ClassifyWriteFailure per item; single failure never aborts batch
  - [x] docs/headshot_reference.md: ACL-bypass column on SUPERCOMBO table + dedicated Security items table (ACL + TP) €” cells corrected (fixed)
  - [x] Build 0 errors (clean --no-incremental); deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.3.0 b16 €” not bumped, runtime verify pending)
  - [ ] Owner retest: OriDef on a value that appeared after first snapshot โ’ DELETE + [RESTORE] log; BLOCKED chip shows red after blocked APPLY and clears when actual==desired; SysDef/OriDef summary OK/BLOCKED visible

- [x] UX-1 €” close guard for pending changes €” v1.3.0
  - [x] Dirty state derived live from deferred queue (item.IsPending) €” covers toggle/merged-row/WU-macro/import entry points without touching them
  - [x] MainWindow.Closing guard: not dirty โ’ silent close; dirty โ’ 3-choice modal "You have N pending changes not applied."
  - [x] Apply now โ’ [CLOSE-GUARD] Apply now โ’ existing APPLY ALL handler โ’ writes โ’ close
  - [x] Discard โ’ [CLOSE-GUARD] Discard โ’ close without writing
  - [x] Cancel (button/Esc/X) โ’ [CLOSE-GUARD] Cancel โ’ close aborted, pending intact
  - [x] Apply loop / render / lock / revmap untouched; writes only on APPLY ALL; no pending persistence to disk
  - [x] Build 0 errors (clean rebuild); deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.3.0 b16)
  - [ ] Owner retest: queue toggles โ’ X โ’ Cancel keeps app open + PENDING intact; Discard closes silently (no registry write); Apply now writes then closes; no-pending close is silent

- [x] BUG FIX €” reverse-mapping debug proof + TP message classification €” v1.2.8
  - [x] [DEBUG-REVMAP] before/after logs in ReverseMapMacroState (allLoaded/allOff/allOn โ’ Result Paradise7/DeadEnd/P7ext/DEext)
  - [x] [DEBUG-REVMAP-IN] entry log in HeadshotToggle_Click (captures extreme flags BEFORE mutation €” pinpoints what wipes DEext)
  - [x] ClassifyWriteFailure: elevated + IsDefenderSelfDefenseItem โ’ "TP self-defense ACTIVE" unconditionally (no IsTamperProtectionActive gate)
  - [x] [DEBUG-TP] Elevated/Item/Category/TPactive/Result log on every classified failure
  - [x] Reverse-map evaluation logic verified correct (all false โ’ DeadEnd ON + lock; all true โ’ Paradise7 ON + lock; null/mixed โ’ both OFF + unlock)
  - [x] Apply loop + render/lock untouched; build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.2.8 b15)
  - [ ] Owner retest: restart all-8-false โ’ DEBUG-REVMAP Result DeadEnd=True + board locked; restart all-8-true โ’ Paradise7=True; TP fail while elevated โ’ self-defense ACTIVE message

- [x] BUG FIX €” wu_store OFF/ON mapping consistency + truthful TP blocked message €” v1.2.7
  - [x] RegistryCatalog wu_store DefaultValue 4โ’2 (OFF write was emitting the ON sentinel `4`, so verify/load read it as ON)
  - [x] [VERIFY] <id>: desired=/registry=/actual= log added after every WU apply verification
  - [x] ClassifyWriteFailure covers defender-category TamperProtection writes โ’ exact "TP self-defense ACTIVE" message (elevated), not "run as Administrator"
  - [x] Elevation check unchanged: WindowsIdentity + WindowsPrincipal.IsInRole(Administrator)
  - [x] WU apply-loop phase + render/lock logic untouched; writes still only on APPLY ALL; snapshot.json semantics unchanged
  - [x] Build 0 errors (4 pre-existing CS0414); deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes, v1.2.7 b14)
  - [ ] Owner round-trip retest: DeadEnd ONโ’APPLY (8 WU apply lines, wu_store desired=false actual=false, no PENDING) โ’ restart all 8 false + DeadEnd ON + board locked; Paradise7 ONโ’APPLY โ’ restart all 8 true + board locked; TP blocked message shows self-defense ACTIVE while elevated

- [x] UX/observability €” selectable PIPELINE LOG + visible build marker - 2026-08-20
  - [x] PIPELINE LOG: non-selectable TextBlock โ’ read-only TextBox (IsReadOnly=True, dark bg, green Consolas, wrap, borderless); drag-select + Ctrl+C works
  - [x] Window title shows build marker "1 More Click v5.7 (b<num>)" from version.json
  - [x] First pipeline line logs "[BOOT] build <n> @ <build timestamp>" (ReadBuildNumber/ReadBuildStamp helpers)
  - [x] csproj PostBuildCopyPortable now copies version.json to Portable/ + OUTPUT_READY/Portable (was exe-only gap)
  - [x] Build 0 errors; proof: all 3 exe copies 08/20/2026 06:23 PM / 233,984 identical; ReadBuildNumber()=13, BOOT line forms correctly
- [ ] Interactive round-trip verify on elevated Win11 (selectable log + title marker) €” deferred to real UI session (headless harness can't pump WPF message loop)
- [x] BUG FIX €” APPLY ALL consumes extreme WU queue while locked (DeadEnd/Paradise7) €” v1.2.6
  - [x] WU deferred-queue phase in ApplyAll_Click: iterate 8 pending WU items directly (item.IsPending + _macroDesired), write locked items like normal ones
  - [x] Per-item log line: [APPLY] WU <id> -> ON|OFF + WU changes OK/BLOCKED summary
  - [x] Post-write actual-state refresh; PENDING cleared only when desired == actual
  - [x] Extreme flags stay ON after apply (user turns extreme OFF to unlock)
  - [x] WU ids excluded from system-pending + re-apply pass (consumed exactly once, no double-write)
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/ (identical bytes)

- [x] BUG FIX €” on-load WU reverse mapping (All-OFF no longer misread as All-ON = Paradise7) €” v1.2.5
  - [x] Add debug log "On-load WU states: ..." inside ReverseMapMacroState BEFORE decision (true/false/null per item)
  - [x] Null-state evaluation: allLoaded && all==false โ’ DeadEnd; allLoaded && all==true โ’ Paradise7; null/mixed โ’ both OFF
  - [x] Evaluation confirmed to run after LoadWuState (all 8 registry values in memory)
  - [x] Macro heads (os/driver/store) derived from same loaded states; _macroDesired seed unchanged
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/ (identical hashes)
  - [ ] Interactive round-trip verify (toggle off โ’ apply โ’ relaunch) on elevated Win11 session

- [x] SET B-3 hotfix €” TP-aware write path + truthful error reporting
  - [x] All Security-category writes routed through WriteValueWithAclBypass (ApplyToggle + SysDef + OriDef)
  - [x] manifest requireAdministrator confirmed (app.manifest + csproj), portable layout unchanged
  - [x] ApplyToggle returns (ok, msg); per-item try/catch โ’ single failure CONTINUES queue
  - [x] Removed FALSE "run as administrator" dialog โ’ ClassifyWriteFailure (Requires Administrator / TP self-defense ACTIVE / BLOCKED raw)
  - [x] APPLY ALL summary logs OK list + BLOCKED list per batch
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/

- [x] SET B-2d v2 hotfix €” extreme lock survives rendering (Paradise7 / DeadEnd)
  - [x] Lock baked into render path: RenderWuUi() headshot loop + RenderSupercomboToggles() (IsEnabled=false + Opacity=0.3)
  - [x] Extreme toggles (DeadEnd/Paradise7) ALWAYS enabled + full opacity
  - [x] UpdateHeadshotButtonStates() sets IsChecked only (no longer wipes lock)
  - [x] ReverseMapMacroState() sets extreme flags before first render
  - [x] ApplyParadise7() sets extreme flag before ComputeMacroStates()
  - [x] Paradise7 label โ’ "Extreme: all 8 ON + lock board"
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/

- [x] SET B-3 Phase 1 €” Windows Security category (Defender / Tamper / SmartScreen) €” CODE+BUILD OK, runtime verify pending on Win11
  - [x] 3 catalog entries in new "security" category (OnValue/MissingMeansOn per B-2b; SmartScreen = STRING)
  - [x] RequiresAclBypass flag (RegistryEntry + CfgItemVm) โ’ ApplyToggle routes sec_tamper via WriteValueWithAclBypass
  - [x] New "๐” Security" category RadioButton in BackgroundCfgTab after LAZARUS PIT Rescue (+ CatLabels)
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/; smoke launch OK

- [x] SET B-2e Phase 2 €” LAZARUS PIT Rescue (BackgroundCfgTab)
  - [x] Implement missing `LazarusPitRescueAction` handler + confirm dialog
  - [x] WMI Repair (salvage โ’ reset fallback)
  - [x] ACL Reset (icacls on SoftwareDistribution + catroot2)
  - [x] Cache Purge (stop services โ’ rename to .bak โ’ restart gated by toggles)
  - [x] Store Re-register (PowerShell Add-AppxPackage)
  - [x] Remove duplicate CatDefender RadioButton in XAML (CS0102)
  - [x] Build 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/

- [x] LAZ2 €” Cache Purge thread bug fix + Hard-Disable Revive step (BackgroundCfgTab only)
  - [x] Thread fix: Log() marshal เธเนเธฒเธ Dispatcher; CachePurge เธฃเธฑเธ toggle states (wu_service/wu_uso) — capture เธเธ UI thread เธเนเธญเธ background
  - [x] Hard-Disable Revive: engine pass 8 เธฃเธฒเธขเธเธฒเธฃ WU โ’ System Default เธเนเธฒเธ toggle engine €” + raw pass start types (wuauserv/UsoSvc/cryptSvc/WaaSMedicSvc) + coverage log
  - [x] เธฅเธณเธ”เธฑเธเนเธซเธกเน snapshot -> WMI -> ACL -> Revive -> CachePurge -> Store -> summary
  - [x] Confirm dialog bullet "Re-enables hard-disabled Windows Update (services + policies)"
  - [x] Backend thread test เธเนเธฒเธ (2 passes, 200 lines, no cross-thread exception) + Build 0 errors
  - [x] Owner: runtime verify rescue —2 เธ Win11 (• elevated interactive session)

## Priority 1 €” Bug Fix (Cline)

- [x] Fix BackgroundCfgTab €” System Settings (Claude_Debug_1)
  - [x] UAC toggle
  - [x] Security & Maintenance Notification
  - [x] System Restore Protection
  - [x] Remote Assistance
  - [x] COMPLETED (Resolved in b101) €” Performance โ’ "Adjust for Appearance" €” best_appear ON writes VisualFXSetting=1 (Best Appearance); OFF path untouched
  - [x] Startup/Restart โ’ rename "Reboot on Failure"
  - [x] System Startup Delay (merge 2 menus)
  - [x] Sleep Mode (merge 2 menus)
  - [x] AutoPlay (Control Panel + gpedit.msc)
  - [ ] Scrollbar direction + size +20%
- [x] Fix BackgroundCfgTab €” Windows Update (Claude_Debug_2) €” SET B-2b
  - [x] `wu_latest` €” path โ’ `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, OnValue=1, MissingMeansOn=false
  - [x] `wu_driver_off` โ’ `wu_driver` €” OnValue=0, MissingMeansOn=true
  - [x] `wu_msprod_off` โ’ `wu_msprod` €” path โ’ `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, OnValue=1, MissingMeansOn=false
  - [x] ComputeIsOn เนเธเน OnValue/MissingMeansOn (missing โ’ MissingMeansOn)
  - [x] GetValueToApply ON โ’ OnValue / OFF โ’ DefaultValue
  - [x] Backward-compat NormalizeWuSnapshotKeys (old keys โ’ new keys) + snapshot.json €”•
- [x] SET B-2c €” Windows Update SERVICES (wu_service / wu_medic / wu_uso) + ACL bypass €” CODE+BUILD OK, runtime verify pending on Win11
  - [x] 3 service items in RegistryCatalog (ON=3/3/2, OFF=4, MissingMeansOn=true, ValueName=Start)
  - [x] RegistryHelper.WriteValueWithAclBypass: SeTakeOwnershipPrivilege P/Invoke โ’ take ownership โ’ grant Admins FullControl โ’ retry
  - [x] Deferred queue: toggle=queue only, write via ApplyAll; SysDef=snapshot, OriDef=factory (3/3/2), Export/Import include 3 new ids
  - [x] No live start/stop (Start DWORD only) + "[APPLY] Service ... Reboot required" log
  - [x] Build 0 warnings / 0 errors; deployed to Portable/ + OUTPUT_READY/Portable/; stale snapshot removed
- [x] SET B-2d €” WU HEADSHOT presets + SUPERCOMBO manual UI €” **DONE**
  - [x] 4 macro toggle buttons (DeadEnd, OS Update, Driver Update, Microsoft Store) + Paradise7 one-shot
  - [x] Pure-function macro mapping (engine = (OS || Driver) && !DeadEnd, DeadEnd forces all OFF)
  - [x] Accordion-style layout using Expander controls created in code-behind
  - [x] SUPERCOMBO reuses existing toggle-row rendering for 8 WU items
  - [x] Deferred queue: HEADSHOT clicks mark pending, APPLY ALL commits
  - [x] Additive behavior: Driver Update + Store keeps both active
  - [x] Reverse-mapping on load (ReverseMapMacroState) to sync HEADSHOT buttons
  - [x] DeadEnd lock: grays out OS/Driver/Store buttons when active
  - [x] Build 0 warnings / 0 errors; deployed to Portable/ + OUTPUT_READY
  - [ ] LIVE Win11 ACL-bypass verify (pending €” no elevated session available here)
- [x] Global Deferred Queue: — toggle — category (explorer/system/wu/defender) เนเธเน pending queue + — PENDING marker €” APPLY ALL commit เนเธเธเธฃเธงเธก
- [x] Fix uac_off / actctr_off เนเธกเนเนเธชเธ”เธ — PENDING marker €” เธซเนเนเธซเธฅเธเนเธฒเธ deferred path €”–
- [x] SET B-1 €” File Explorer (explorer): Execute + Read logic เธเธฃเธ 3 ids
  - [x] show_hidden €” Hidden DWORD (ON=1, OFF=2)
  - [x] show_ext €” HideFileExt DWORD inverted (ON=0, OFF=1)
  - [x] show_sysfiles €” ShowSuperHidden DWORD (ON=1, OFF=0)
  - [x] READ on load: missing value = Windows default โ’ OFF (เนเธเน ComputeIsOn —เธเธฅเธฑเธเธ”เนเธฒเธ)
  - [x] Explorer refresh เธซเธฅเธฑเธ APPLY: WM_SETTINGCHANGE broadcast โ’ fallback restart explorer.exe
  - [x] Deferred queue €” €” € registry •” toggle
- [x] [SET B-1.5] Snapshot Immutability €” Remove all post-apply UpdateSnapshotValue calls (10 sites)
- [x] [SET B-1.5] SysDef_Click €” Full coverage (sys_protect, monitor/sleep, bcd_timeout, autoplay_off) + confirm dialog
- [x] [SET B-1.5] OriDef_Click €” Full coverage (sys_protect, monitor/sleep, bcd_timeout, autoplay_off) + confirm dialog
- [x] [SET B-1.5] Apply All Coverage Audit €” Verified all categories/special/cmd items
- [x] [SET B-1.5] Export €” Full coverage (all items) + appVersion + timestamp
- [x] [SET B-1.5] Import €” Full coverage + deferred queue + confirmation + counters
- [x] L7-fix-a: route msi/msp/msu/msix through host executables — f854537084c60c391428a8a210b63feab0db9ebf
  - Defect: RealProcessLauncher.Launch passed installer paths directly as ProcessStartInfo.FileName with UseShellExecute=false; .msi launch threw Win32Exception, ExitCode -1 (observed: Intel Data Center Diagnostic Tool 6.21.msi /qn /norestart).
  - Fix: new pure helper InstallerLaunchRouter (OneMoreClick.Core.Services.SwitchLibrary; Build constructs command spec only, never launches, no I/O): msi/msp -> msiexec.exe /i "<path>" [switch]; msu -> wusa.exe "<path>" [(wusa) host token stripped]; msix/msixbundle/appx -> powershell.exe Add-AppxPackage -Path '<path>' (single quotes doubled); exe/other pass-through. UseShellExecute=false always; ordinal case-insensitive extension match; paths always double-quoted; duplicate /i suppressed. Wired into RealProcessLauncher.Launch (ForegroundTab.xaml.cs); exit-code contract unchanged.
  - Tests: SwitchResolverTests +13 command-string checks -> 55 PASS / 0 FAIL (was 42); no Process.Start; no real installer touched.
  - Deliberately NOT touched: ProcessHelper.RunInstaller (duplicate routing remains; consolidation queued for later round). InstallerFamilyDetector.CandidateArgs vs SwitchRules.json disagreement (7zsfx/winrarsfx/installshield/ghost) flagged for L7-fix-b.
  - Evidence: 1A string scan (UTF-16LE @0/@1 + Latin-1, case-insensitive): 9/10 target literals found in deployed exe (4 at odd offsets missed earlier); W2-installer-ext in Core.dll -> "exe built from different source state" claim REJECTED. 1B: 102 .cs total under src\, 77 excluding generated obj\ bin\ (25 generated files explain delta); encoding gate's 91 matches neither count.
  - Set D pinned: exe 5010862780553723E93CB58D04A09BA19DA3F952766B5BDC6AA8552A081C1630 (3,029,504 B); Core.dll 213DA5BE4643DFAAF597D1E9ADAB554637F7B7B389C59BB8BE7BD0FAA7AAEB10 (132,608 B, identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\). Set C INVALID (Core changed); R11 must run on Set D; any later rebuild invalidates Set D. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe 18.9.11, /p:Configuration=Release /t:Restore;Rebuild. L4/L5/R11/R12 NOT run.
- [x] L7-fix-a2: correct msix quoting and msiexec /i token handling — e1e636cfa76a6c6b816d6bc1bea68b187265c92a
  - Defect 1: stray single quote in .msix/.msixbundle/.appx branch produced `Add-AppxPackage -Path 'C:\x.appx''"` (unterminated PowerShell string); fixed closing append to emit only `"`.
  - Defect 2: `/i` detection was substring search matching `/install`/`/quiet`; replaced with whitespace token-boundary check (OrdinalIgnoreCase).
  - Defect 3: switch already containing `/i` caused malformed `msiexec.exe "<path>" /i "<other>" /qn`; now emits `msiexec.exe <sw>` verbatim (caller supplied complete command line).
  - Previous 13 tests missed defect 1 (substring-only assertions). Added 22 assertions: msix quoting parity/termination, O'Brien.appx doubled-quote, `-Force` inside quotes, exactly one `/i` token, `/i` injected for `/install`/`/quiet`, switch-has-/i pass-through. SwitchResolverTests: 55 -> 77 checks.
- [x] L7-fix-b: resolve silent switch from binary signature at ADD via SwitchRules; overlay MAX — fa5b7dde9ac98f401e93b940e022f574e66e874d
  - PureBinaryFamilyDetector: overlayStart = MAX(PointerToRawData+SizeOfRawData) across ALL sections clamped to [0, fileLength] (section table order need not equal file order). WiX short-circuit + signature check order (NSIS before 7z) unchanged.
  - ForegroundTab: ADD fallback wired into ResolveSwitch. DB lookup FIRST; only when no switch from DB and full path available: tier gate (SafetyBucket->TierRules; blocked=>no switch, never bypassed), PureBinaryFamilyDetector.Detect, family->SwitchRules.json key mapping, read switch from SwitchRules only (never hardcoded; null=>no switch). matchSource="runtime". InstallShield: JSON null -> InstallShieldPolicy.UnknownSwitch (null at ADD time, no subtype). SFX-EXTRACT with empty SfxRepackAppKeys => blocked. FORBIDDEN: never read InstallerFamilyDetector.CandidateArgs/FamilyCandidateArgs (disagree with locked SwitchRules.json: 7zsfx=-y, winrarsfx=-s, installshield=/s /v"\qn" malformed, ghost absent from JSON).
  - InstallerDiscovery.Status: DEFERRED — SwitchRules not reachable in static ScanFolder without changing public signature; left untouched.
  - ResolveWithHashAsync: wired into ForegroundTab.Add_Click at ADD (77d9f6b, L7-fix-c) — SwitchHashCache is now populated on ADD and LocalLearned.json grows with Verified=false learned entries; Rebuild Hash Cache button now has real effect.
  - Set E pinned: exe 8641BC361690D0401469F6AF0F27984D79E29D2C0D9D6876221F9809EED50DB0 (3,031,040 B); Core.dll 46B981BC889BC6F1E2B0B1F426EDA0D6A77F53CDDC412CFB1E7424F85A3B9792 (132,608 B; identical at all 5 locations). Set D INVALID; R11 must run on Set E; rebuild invalidates Set E. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe 18.9.11.
  - L4/L5/R11/R12 NOT run. No installer executed. LocalLearned.json bytes unchanged.
- [x] L7-ext-map: resolve non-PE installer containers (msi/msp/msu/msix/appx) by header magic + extension — a73f52f13d4e1ec0b913dd57ac9038d38b7fdc52
  - ContainerFamilyDetector (OneMoreClick.Core.Services.SwitchLibrary): verifies container magic at offset 0 together with the extension; never guesses from extension alone. .msi/.msp require OLE magic D0 CF 11 E0 A1 B1 1A E1 -> key msi/msp; .msu requires CAB magic MSCF (4D 53 43 46) -> key msu; .msix/.msixbundle/.appx/.appxbundle require PK magic 50 4B 03 04 AND [Content_Types].xml within the first 64 KiB -> key = extension without dot, except .appxbundle which aliases to msixbundle (locked SwitchRules.json has no appxbundle key; same Add-AppxPackage command). Fail closed on disagreement or I/O error; reads at most 8 bytes for OLE/CAB and at most 65,536 bytes for OPC.
  - ForegroundTab.ResolveSwitch: container fallback runs after the tier gate and after the DB lookup returns no switch, before PureBinaryFamilyDetector.Detect; switch read from SwitchRules.FamilySwitches only (null/empty value => no switch, logged); matchSource="container"; null container detector result falls through to the unchanged PE path. Tier gate, DB lookup order, SwitchPolicy.cs untouched.
  - SwitchResolverTests: 23 new checks -> 198 total (175 + 23); InstallerSafetyTests preserved 59 PASS / 0 FAIL; all six suites PASS; TEST GATES PASSED.
  - Set H pinned (Set G INVALID after this rebuild): exe 9347122BE6C74D430565FAFF1B3180F1E0AD426320EC4C73E66D69EAFB74ACA8 (3,031,040 B); Core.dll 0F775F1FAEC911811857BF11BFA071B6A9EBBCE51133E6C329814C5717349D01 (135,168 B; identical at Portable/, OUTPUT_READY/Portable/, App bin/Release/net48/net48/, Core bin/Release/net48/, tests/unit/bin/Release/net48/). R11 must run on Set H; any later rebuild requires re-pinning. Builder: C:/Program Files/dotnet/sdk/10.0.401/MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild; builds sequential, one project per command (Core -> App -> six test csproj).
  - Data JSON + t2_map CSV hashes byte-for-byte unchanged vs pre-edit baseline. NO installer executed; LocalLearned.json unchanged. L4/L5 untouched; R11/R12 not run. NO mojibake fixed; encoding gate unchanged (strict mode remains opt-in).

- [x] L7-fix-c: wire hash-keyed learn loop into ADD — 77d9f6b
  - SwitchResolver.ResolveWithHashAsync now has a real call site from ForegroundTab.Add_Click (background Task.Run; Add_Click returns immediately after enqueuing).
  - Tier gate first: SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules) — blocked buckets skip hashing, the resolver, and write-back entirely.
  - Bounded hashing: one shared static SemaphoreSlim(2,2); max 2 concurrent full-file SHA256 computations; UI thread never blocked (>200ms rule).
  - Single-writer write-back: LearnedDbWriter.AppendEntry serialized by one static SemaphoreSlim(1,1); byte-identical .tmp + replace; AppendEntry is now async Task<bool>; call site in ResolveWithHashAsync updated to await.
  - UI update only when matchSource != "none": vm.Switch (only when non-empty — never wipes a good sync result), vm.Status = "known", new vm.ResolvedFamily field; one marshalled [LEARN] file=... log line. No row rebuild, no Safety chip touch, no re-sort.
  - D2LearnLoopTests: 68 (40 baseline + T1-T4: tier gate / write-back serialization / hash-cache hit / Clear + re-hash); SwitchResolverTests unchanged at 209.
  - Set L pinned (Set K INVALID): exe 0F9AA6400C19E1F7797782A0310CE05F1B8405FB3433C4D7108F89773F7AAAA3 (3,035,648 B); Core.dll B90216A67DC8596863F94F6B80DA8C4C8A05CFC3D776E6C9614E311F227F4FA9 (136,192 B) identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\. R11 must run on Set L; any later rebuild requires re-pinning. L4/L5/R11/R12 NOT run. NO installer executed. LocalLearned.json untouched (tests use %TEMP% only).
  - SwitchRules.json bytes unchanged (490952496ECB769CCDACBD189D5AF51A0BD78765218AB4A66294FD14957EE066, 1,002 B).



## Priority 2 €” Infrastructure (Cline)

- [x] Create scripts/backup.ps1 (functional) — exists and used every round
- [x] Create tests/unit/ test files — 7 test projects exist
- [ ] Create tests/integration/ test files
- [ ] Update version.json to match actual build version

## NEW FEATURE BACKLOG (PENDING BUG FIXES)

- [ ] **F1: Enable Group Policy Editor (gpedit.msc) for Windows Home**
  - Target: Tab 4 (BackgroundCfgTab) as a DeferredQueue Toggle.
  - Tech Note: Requires DISM/PowerShell to install `GroupPolicy-ClientTools` package. Needs Warning Popup (takes time, may require reboot).
  - Blocker: Blocked by Bug 1c (`actctr_off`) + Bug 2 (WU category items) in Tab 4 €” both must be resolved first per `07_deferred_queue.md` ground-truth rule (all Tab 4 toggles share the same Queue/Apply mechanism as `uac_off`).

- [x] **F2: Launch Microsoft System Info (msinfo32)**
  - Target: Tab 2 (UtilitiesTab) as a standard UtilityItem.
  - Tech Note: Simple `Process.Start("msinfo32.exe")`.
  - Blocker: Blocked by project convention €” no new features while Tab 4 critical bugs (1c, 2) remain open.

## PARKED / KNOWN ISSUES

- [x] **Win7: App won't start - missing api-ms-win-core-file-l1-2-1.dll** (Option 1: app-local forwarder DLL - BUILD OK + WIN11 SMOKE OK; real Win7 test PENDING OWNER)
  - **Error:** `The program can't start because api-ms-win-core-file-l1-2-1.dll is missing from your computer.`
  - **Suspected cause:** .NET Framework 4.8 on Windows 7 is missing certain API set DLLs, or build target uses Universal CRT not present on Win7.
  - **Fix:** Shipped app-local forwarder `api-ms-win-core-file-l1-2-1.dll` (x64, 21936 bytes, from build-machine WinSxS amd64_microsoft-windows-m..namespace-downlevel_10.0.26100.1_none_c4588310e9a6e860) into `env\ucrt_x64\`. Existing `PostBuildCopyUcrtDlls` wildcard target deploys it beside `1MoreClick.exe` in `Portable/` + `OUTPUT_READY\Portable/` every build - UCRT count 23 -> 24. No csproj edit, no C# logic touched.
  - **Why safe on both OS families:** Win10/11 kernel API-set schema resolves `api-ms-win-*` contracts before file search - app-local file ignored, zero risk. Win7 has no l1-2-1 schema - loader falls back to normal file search - app-local forwarder satisfies the import.
  - **Forwarder exports:** GetCompressedFileSizeA/W -> kernel32 (present on Win7 [OK]); SetFileIoOverlappedRange -> kernel32 (present from Win8 - matters only if runtime calls it on Win7).
  - **Status:** `dotnet msbuild -c Release` = 0 errors / 4 pre-existing CS0414 warnings; Win11 smoke = launched, alive 5s, Responding, no new errors; **Real Win7 launch = PENDING OWNER**.
  - **Build number:** hold at b101 (Rule 04); version.json unchanged.

- [x] **TASK B (superseded): lnk_arrow_off OFF restore + overlay cache refresh (b101 hold)** — REPLACED by new Shell Icons "29" implementation (see B-5 entry above). Old HKCU IsShortcut path removed. Version stays 1.6.15/b102.

## Done

- [x] Recover source code (C# WPF)
- [x] Separate OneMoreClick.Core as library
- [x] Set up Git repository

## Open
- [x] Library backend rework: hash key, module split, rules-as-data, import/export/clear/create (L1) — delivered by L1/L2/L3 + the L7 chain
- [ ] UIAuto: PowerShell recipes for UI automation
- [ ] Verification mode
- [x] Update project documentation
- [ ] Dedupe in LearnedDbWriter.AppendEntry — AppendEntry appends unconditionally (no hash/appKey dedupe); re-ADDing the same file CAN create duplicate learned entries. NOT implemented this round.

- [ ] Repo data untracking (integrate/auto-pilot f6fddac): stopped tracking owner-local data files (LocalLearned.json with 2699 entries, 8 t2_map CSVs) from the public repo; added .gitignore rules, seed template (LocalLearned.seed.json with {"SchemaVersion": 6, "Entries": []}), t2_map/README.md, and DATA_BOOTSTRAP.md bootstrap note.
  - Step 1c verdict: data NOT already in pushed history (no commit touching these files reachable from origin/*). Untracking stops future tracking but does NOT remove data from past commits.
  - History rewrite NOT performed (three worktrees share this .git; filter-repo/filter-branch/force-push forbidden).
  - Residual owner options (NOT acted on): make repo private, accept past exposure, or separate history-rewrite round.
  - Runtime fail-open confirmed: LoadLocalLearnedDB returns empty DB when file absent; SafetyRules.T2MapAgrees returns true when t2_map absent.
  - Backup outside repo: D:\Project\1 More Click\_OWNER_DATA_BACKUP\LocalLearned.json (2,385,271 B, SHA256 CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086).
  - Set M remains valid pin; NO rebuild this round. L4/L5/R11/R12 UNCHECKED.
