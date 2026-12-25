# CHANGELOG — 1MoreClick
### [UNRELEASED] - Merge-branch commits since R5 + current round (integrate/auto-pilot)
- L-retrack (this round): reverse L-untrack (f6fddac); re-track owner data as public template; drop redundant seed; restore parity gate.
  * Re-tracked 9 data paths (bytes unchanged): src/1MoreClick.App/Data/LocalLearned.json (2699 entries, SchemaVersion 6, 2,385,271 B, SHA256 CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086) and 8 t2_map CSVs under src/1MoreClick.App/Data/t2_map/ and env/t2_map/ (identical hashes in both locations).
  * Deleted src/1MoreClick.App/Data/LocalLearned.seed.json (empty schema {\"SchemaVersion\": 6, \"Entries\": []}). The parity script globs Data\*.json, so the seed inflated the expected count to 14 files / 28 checks (2 MISSING). Removing it returns the gate to 13 files / 26 checks PASSED.
  * Removed the three L-untrack .gitignore rules (src/1MoreClick.App/Data/LocalLearned.json, src/1MoreClick.App/Data/t2_map/*.csv, env/t2_map/*.csv) and their comment header.
  * Rewrote src/1MoreClick.App/Data/t2_map/README.md: CSVs documented as included template data; filename pattern t2map_<scope>_<yyMMdd>_<HHmmss>.csv (Buddhist-era date); app vs full scope; SafetyRules.T2MapAgrees fail-open.
  * Rewrote DATA_BOOTSTRAP.md: documents each tracked data file (SwitchRules / SilentSwitchDB / ChocolateySwitchDB / LocalLearned / t2_map); LocalLearned.json entries shipped with Verified=false (resolve by NAME until verification pass); Clear button on extras tab or manual {\"SchemaVersion\": 6, \"Entries\": []} for empty learned DB; owner backup location outside repo.
  * Owner decision (EXPLICIT, overrides earlier privacy concern): owner reviewed contents (2699 installer entries, t2_map inventory, filenames including \"Password Recovery\" / \"Crack\") and judged them non-sensitive; published as public reference template. Future sessions must NOT untrack these files again without a new owner decision.
  * Data already present in pushed branch history (commits before f6fddac); re-tracking changes nothing about exposure. No history rewrite performed (three worktrees share this .git).
  * NO rebuild this round; Set M remains the valid pin and R11 target: exe 8ADC991608E07EDBF9C03014F12B662429E79E2537D775F94729C826F00427A3 (3,036,160 B); Core.dll B55C7FC09CBCB47132FC1083D8EA4D7AA2035083C5A366E06843534AC584F881 (136,192 B).
  * Gates restored: TEST GATES PASSED (529: SwitchResolverTests 209, ColumnLayoutTests 87, InstallerSafetyTests 59, LayoutStoreTests 63, D2LearnLoopTests 68, SwitchDbManagerTests 43, FAIL=0); encoding 96/10/119 PASSED; deploy parity 13x2=26 PASSED. L4/L5/R11/R12 UNCHECKED.
- repo-data-untrack (this round): stop tracking owner-local data files; add ignore rules, seed template and bootstrap note (f6fddac).
  * Untracked (git rm --cached, working tree untouched): src/1MoreClick.App/Data/LocalLearned.json (2699 owner entries, SchemaVersion 6, 2,385,271 B, SHA256 CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086) and 8 t2_map CSVs under src/1MoreClick.App/Data/t2_map/ and env/t2_map/ (owner app inventory, identical hashes in both locations).
  * Step 1c verdict: NOT already in pushed history for any file — no commit touching these files is reachable from origin/main, origin/main.Id_5a0000000000401, or origin/main.Id_5a0000000000403. Untracking stops future tracking but does NOT remove the data from past commits.
  * History rewrite deliberately NOT performed: this .git is shared by three worktrees (wt-merge, wt-auto-pilot, main). filter-repo/filter-branch/force-push are forbidden.
  * Residual options for the owner (NOT acted on): make the repo private, accept past exposure, or a separate carefully-planned history-rewrite round.
  * Added .gitignore rules: src/1MoreClick.App/Data/LocalLearned.json, src/1MoreClick.App/Data/t2_map/*.csv, env/t2_map/*.csv.
  * Added seed template: src/1MoreClick.App/Data/LocalLearned.seed.json = {"SchemaVersion": 6, "Entries": []} (schema skeleton, no entries).
  * Added src/1MoreClick.App/Data/t2_map/README.md (expected t2map_*.csv filename pattern; owner-local; not shipped).
  * Added DATA_BOOTSTRAP.md at repo root (bootstrap procedure, fail-open runtime behaviour, backup location outside repo).
  * Owner-data backup (OUTSIDE repo): D:\Project\1 More Click\_OWNER_DATA_BACKUP\LocalLearned.json (2,385,271 B, SHA256 CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086) and LocalLearned.deployed.json (identical).
  * Runtime behaviour when absent: LoadLocalLearnedDB returns empty DB (fail-open); SafetyRules.T2MapAgrees returns true (fail-open). SwitchRules.json, SilentSwitchDB.json, ChocolateySwitchDB.json remain tracked.
  * Set M remains the valid pin: exe 8ADC991608E07EDBF9C03014F12B662429E79E2537D775F94729C826F00427A3 (3,036,160 B); Core.dll B55C7FC09CBCB47132FC1083D8EA4D7AA2035083C5A366E06843534AC584F881 (136,192 B). NO rebuild this round. L4/L5/R11/R12 UNCHECKED.
- L-final (this round): harden learn-loop UI marshals so a row-update failure cannot close the app (503ca67).
  * Marshal try/catch on both paths (success + error) in ForegroundTab.Add_Click learn loop (ForegroundTab.xaml.cs). Each Dispatcher.BeginInvoke lambda body is wrapped in try { ... } catch (Exception ex) { ... } emitting [LEARN] file=<name> match=marshal-error reason=<ex.Message> via Log(...), with the Log call guarded by a nested try { } catch { } that swallows — a failing logger can never crash the UI thread. Comment added: marshalled code runs on the UI thread so Log() (which writes LogText directly) is safe there; a failure while updating the row must degrade to a log line, never close the app.
  * Pragma verdict: (iii) correctly placed. Build evidence: without the #pragma, CS4014 is emitted at ForegroundTab.xaml.cs lines 1722 and 1744 (the two Dispatcher.BeginInvoke calls) because DispatcherOperation is awaitable in net48. With #pragma warning disable/restore CS4014 retained around both marshals, the Release build shows exactly the 6 pre-existing warnings (3 unique x 2 projects: CS0618 FormattedText, CS0414 _hasAppliedHEADSHOT, CS0414 _isCustom), zero CS4014. No test counts changed: SwitchResolverTests 209, ColumnLayoutTests 87, InstallerSafetyTests 59, LayoutStoreTests 63, D2LearnLoopTests 68, SwitchDbManagerTests 43 (total 529).
  * API break (recorded, not fixed): LearnedDbWriter.AppendEntry changed from static bool to static async Task<bool> as of L7-fix-c (src/OneMoreClick.Core/Services/SwitchLibrary/SwitchResolver.cs). Updated call sites: SwitchResolver.ResolveWithHashAsync step 6 (awaits it) and LearnedDbWriterTests (.Result x3). Callers must await it.
  * appKey limitation (recorded, not fixed): learn-loop write-back stores AppKey = string.Empty because FgFileVm does not track it. Hash lookup (step 1) unaffected; learned-name lookup (step 3) weakened. TODO: track appKey on the VM — NOT implemented this round.
  * Step 1b dedupe finding: LearnedDbWriter.AppendEntry does NOT dedupe by hash/appKey before db.Entries.Add(entry) — it appends unconditionally (SwitchResolver.cs line 691). Re-ADDing the same file CAN create duplicate learned entries. TODO: add dedupe — NOT implemented this round.
  * Owner deferral (recorded, not acted): START-button logic will be redesigned by the owner in a later round. ProcessHelper.RunInstaller consolidation (capability parity for .msp/.msu/.msix on the legacy START path) is DEFERRED and folds into that future round. The legacy path is already safety-gated via SwitchPolicy.IsRunnable since L7-safety-fix-2, so the deferral opens no safety hole. ProcessHelper.cs untouched.
  * Set M pinned (FINAL — R11 target): exe 8ADC991608E07EDBF9C03014F12B662429E79E2537D775F94729C826F00427A3 (3,036,160 B); Core.dll B55C7FC09CBCB47132FC1083D8EA4D7AA2035083C5A366E06843534AC584F881 (136,192 B) identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe 18.9.11, /p:Configuration=Release /t:Restore;Rebuild, sequential one project per command (Core → App → six test csproj). Set L is INVALID; R11 must run on Set M; any later rebuild requires re-pinning. Data JSON + t2_map CSV hashes byte-for-byte unchanged vs baseline. LocalLearned.json Entries 2699, SchemaVersion 6. NO installer executed. L4/L5 untouched; R11/R12 not run.
  * Working-tree proposal (document only, do NOT act): Portable/1MoreClick.exe and OUTPUT_READY/Portable/1MoreClick.exe are tracked binaries, so every rebuild leaves them modified; tests/unit/sr_out.txt and wt-merge.code-workspace are untracked. Two options for R12: (1) commit the deployed binaries as release artifacts, OR (2) untrack them and add ignore rules. Owner decides. Change nothing now.
- L7-fix-c (this round): wire the L2 hash-keyed learn loop into the ADD path — SwitchResolver.ResolveWithHashAsync now has a real call site (77d9f6b), SwitchHashCache gets populated on ADD (Rebuild Hash Cache button now has real effect), learned entries written back to LocalLearned.json with Verified=false (L4 still owns verification; Verified=true remains L4-only; SchemaVersion locked at 6).
  * Core single-writer guard: LearnedDbWriter.AppendEntry (src/OneMoreClick.Core/Services\SwitchLibrary\SwitchResolver.cs) gained one private static SemaphoreSlim(1,1); the existing atomic .tmp + replace write sequence now runs inside await _writeLock.WaitAsync().ConfigureAwait(false) / finally { _writeLock.Release(); }; .tmp + replace behaviour byte-identical; all learned-DB writes single-writer serialized. AppendEntry is now async Task<bool>; its ResolveWithHashAsync step-6 call site updated to await.
  * ADD-path learn loop (ForegroundTab.xaml.cs, Add_Click): background Task.Run enqueued per added item; Add_Click returns immediately after enqueuing. SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules) gates first — blocked buckets skip hashing, the resolver call, and write-back entirely. Otherwise the loop acquires one shared static SemaphoreSlim(2,2) (max 2 concurrent full-file SHA256), calls SwitchResolver.ResolveWithHashAsync(vm.Name, vm.FullPath, appKey=string.Empty, tier key via SwitchPolicy.BucketToTierKey, _switchDb, _switchRules, _localLearnedJsonPath = Data\LocalLearned.json next to the exe, log=null), releases the semaphore, then marshals via Dispatcher.BeginInvoke to update ONLY vm.Switch (only when result.Switch non-empty — never wipes a good sync result), vm.Status = "known", and the new vm.ResolvedFamily field — only when result.MatchSource != "none". No row rebuild, no Safety chip touch, no re-sort. One marshalled log line: [LEARN] file=<name> match=<matchSource> switch=<value-or-dash> family=<family-or-dash>.
  * Tests: tests/unit/D2LearnLoopTests.cs added (T1 blocked bucket — bytes unchanged, no switch; T2 write-back serialization — 4 concurrent calls vs ONE temp learned-DB JSON -> valid JSON, SchemaVersion 6, exactly 4 entries, no lost writes/corruption; T3 identical SHA256 on double-hash, no hit counter API; T4 Clear() then re-hash identical). Hooked into D2LookupOrderTests.Main(); include added to the existing csproj (no new csproj). LearnedDbWriterTests.cs updated for async signature (.Result x3). D2LearnLoopTests: 68 (40 + 28); SwitchResolverTests unchanged at 209.
  * Set L pinned (Set K INVALID after this rebuild): exe 0F9AA6400C19E1F7797782A0310CE05F1B8405FB3433C4D7108F89773F7AAAA3 (3,035,648 B) at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\; Core.dll B90216A67DC8596863F94F6B80DA8C4C8A05CFC3D776E6C9614E311F227F4FA9 (136,192 B) identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe 18.9.11, /p:Configuration=Release /t:Restore;Rebuild, sequential one project per command. R11 must run on Set L; re-pin after any later rebuild. L4/L5 untouched; R11/R12 not run.
  * Data JSON + t2_map CSV hashes byte-for-byte unchanged vs baseline: SwitchRules.json 490952496ECB769CCDACBD189D5AF51A0BD78765218AB4A66294FD14957EE066 (1,002 B); LocalLearned.json CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086 (2,385,271 B, Entries 2699, SchemaVersion 6); SilentSwitchDB.json D3D1ADC4F6A761B831ED1B4B086FBE8EC2DE5FDF0F7539DCB5E257F46993A4F1 (684 B); ChocolateySwitchDB.json DF81502FE140E205BE32E6D45FE8B7761B3FB78289A48460F265EE116A6BEFEF (68,928 B); all 4 t2_map CSVs unchanged. NO installer executed; LocalLearned.json bytes unchanged.
  * Gates: MSBuild Release Rebuild 0 errors (App: 6 pre-existing warning lines, 3 unique x 2 projects, unchanged; ColumnLayoutTests: 1 CS0219); TEST GATES: PASSED (SwitchResolverTests 209, ColumnLayoutTests 87, InstallerSafetyTests 59, LayoutStoreTests 63, D2LearnLoopTests 68, SwitchDbManagerTests 43); deploy parity 13x2=26 PASSED; encoding gate PASSED (96 under src/, 10 under tests/unit/).
  * Owner observations captured (popup/dialog restyling DEFERRED by owner — ModernPopup untouched): Clear confirmation dialog (R11-e partial); "Hash cache cleared" popup (R11-f partial); mixed EN/TH popup language deferred. R11-f revised: cache now populated on ADD, so after Rebuild Hash the NEXT ADD recomputes SHA256 (brief delay on large files expected). Added [ ] R11-n: re-ADD a file absent from any DB — second ADD must resolve from hash cache / learned entry (log shows [LEARN] with non-none match).
- L-mojibake (this round): eradicated five strict-mode mojibake findings, removed one BOM blocking the scripts gate, made strict mojibake detection the DEFAULT.
  * Five locations, all containing C1 control U+0086 (byte pattern E0 B9 82 C2 86 E2 80 99 = UTF-8 arrow `→` U+2192 misdecoded through the Thai Windows code page cp874, yielding U+0E42 U+0086 U+2019):
    1. src/1MoreClick.App/Views/BackgroundCfgTab.Apply.Explorer.cs — 2 hits, line 379 (comment `//`)
    2. src/1MoreClick.App/Views/BackgroundCfgTab.Apply.Security.cs — 13 hits, lines 61, 88, 145, 308, 491, 494 (2x), 496, 500, 562, 570, 585, 607 (comments `//`/`///` and inline comment + log-message strings)
    3. src/1MoreClick.App/Views/BackgroundCfgTab.Apply.Uac.cs — 4 hits, lines 54 (2x), 136, 137 (comments `//` and inline comment)
    4. src/1MoreClick.App/Views/ForegroundTab.xaml.cs — 4 hits, lines 290, 1420 (comments `//`), 1542, 1696 (log-message strings)
    5. src/1MoreClick.App/Views/StartupTab.xaml — 7 hits, lines 93 (visible XML text), 96, 102, 159 (2x), 398, 399 (XML comments `<!-- -->`)
  * Every occurrence replaced with ASCII `->` (bytes 2D 3E) via byte-level script — zero bytes changed apart from the mojibake sequence itself. Post-fix scan: ZERO hits in all five files.
  * Scope: comment-only edits per owner approval A (comment-only edits permitted in BackgroundCfgTab.Apply.Explorer.cs / .Security.cs / .Uac.cs; ForegroundTab.xaml.cs and StartupTab.xaml also covered). No logic line, no behavior-affecting string literal, no formatting, no reordering.
  * scripts/ReplaceTool/Program.cs: stripped leading 3-byte UTF-8 BOM (EF BB BF). File length 6,525 → 6,522 bytes; content bytes otherwise identical. check-encoding.ps1 -TargetDir scripts now PASSES (119 files).
  * scripts/check-encoding.ps1: strict mojibake detection (C1 controls U+0080-U+009F, U+2018/U+2019 in redFlags, Thai-to-C1 adjacency within 3-char window) is now UNCONDITIONAL. `-StrictMojibake` switch retained as a documented no-op for backwards compatibility (`# retained for backwards compatibility; strict checks are now always on`). Script is PURE ASCII (all bytes 0x00-0x7F), no BOM.
  * Encoding gates: check-encoding.ps1 -TargetDir src → PASSED (96 files, exit 0); -TargetDir src -StrictMojibake → PASSED (identical, no-op switch); -TargetDir tests/unit → PASSED (9 files); -TargetDir scripts → PASSED (119 files).
  * Extras tab visual confirmation (owner screenshot): tab label visible in the tab bar as the 6th tab after `auto_pilot`; the four buttons render with labels `Import DB / Export DB / Clear / Rebuild Hash`; the four Thai description lines render without mojibake. Remaining R11-m behavioural checks (popups, Clear confirmation) are still owner-gated.
  * Set K pinned (replaces Set J which is INVALID after this rebuild):
    - 1MoreClick.exe: 015B95854E036D09BFC4B9B9B9A0F895F2E9A640FD17B5B7DDF9DBD3F3C77904 (3,033,088 B) — identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\
    - OneMoreClick.Core.dll: 22C56E249516C3B0BAA8EB6EE9C003A3F2C09362B9E445C821178B1B71D08927 (135,168 B) — identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\
    - Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild; builds sequential, one project per command (Core → App → six test csproj).
    - R11 must run on Set K; any later rebuild requires re-pinning. L4/L5 untouched; R11/R12 not run.
  * Data JSON + t2_map CSV hashes byte-for-byte unchanged vs pre-edit baseline: SwitchRules.json 490952496ECB769CCDACBD189D5AF51A0BD78765218AB4A66294FD14957EE066 (1,002 B); LocalLearned.json CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086 (2,385,271 B); SilentSwitchDB.json D3D1ADC4F6A761B831ED1B4B086FBE8EC2DE5FDF0F7539DCB5E257F46993A4F1 (684 B); ChocolateySwitchDB.json DF81502FE140E205BE32E6D45FE8B7761B3FB78289A48460F265EE116A6BEFEF (68,928 B); all 4 t2_map CSVs unchanged. NO installer executed; LocalLearned.json bytes unchanged.
  * Build gates: MSBuild Release Rebuild 0 errors (App: 6 pre-existing warning lines, 3 unique x 2 projects, unchanged); TEST GATES: PASSED (SwitchResolverTests 209, ColumnLayoutTests 87, InstallerSafetyTests 59, LayoutStoreTests 63, D2LearnLoopTests 40, SwitchDbManagerTests 43); deploy parity 13x2=26 checks PASSED.
- L-harden (this round): scripts-only gate hardening — no rebuild, Set G unchanged.
  * scripts/run-test-gates.ps1: V4 now fail-closed — a suite passes only when exitCode=0 AND zero [FAIL] lines AND at least one [PASS]/[FAIL] line AND no summary/count disagreement. Added `-ExeDir` param for negative testing (V2 still checks five real Core.dll locations). Counting trim-tolerant (StartsWith ordinal) so indented `[PASS]`/`[FAIL]` lines are counted. Cross-checks suite stdout summary (`ALL PASS`, `FAILURES`, `Fails: n`) against line counts. Proven fail-closed: T1 ([FAIL]+exit0 → exit1, reason "reported 1 [FAIL] lines"), T2 (no output+exit0 → exit1, reason "produced no [PASS]/[FAIL] lines"), T3 (indented `[PASS]` lines counted correctly, gate PASSED). Real gate: SwitchResolverTests 175, ColumnLayoutTests 87, InstallerSafetyTests 59, LayoutStoreTests 63, D2LearnLoopTests 40, SwitchDbManagerTests 43 (total 467), TEST GATES: PASSED.
  * scripts/check-encoding.ps1: G2 — `.ps1` added to extension filter (119 scannable files under scripts/, previously 8 .cs only). G1 — `-StrictMojibake` switch added as OPT-IN; default mode bit-for-bit unchanged. Strict mode additionally flags C1 controls (U+0080-U+009F), adds U+2018/U+2019 to redFlags, widens Thai adjacency to C1 controls. Default mode: 93 files clean under src/. Strict mode: 5 pre-existing mojibake found (BackgroundCfgTab.Apply.Explorer.cs, .Security.cs, .Uac.cs, ForegroundTab.xaml.cs line 290, StartupTab.xaml) — all U+0086 C1 control, NOT fixed this round.
  * Known issue (NOT fixed): `[SAVE] session` separator in `ForegroundTab.xaml.cs` line 290 is U+0E42 U+0086 U+2019 (bytes E0 B9 82 C2 86 E2 80 99). Detected only by `-StrictMojibake`. TODO: fix separator, then make `-StrictMojibake` default.
  * TEST GATE PROCEDURE updated: builds MUST be sequential, one project per command, never parallel (MSB3026 file-lock retry on OneMoreClick.Core.dll from parallel test project builds in L7-safety-fix-2 round — build-infrastructure warning, NOT pre-existing source warning).
- 7c5e7cf fix(safety): L7-safety-fix-2 — close legacy run-path execution-gate gap; unify all execution filters on SwitchPolicy.IsRunnable; pin Set G.
   * The legacy run path (RunQueueAsync / Start_Click) was left on the string-label filter `vm.SafetyLabel != "? Unknown"` by the previous round's scope (which covered only RabbitRun_Click and SnailTurbo_Click). A DANGER-classified item carrying a switch/Args could still launch through it. Reachability verdict: YES — Start_Click => RunQueueAsync(false) is wired to Screen 1 `EmptyStartBtn` (`Click="Start_Click"`), so the legacy START path is reachable from the current UI.
   * Completeness: the only execution-filter sites are the `execSet` constructions — RabbitRun_Click (`!SwitchPolicy.IsBlockedByTier(vm.SafetyBucket, _switchRules)`, already enum), SnailTurbo_Click (same, already enum), RunQueueAsync (`vm.SafetyLabel != "? Unknown"`, was string — now enum). All three now use `SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules)`; Start_Click delegates to RunQueueAsync. Suspicious refusal blocks (`vm.SafetyLabel == "⛔ Suspicious"`) and all log formats (`[SAFETY] RUN execution set=...`, `[SYSTEM] Queue finished...`) unchanged. No other run path exists: `ExecutionEngine.RunQueue` and `ProcessHelper.RunInstaller` are untouched.
   * New Core predicate `SwitchPolicy.IsRunnable(SafetyBucket bucket, SwitchRules rules, string appKey = null)` returns `!IsBlockedByTier(bucket, rules, appKey)` — the single named predicate shared by every run path; fail-closed; the only additive member in SwitchPolicy.cs.
   * Behaviour identical: `IsRunnable(bucket, rules) == !IsBlockedByTier(bucket, rules)`. `ScriptUnverified` remains runnable (owner-approved exec gate [App, ScriptUnverified]); `Danger`/`RiskTool`/`SkipSuspect`/`SfxExtract` stay blocked.
   * SwitchResolverTests 143 -> 175 (+32 IsRunnable assertions); `InstallerSafetyTests` preserved 59 PASS / 0 FAIL; all six suites PASS; TEST GATES PASSED.
   * App Release build warnings: 3 unique x 2 projects = 6 lines (CS0618 FormattedText, CS0414 _hasAppliedHEADSHOT/_isCustom), all pre-existing, none from this change.
   * Set G pinned: exe C62543532029ABEA76A4DA6882CD8F1D88A2AC89A39ABD7BDFE78B1A13C2EFD5 (3,030,528 B); Core.dll DABF27D75E1623365C7D22B33D8B276B2ECE173B5F775CE6361CD6031F1BBC6F (133,632 B), identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\. Set F (exe 9829413D..., Core 34DDE051...) is INVALID; R11 must run on Set G; any later rebuild requires re-pinning. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild.
   * Data JSON + t2_map CSV hashes byte-for-byte unchanged vs pre-edit baseline. NO installer executed; LocalLearned.json unchanged. L4/L5 untouched; R11/R12 not run.
- L7-ext-map (this round): resolve non-PE installer containers (MSI/MSP/MSU/MSIX/MSIXBUNDLE/APPX/APPXBUNDLE) at ADD without a DB entry, by verifying container magic at offset 0 together with the extension, then reading the switch from SwitchRules.json only.
  * New Core service OneMoreClick.Core.Services.SwitchLibrary.ContainerFamilyDetector (pure static: no process launch, no writes, no registry; net48-safe; UTF-8 without BOM; ASCII-only comments): .msi/.msp require OLE magic D0 CF 11 E0 A1 B1 1A E1 -> key msi/msp; .msu requires CAB magic MSCF (4D 53 43 46) -> key msu; .msix/.msixbundle/.appx/.appxbundle require PK ZIP magic 50 4B 03 04 AND the ASCII literal [Content_Types].xml within the first 65,536 bytes -> key = extension without dot, except .appxbundle aliases to msixbundle (locked SwitchRules.json has no appxbundle key; both install with Add-AppxPackage). Extension/magic disagreement => null (fail closed; never guess from extension alone); any I/O error => null. Reads at most 8 bytes for OLE/CAB and 65,536 bytes for OPC. Container magic + extension is the signature; no guessing.
  * Wired into ForegroundTab.ResolveSwitch fallback (minimal diff): after the tier gate and after the DB lookup returns no switch, before PureBinaryFamilyDetector.Detect; non-null container key => switch read from _switchRules.FamilySwitches only (null/empty value => no switch, logged), matchSource="container", family=key; null container key falls through to the unchanged PE path. Tier gate, DB lookup order, and SwitchPolicy.cs untouched.
  * SwitchResolverTests: 23 new checks (175 -> 198), all PASS; InstallerSafetyTests preserved 59 PASS / 0 FAIL; all six suites PASS; TEST GATES: PASSED.
  * Set H pinned (Set G INVALID after this rebuild): exe 9347122BE6C74D430565FAFF1B3180F1E0AD426320EC4C73E66D69EAFB74ACA8 (3,031,040 B); Core.dll 0F775F1FAEC911811857BF11BFA071B6A9EBBCE51133E6C329814C5717349D01 (135,168 B; identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\). R11 must run on Set H; any later rebuild requires re-pinning. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild; builds sequential, one project per command (Core -> App -> six test csproj).
  * Data JSON + t2_map CSV hashes byte-for-byte unchanged vs pre-edit baseline. NO installer executed; LocalLearned.json unchanged. L4/L5 untouched; R11/R12 not run. NO mojibake fixed; encoding gate unchanged (strict mode remains opt-in).
- 5d16152 feat(lib): L2 hash-keyed learn loop, runtime family detector, atomic write-back — D1 SHA256 hash cache (path+size+mtime, background task <200ms UI block), D2 6-step lookup order (hash > curated > learned-name > runtime-detect > rules > write-back Verified=false), D3 pure binary signature detector (NSIS/Inno/RAR4/RAR5/7z/WiX/InstallShield full-match only, null when no match), D4 atomic .tmp write-back + unit tests (SwitchHashCacheTests, PureBinaryFamilyDetectorTests, LearnedDbWriterTests, D2LookupOrderTests all PASS)
- 007169d fix(ui): button enabled-state visual truth + state matrix log (A5)
- 17e338a fix(ui): toolbar parity, disabled cursor, REMOVE arrow direction, log line formats (A6/A10/A12/A13)
- 2a6281f fix(ui): selectable foreground log; drop cancelled disabled-cursor setter (A14/A10)
- c02e791 feat(switch): ship silent-switch library + exact-name lookup at ADD + rule A skip
- e2875e4 fix(switch): deploy library into Data subfolder matching loader path; compute SwitchDB counts
- fix(run): lock action bar before first launch; runtime test counts; parity wording; docs (this round)
- a94d880 fix(run): lock action bar before first launch; runtime test counts; parity wording; docs (R10/A11)
- e3009b1a681cf9555d1abdf7c4c2ea3a68c7f471 feat(lib): L1 t2map into source tree, schema v6, rules-as-data, risk-tier enforcement
- Note: L-plan (L1 closure, L2 hash-keyed learn loop, L3 db management) continues in a separate session; R-track closed at R10.
- f854537084c60c391428a8a210b63feab0db9ebf fix(run): route msi/msp/msu/msix through host executables (L7-fix-a). RealProcessLauncher.Launch passed installer paths directly as ProcessStartInfo.FileName with UseShellExecute=false, so .msi launch threw Win32Exception and ExitCode was -1 (observed: Intel Data Center Diagnostic Tool 6.21.msi /qn /norestart). New pure helper InstallerLaunchRouter (OneMoreClick.Core.Services.SwitchLibrary; Build constructs a command spec only, never launches, no I/O): msi/msp -> msiexec.exe /i "<path>" [switch]; msu -> wusa.exe "<path>" [(wusa) host token stripped]; msix/msixbundle/appx -> powershell.exe Add-AppxPackage -Path '<path>' (single quotes doubled); exe/other pass-through. UseShellExecute=false always; ordinal case-insensitive extension match; paths always double-quoted; duplicate /i suppressed. Wired into RealProcessLauncher.Launch (ForegroundTab.xaml.cs); exit-code/timeout/kill/catch contract unchanged. SwitchResolverTests +13 command-string checks -> 55 PASS / 0 FAIL (was 42); no Process.Start, no real installer touched. ProcessHelper.RunInstaller deliberately NOT touched (duplicate routing remains; consolidation queued for a later round).
- f854537084c60c391428a8a210b63feab0db9ebf docs: evidence verdicts + Set D pin. 1A string scan of deployed binaries (UTF-16LE at offset 0 and 1 plus Latin-1, case-insensitive): 9 of 10 target literals found in the exe (4 only at odd byte offsets, missed by the earlier offset-0-only scan); W2-installer-ext found in Core.dll -> "exe built from a different source state" claim REJECTED. 1B: 102 .cs total under src\, 77 excluding generated obj\ bin\ files (25 generated files fully explain the delta); encoding gate's 91 matches neither count. Set D pinned: exe 5010862780553723E93CB58D04A09BA19DA3F952766B5BDC6AA8552A081C1630 (3,029,504 B); Core.dll 213DA5BE4643DFAAF597D1E9ADAB554637F7B7B389C59BB8BE7BD0FAA7AAEB10 (132,608 B; identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\). Set C is now INVALID (Core changed); R11 must run on Set D; any later rebuild invalidates Set D and requires re-pinning. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild. InstallerFamilyDetector.CandidateArgs vs SwitchRules.json disagreement (7zsfx/winrarsfx/installshield/ghost) flagged for L7-fix-b. L4/L5/R11/R12 not run.
- e1e636cfa76a6c6b816d6bc1bea68b187265c92a fix(run): correct msix quoting and msiexec /i token handling (L7-fix-a2). Defect 1: stray single quote in .msix/.msixbundle/.appx branch produced `Add-AppxPackage -Path 'C:\x.appx''"` (unterminated PowerShell string); fixed closing append to emit only `"`. Defect 2: `/i` detection was a substring search matching `/install`/`/quiet`; replaced with whitespace token-boundary check (OrdinalIgnoreCase). Defect 3: when switch already contains `/i`, the code prepended the path yielding malformed `msiexec.exe "<path>" /i "<other>" /qn`; now emits `msiexec.exe <sw>` verbatim (caller supplied complete command line). Previous 13 tests missed defect 1 because they only checked substrings, not apostrophe parity/termination. Added 22 assertions: msix quoting (even `'`, ends with `"`, no `''"`, `-Path '` once), O'Brien.appx doubled-quote parity, `-Force` inside quotes, exactly one `/i` token, `/i` injected for `/install`/`/quiet` (not substring), switch-has-/i pass-through. SwitchResolverTests: 55 -> 77 checks.
- fa5b7dde9ac98f401e93b940e022f574e66e874d fix(lib): resolve silent switch from binary signature at ADD via SwitchRules; overlay MAX (L7-fix-b). PureBinaryFamilyDetector: overlayStart now uses running MAX of (PointerToRawData + SizeOfRawData) across ALL sections (not last-in-table-order), clamped to [0, fileLength]; WiX short-circuit and signature check order unchanged. ForegroundTab: ADD fallback wired into ResolveSwitch — DB lookup FIRST; only when no switch from DB and full path available: tier gate (SafetyBucket->TierRules; blocked=>no switch, never bypassed), PureBinaryFamilyDetector.Detect, family->SwitchRules.json key mapping (NSIS->nsis, Inno->inno, WiX->wix, InstallShield->installshield, 7zSFX/SFX-RAR4/SFX-RAR5->7zsfx/winrarsfx, unknown/null=>none), read switch from SwitchRules only (never hardcoded; null value=>no switch). matchSource="runtime" (new distinct label). InstallShield: JSON value null -> InstallShieldPolicy.UnknownSwitch (null at ADD time, no subtype evidence). SFX-EXTRACT with empty SfxRepackAppKeys => blocked. FORBIDDEN: never read InstallerFamilyDetector.FamilyTable/CandidateArgs/FamilyCandidateArgs (those disagree with locked SwitchRules.json: 7zsfx=-y, winrarsfx=-s, installshield=/s /v"\qn" malformed, ghost family absent from JSON). InstallerDiscovery.Status: DEFERRED — SwitchRules not reachable in static ScanFolder without changing public signature; left untouched. ResolveWithHashAsync: STILL not wired (0 call sites); SwitchHashCache never populated; Rebuild Hash Cache button remains no-op until L7-fix-c. Set E pinned: exe 8641BC361690D0401469F6AF0F27984D79E29D2C0D9D6876221F9809EED50DB0 (3,031,040 B); Core.dll 46B981BC889BC6F1E2B0B1F426EDA0D6A77F53CDDC412CFB1E7424F85A3B9792 (132,608 B; identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\). Set D is now INVALID; R11 must run on Set E; any later rebuild invalidates Set E and requires re-pinning. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild. L4/L5/R11/R12 not run. No installer executed. LocalLearned.json bytes unchanged.

- fix(safety): L7-safety-fix — tier-gate bypass fix on all switch-resolution paths, fail-closed policy, detector-family mapping verdict, pin Set F (commit 06c4325).
   * CONFIRMED hole: all three bypass paths — (PATH A) EntryToVm resolved with SafetyBucket.Unknown before CreateRowVm classified; (PATH B) imported .1mt switch never gated; (PATH C) tier gate lived only inside the DB-fallback branch. "DANGER never runnable" was NOT upheld end-to-end before this commit.
   * Mapping verdict: REJECTED — MapDetectorFamilyToRuleKey switch labels already match PureBinaryFamilyDetector output exactly (NSIS/Inno/WiX/InstallShield/7zSFX/SFX-RAR4/SFX-RAR5); no case mismatch in HEAD. Hardened to ordinal case-insensitive comparison regardless.
   * Fail-closed policy (new Core SwitchPolicy): buckets that previously fell through (Unknown, NoMarker, TooSmall, ArchIncompatible, OsIncompatible, Suspicious) now yield NO switch; Component -> COMPONENT (conditional); ScriptUnverified -> OTHER (conditional) stays runnable per the owner-approved exec gate [App, ScriptUnverified].
   * Execution-side second gate in RabbitRun_Click and SnailTurbo_Click: enum-based IsBlockedByTier filter; Suspicious refusal and [SAFETY] RUN log format unchanged.
   * Bucket criteria (from SafetyRules/InstallerSafetyClassifier): Danger/RiskTool/SkipSuspect (name regex/word lists); ArchIncompatible (ARM/IA64/arm word on x86/x64 target); OsIncompatible (msu + Windows6.0/6.1/8/XP/Server2003/KB958559/KMdf-1.11 on Win11); Component (path segments e.g. redist/vcredist/packages); SfxExtract (winrarsfx/7zsfx family); TooSmall (family too-small); NoMarker (family no-marker); no byte limit implemented for TooSmall.
   * Set F pinned: exe 9829413DCB713FB0944C448AA15A5F7251CCB428C004A5EAB3935DF3C3163E4D (3,030,528 B); Core.dll 34DDE0516F739C5624A11A4C77E8868105651481E240A816333F42CBAA09AFEE (133,632 B), identical at Portable\, OUTPUT_READY\Portable\, App bin\Release\net48\net48\, Core bin\Release\net48\, tests\unit\bin\Release\net48\. Set E invalid; R11 must run on Set F; any later rebuild requires re-pinning. Builder: C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe (MSBuild 18.9.11), /p:Configuration=Release /t:Restore;Rebuild.
   * SwitchResolverTests 92 -> 143 (51 new checks); InstallerSafetyTests 59/0; all six suites PASS; TEST GATES PASSED; encoding src 93 clean, tests/unit 9 clean; deploy parity 13x2=26 checks PASSED.


### [UNRELEASED] - b110: R5 encoding gate green + docs union (integrate/auto-pilot)
- R5: Restored clean-comment versions of BackgroundCfgTab.Apply.Security.cs, .System.cs, .Explorer.cs, .Uac.cs from commit 3feb3c6; logic identical to main HEAD 63ee3a4 (0 non-comment diffs, 108 comment-only diff lines)
- Encoding gate: check-encoding.ps1 exit 0, 83 files clean UTF-8 (no BOM, no stray FEFF, no mojibake)
- R4 b3b360e: Pin visual-only + zero-sum removal (A9) — committed
- R3 ef70774: LayoutStore migration + real order persistence — committed
- R2 bfe42ba: ColumnSeparatorBrush restore + non-throwing lookup — committed
- M3a-fix2 bfe42ba: comment-clean (reverted in R5; replaced by 3feb3c6 restore) — committed
- M3a-fix 4f05fe6: normalize — committed
- M2 merge 3feb3c6: integration worktree merge complete — committed
- M1 wt commits C1-C8: auto-pilot worktree rounds — committed
- M0 inventory: baseline established — committed
- NOT owner-runtime-verified (UAC blocks agent session) — awaiting owner smoke on integration build

### [A9] fix(layout): pin becomes visual-only; drag no longer resizes other columns
- ColumnLayoutController.PinLastColumn: visual-only (returns PinResult{Applied, ModelWidth, VisualFill}); never modifies non-last columns (zero-sum downscale removed); skips on overflow (sum>=viewport, HScroll keeps reachable); never calls Record/Save; stretches last column on spare space only (render-only, model untouched)
- ColumnLayoutController.DragLastColumnLeftGripper: changes only the previous column whose right edge is dragged; last column untouched (no zero-sum compensation)
- ForegroundTab.DoLayoutPass: captures last-column model width (from LayoutStore) before visual stretch; logs [PIN] visual-fill=+Npx (model=M) / skipped reason=overflow (model=M); colActual/fit log model widths; never persists widths
- ForegroundTab.DragCompleted/Autofit: restores last column to model width before RecordLayout so stretched visual widths are never persisted to ui_layout.json; Safety keeps its set value across close/reopen and overflow
- ColumnLayoutTests: 6 new A9 cases (spare space model unchanged+visual fill, overflow model preserved, drag left gripper prev-only, no Record/Save on overflow) all PASS
- LayoutStoreTests: legacy array WITH UTF-8 BOM migrates+loads; object with non-numeric width rejected+defaults+no write-back (reason recorded); all PASS
- Gates: check-encoding exit 1 (4 pre-existing BackgroundCfgTab.Apply.* mojibake, A1/R5 — NOT fixed, NOT waived); deploy parity exit 0; MSBuild Release 0 errors; all 3 net48 test suite EXEs PASS
- Deployed: 1MoreClick.exe + OneMoreClick.Core.dll SHA256 parity Portable=OUTPUT_READY=bin/Release

### [M2] Integration worktree wt-merge created from main HEAD 63ee3a4; merge of feature/auto-pilot-r31 complete
- All gates pass (check-encoding/deploy-parity exit 0, MSBuild Release 0 errors, unit tests all PASS); ready for M3 owner smoke (NOT owner-runtime-verified, UAC blocks agent session)
- UNION: CHANGELOG/TODO/HANDOFF docs coexist; root HANDOFF.md = main's one-line pointer; wt auto-pilot timeline -> docs/HANDOFF_AUTOPILOT.md
- MAIN WINS: Services/ActionCenter/*, BackgroundCfgTab.Apply.Security.cs, BackgroundCfgTab.Apply.System.cs
- WT WINS: ForegroundTab.*, OneMoreClick.Core/*, tests/unit/*, 1MoreClick.App.csproj, scripts/check-*.ps1, env/t2_map/*.csv
- Encoding mojibake removed from CHANGELOG.md/TODO.md; src/ clean per check-encoding.ps1 exit 0


### [Merged from feature/auto-pilot-r31] Auto-Pilot timeline (rounds C1-C6 / b103-b113)
- b113: C1-C6 — encoding gate hardening, deploy parity, safety classification, layout persistence
- b112: C.6 — No column separators + checklist context menu per list
- b111: C.6 — Column hide/show parity (all columns, separate menus per list)
- b110: C.5r — C.5 visual unification REVERTED; PLIST adopts SOURCE-derived shared header style
- b109: C.5 — Column behavioral parity (SOURCE vs PLIST)
- b108: C.4b — Layout truth: persistence round-trip + separator parity
- b107: C.4 — Column runtime truth (persist + grip + double-click + scroll offset)
- b106: C.3b — Single decision path + execution gate (blocker closure)
- b105: C.3 — Safety classification truth (Safety chip never green for non-installer/disguised files)
- b104: C.2 — Deploy integrity — full output set + hash parity
- b103: C.1/C — ForegroundTab layout fixes (F2 scrollbar + F4 header, C.1 XAML Style hotfix)

### [feat/actctr-refactor-fix] - 2026-12-08: Action Center ToastEnabled + WpnUserService Fixes & M1 Quarantine/Docs Sync
- **Quarantine (`_archive/stray_cwd_incident/`):** Moved 4 stray `MAIN_OLDER` worktree files (`InstallerSafetyClassifier.cs`, `SafetyRules.cs`, `InstallerSafetyTests.cs`, `InstallerSafetyTests.csproj`) out of `src/`/`tests/` so `src/` compiles cleanly at 73 files.
- **Docs Sync:** Updated `docs/CURRENT_TASK.md`, `docs/HANDOFF.md`, `docs/04_DECISIONS.md`, `CHANGELOG.md`, `TODO.md`, and replaced root `HANDOFF.md` with a single-line pointer to `docs/HANDOFF.md`. Elevated UI smoke test remains `[ ]` pending.
- **Action Center Fixes (`30a05e2`, `9a61e53`, `f614afd`):**
  - `30a05e2`: DPAPI-encrypted unchecked `CheckSetting` blob via `GetDisableBlob()` + wrote `HideSCAHealth` across Win7/10/11.
  - `9a61e53`: Added `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\PushNotifications\ToastEnabled` read/write (1=ON, 0=OFF) for Windows Settings > System > Notifications master toggle.
  - `f614afd`: Aligned `ActionCenterStateReader.ComputeIsOn()` with `PushNotifications\ToastEnabled` (and `DisableNotificationCenter` on Win10), added running `WpnUserService*` restart in `ActionCenterShellNotifier.RefreshNotificationEngine()` so `ToastEnabled` takes effect immediately without logoff, and set `item.IsOn = authoritativeIsOn` with partial sub-write warning logging.

### [feat/actctr-refactor-fix] - 2026-11-28: Action Center Refactor, Encoding Normalization, File Modularization & Rules Consolidation
- **Action Center Refactor (`Services/ActionCenter/`):** Extracted monolithic `actctr_off` logic from `BackgroundCfgTab` into single-responsibility services (`ActionCenterService`, `ActionCenterOsRouter`, `ActionCenterPolicyStore`, `ActionCenterBlobStore`, `ActionCenterStateReader`, `ActionCenterShellNotifier`, `ActionCenterConstants`). Removed orphaned `ActionCenterHandler.cs`, `ActionCenterManager.cs`, and `SecurityMaintenanceBlobs.cs`.
- **Action Center Fixes:** Fixed `StandardCheckSubkeys` backslash format and flat `Checks` subkey enumeration in `ActionCenterBlobStore`. Preserved Windows 11 Quick Settings guard (never writes `DisableNotificationCenter=1`, deletes if present).
- **Encoding & Hygiene:** Normalized all 73 source files under `src/` to clean UTF-8 without BOM, repaired Thai mojibake, added `scripts/check-encoding.ps1` and `.gitattributes`, archived root junk into `_archive/root_junk/`, and removed duplicate stale trees.
- **View Modularization:** Split oversized `BackgroundCfgTab` partial files into focused modules (`BackgroundCfgTab.Apply.Explorer.cs`, `BackgroundCfgTab.Apply.Uac.cs`, `BackgroundCfgTab.BackupRestore.cs`, `BackgroundCfgTab.DefenderStorage.cs`).
- **Rules Consolidation:** Consolidated 16 `.clinerules/` files into 5 core documents (`00_project_map.md` .. `04_deferred_queue.md`).
- **Build & Verify:** `scripts/check-encoding.ps1` PASSED (73/73 files); MSBuild Release Rebuild 0 errors, deployed to `Portable/` and `OUTPUT_READY/Portable/`.

### [history sync from git log] - RECONSTRUCTED (2026-11-24)
- **831955c** docs: add remaining autopilot audit screenshots
- **5fd86ce** docs: Auto_Pilot status audit + automation handoff
- **0c914bd** fix(encoding): normalize all source files to UTF-8 without BOM, repair mojibake, add check-encoding.ps1 and .gitattributes
- **ea52047** chore: cleanup duplicate trees and archive root authoring junk
- **793e8ad** chore(release): deploy version.json b103 to Portable and OUTPUT_READY (branch: work/2026-10-30-stabilize)
- *Note: Entries reconstructed from `git log --oneline -20` and `git reflog -30`. No existing lines modified.*

### [UNRELEASED] — Auto_Pilot Core Library Completion (Docs-only update) — 2026-11-26

- PlistManager: Implemented .txt/.md/.1mt parsing and saving (Round 2).
- RootAnchorResolver: Implemented path composition and drive-mismatch detection (Round 3).
- InstallerDiscovery + SilentSwitchDB: Implemented read-only folder scanning and status classification (known/unknown/no-switch) (Round 4).
- ForegroundTab UI Wiring: Browse button now triggers InstallerDiscovery scan and displays results (Round 5).
- Note: GUI runtime test is deferred due to pre-existing App build errors (BackgroundCfgTab) unrelated to this work. All Core unit tests pass (PLIST 20/20, ANCHOR 20/20, DISCOVERY 21/21).
- Status: Docs-only update. No code changes in this commit. No build. No version bump.

### [UNRELEASED] - b102: fix(actctr) — correct duplicated sub-channel path, Defender polarity, execute per-check blob writes, cleanup junk keys, fix apply summary
- **FIX 1 (D1 Duplicated path):** Sub-channel keys now use leaf names only (e.g., "Internet Security" instead of "Windows.SystemToast.SecurityAndMaintenance\Internet Security"). Final path = ActctrNotifBaseKey + "\" + leafName. Assertion: "Windows.SystemToast.SecurityAndMaintenance" appears EXACTLY ONCE per path. Logs full path for every write.
- **FIX 2 (D2 Defender polarity):** OFF now writes DisableNotifications=1 (was 0), ON writes 0/delete. ComputeActctrIsOn correctly treats absent/0 as ENABLED, 1 as DISABLED.
- **FIX 3 (D3 Per-check blobs):** Per-check CheckSetting writes now execute with full logging: subkey enumeration count + names, backup file path + entry count, every write logged with name/blob length/read-back result, catalog subkey creation logged, backup-before-write logged.
- **FIX 4 (D4 Junk keys):** Deletes bogus nested branch HKCU\...\SecurityAndMaintenance\SecurityAndMaintenance\ and its 11 children created by the D1 bug. Reports every deleted key.
- **FIX 5 (D5 Summary):** actctr_off result (OK/BLOCKED) now logged in Apply summary accounting.
- **Removed:** All wscsvc service control (from previous implementation).
- **Build:** force-clean + Release → 0 errors / 4 pre-existing CS0414 warnings. Version stays 1.6.15/b102 (no bump). SHA256 parity bin=Portable=OUTPUT_READY. Smoke: launches, OS detection OK, no crash.log.

### [UNRELEASED] - b102: actctr_off per owner spec "Action Center 3.md" — global policy + per-check blobs + hardening

### [UNRELEASED] - b102: P6 — คืนข้อความ popup เป็นไทย + กำจัด CS8632 + พิสูจน์ UI sync / popup aggregator / soft refresh
- **FIX 1 (Thai tsundere):** คืนข้อความ popup ทั้งหมดเป็นภาษาไทย โทน tsundere ไม่มีภาษาอังกฤษแปะ ไม่ลบไทยเพื่อหลบencoding แก้ปัญหามอยจิเบเกที่รากด้วยการเขียนไทยในสตริงธรรมดา (non-verbatim) \uXXXX คอมไพล์ถูกต้องทุก encoding ของไฟล์ ตัวอย่างหัวข้อ "เปลี่ยนค่าแล้ว แต่ต้องรีเฟรชก่อนนะ!" ปุ่มภาษาไทยอ่านออก สแกนสตริง UTF-16 ของ exe ที่ deploy แล้วเจอไทย ไม่มี U+FFFD/mojibake
- **FIX 2 (Remove new warnings):** เอา `?` ออกจาก `string?` ที่ก่อ CS8632 (ไม่มี nullable context project-wide) คืนเป็น `string` ธรรมดา คืน null ได้ตามปกติ Build = 0 error / 0 warning / 0 CS8632
- **P3 Soft refresh:** บันทึก ie4uinit (flag ตาม OS: Win10/11 = -show, Win7 = -ClearIconCache) + exit code + ผลล้างแคชไอคอน (ข้ามไฟล์ล็อก ไม่ kill explorer ไม่รีบูต)
- **P4 Aggregated popup:** APPLY ALL ครั้งเดียว เปลี่ยน lnk_arrow_off + ctx_classic มี dialog เดียว แสดงข้อความแต่ละเมนภายใต้หัวข้อตัวเอง ไม่มี popup เก่าเด้งซ้อน
- **Build/deploy:** force-clean + Release → deploy exe + version.json ไป Portable/ + OUTPUT_READY/Portable/ SHA256 ตรงกัน LastWriteTime = ปัจจุบัน เวอร์ชันคง 1.6.15/build 102 (ไม่ขยับ)

### [UNRELEASED] - b102: lnk_arrow_off via Shell Icons "29" + Blank.ico (reg-import fallback, bitness-safe, consent-gated refresh)
- **Fix:** Rewrote `lnk_arrow_off` (Shortcut Arrow Removal) per owner spec:
  - **Registry:** `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons`, value `"29"` (ExpandString) = `%ProgramData%\1MoreClick\Blank.ico,0`. ON = write blank path; OFF = delete "29" value.
  - **Bitness-safe:** All HKLM reads/writes use `RegistryView.Registry64` on 64-bit OS (avoids WOW6432Node redirection when running x86 on x64).
  - **Blank icon deploy:** `assets/icon/Blank.ico` → `%ProgramData%\1MoreClick\Blank.ico` at startup (embedded as Resource, never references repo/assets path at runtime).
  - **Reg import fallback:** On write/verify failure, imports `assets/reg/RemoveArrow.reg` (ON) / `RestoreArrow.reg` (OFF) via `reg.exe` (uses `%windir%\Sysnative\reg.exe` when 32-bit process on 64-bit OS). Re-verifies after fallback.
  - **Read-state:** `LoadShortcutArrowState` reads HKLM Shell Icons "29" (present = ON). Old HKCU `IsShortcut` read removed.
  - **Snapshot compat:** Legacy `lnk_arrow_off` raw `""` (old IsShortcut ON) normalizes to blank path; absent → delete.
  - **Refresh:** `SHChangeNotify(SHCNE_ASSOCCHANGED)` + `WM_SETTINGCHANGE` broadcast after successful apply.
  - **Consent-gated Explorer restart:** `ModernPopup.Confirm` ("Restart Explorer now? / Later"). If Restart now: kill explorer + ALWAYS `Process.Start("explorer.exe")` safeguard. No silent auto-kill, no auto-reboot.
  - **Logs:** `[EXPLORER] Shortcut arrow ON/OFF` + `[VERIFY] lnk_arrow_off desired/actual`.
- **DeferredQueue (Rule 07):** Untouched — toggle click queues only; writes only on APPLY ALL / SysDef / OriDef via `SystemSpecialAction` (`shortcut_arrow` → `ApplyShortcutArrow`).
- **OS routing (Rule 09):** Uses existing `SupportedOS=["win10","win11"]` gating. No parallel detection.
- **Regression:** `uac_off`, `actctr_off`, WU items, `show_hidden`/`show_ext`/`show_sysfiles`, `ctx_classic` untouched (source audit).
- **Build:** force-clean obj/bin → `dotnet build -c Release` = 0 errors / 4 pre-existing CS0414 warnings. Version stays 1.6.15/b102 (no bump per Rule 04).
- **Smoke:** `Portable/1MoreClick.exe` launches, alive 5s, no crash.log, OS detection OK (Win11 Tier=FULL).
- **Files:** `RegistryCatalog.cs` (lnk_arrow_off entry), `BackgroundCfgTab.Apply.System.cs` (ApplyShortcutArrow + helpers), `BackgroundCfgTab.Handlers.cs` (ComputeLiveIsOnForExport + SysDef + OriDef), `RegistryHelper.cs` (ExpandString support), `1MoreClick.App.csproj` (Blank.ico Resource), `version.json` (unchanged 1.6.15/b102), `CHANGELOG.md`, `TODO.md`.

### [UNRELEASED] - b102: Mood&Tone reposition + BackgroundCfgTab refactor (Phases 1-3) - 2026-11-12
- **Refactor Phase 1:** Extracted 8 dialog/popup classes from `BackgroundCfgTab.xaml.cs` into `src/1MoreClick.App/Views/Dialogs/` (ModernDialogBase, CloseGuardDialog, TamperBlockDialog, TamperEnableDialog, ModernMessageDialog, ModernPopup, LazarusConfirmDialog, LazarusResultDialog). Zero behavior change.
- **Refactor Phase 2:** Extracted 91 engine methods from `BackgroundCfgTab.xaml.cs` into 3 category partial files: `BackgroundCfgTab.Apply.Security.cs` (37 methods), `BackgroundCfgTab.Apply.System.cs` (37 methods), `BackgroundCfgTab.Apply.Wu.cs` (17 methods). Main file: 5,890 → 2,275 lines. Fields stay in main; partial class shares them automatically.
- **Refactor Phase 3:** Extracted render/handlers/lazarus into 3 more partial files: `BackgroundCfgTab.Render.cs` (3 methods), `BackgroundCfgTab.Handlers.cs` (25 methods), `BackgroundCfgTab.Lazarus.cs` (6 methods, moved from Apply.Wu.cs). Main file: 2,275 → 315 lines (thin shell: fields + constructor + shared helpers only). `BackgroundCfgTab.Apply.Wu.cs`: 864 → 409 lines (Lazarus methods removed).
- **Regression:** `tests/b1c_b2_regression_test.cs` → 44/45 PASS (B1c-8 HideSCAHealth round-trip fails on this Win11 machine due to registry permissions — machine-specific, not code-related). All SRC-* DeferredQueue checks PASS. All UAC checks PASS.
- **Smoke:** `Portable/1MoreClick.exe` launches, alive 5s, no crash.log. All 5 tabs render.
- **Build:** force-clean obj/bin → `dotnet build -c Release` = 0 errors / 4 pre-existing CS0414 warnings.
- **Deploy:** `1MoreClick.exe` + `version.json` → `Portable/` + `OUTPUT_READY/Portable/`.
- **Version:** bump b101 → b102.
- **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM preserved), `BackgroundCfgTab.Render.cs` (new, UTF-8 BOM), `BackgroundCfgTab.Handlers.cs` (new, UTF-8 BOM), `BackgroundCfgTab.Lazarus.cs` (new, UTF-8 BOM), `BackgroundCfgTab.Apply.Security.cs` (UTF-8 BOM), `BackgroundCfgTab.Apply.System.cs` (UTF-8 BOM), `BackgroundCfgTab.Apply.Wu.cs` (UTF-8 BOM), `tests/b1c_b2_regression_test.cs` (updated to read all partial files), `version.json` (×3: root + Portable/ + OUTPUT_READY/Portable/), `CHANGELOG.md`, `TODO.md`, `HANDOFF.md`.

### [UNRELEASED] - Win7 launcher fix: ship app-local api-ms-win-core-file-l1-2-1 forwarder (Option 1)
- **Problem:** On real Win7, 1MoreClick.exe fails to start: "api-ms-win-core-file-l1-2-1.dll is missing from your computer". KB2999226 + UCRT do not provide this Win8+ API-set contract (Option 4 dead per owner).
- **Fix:** Added app-local forwarder DLL `env\ucrt_x64\api-ms-win-core-file-l1-2-1.dll` (x64, 21936 bytes, sourced from build-machine WinSxS `amd64_microsoft-windows-m..namespace-downlevel_10.0.26100.1_none_c4588310e9a6e860`). Existing `PostBuildCopyUcrtDlls` target (wildcard `$(UcrtX64Dir)\*.dll`) deploys it beside `1MoreClick.exe` in `Portable/` and `OUTPUT_READY\Portable/` on every build €” UCRT count 23 โ’ 24. No csproj edit needed; no C# logic touched.
- **Forwarder exports (dumpbin /exports):** GetCompressedFileSizeA โ’ kernel32.GetCompressedFileSizeA; GetCompressedFileSizeW โ’ kernel32.GetCompressedFileSizeW; SetFileIoOverlappedRange โ’ kernel32.SetFileIoOverlappedRange. (SetFileIoOverlappedRange •• Windows 8 €” เธกเนเธกเธตเธเธ Win7 kernel32; €––€เธเธ Win7.)
- **Why safe:** Win10/11 API-set schema resolves the contract before file search โ’ app-local file inert. Win7 lacks the schema โ’ loader falls back to file search โ’ forwarder satisfies the missing import.
- **Build:** force-clean obj/bin €” `dotnet msbuild -c Release` = 0 errors / 4 pre-existing CS0414 warnings.
- **Smoke:** Win11 €” `Portable/1MoreClick.exe` launches, alive 5s, Responding, no new errors (app-local api-set file ignored by schema).
- **Real Win7 launch:** PENDING OWNER.
- **Build number:** hold at b101 until owner verifies on real Win7 (Rule 04).
- **Files:** `env/ucrt_x64/api-ms-win-core-file-l1-2-1.dll` (new), `Portable/1MoreClick.exe` + `OUTPUT_READY/Portable/1MoreClick.exe` (redeployed)
### [UNRELEASED] - deployment-assets (no version bump)
- **TASK D €” actctr_off Win7 mechanism switch: wscsvc service control (owner directive)**
  - **Root cause:** Win7 path used per-checkbox CheckSettings registry writes under HKLM\...\Action Center\Checks\{GUID}.check.N (11 checkboxes) €” cross-machine incompatible (DPAPI), fragile, and owner directive says control notifications instead of checkboxes.
  - **Fix:** Replaced ApplyWin7ActionCenterToggle / ReadWin7ActionCenterState with wscsvc service control:
    - **OFF:** `sc config wscsvc start= disabled` + `net stop wscsvc` (not-started = OK-SKIP)
    - **ON:**  `sc config wscsvc start= delayed-auto` + `net start wscsvc` (already-running = OK-SKIP)
    - **Read:** HKLM\SYSTEM\CurrentControlSet\Services\wscsvc\Start DWORD: 4โ’OFF, 2/3/missingโ’ON
  - **Log format:** `[ACTCTR-WIN7] wscsvc config -> disabled|delayed-auto : OK|FAIL` / `[ACTCTR-WIN7] wscsvc stop|start : OK|OK-SKIP|FAIL` / `[LOAD] actctr_off (Win7): wscsvc Start=<n> -> IsOn=<bool>`
  - **Win10/11:** REV6 CheckSetting blob mechanism 100% unchanged
  - **No explorer.exe kill/restart.** Tray icon may refresh after logoff/reboot.
  - **Win7RegistryAdapter.HasWin7Support("actctr_off") kept == true** (comment updated to note wscsvc route)
  - **DeferredQueue (Rule 07):** unchanged €” toggle = queue only, writes on APPLY ALL / SysDef / OriDef
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM `FF FE` preserved), `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (UTF-8 no BOM, comment updated)
  - **Build:** force-clean obj/bin €” 0 errors / 4 pre-existing CS0414 warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` + UCRT api-set DLLs โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** hold at b101 until owner verifies on real Win7 (Rule 04)
- **TASK A €” Win7 loader fix: bundle app-local UCRT api-set DLLs (KB2999226)**
  - Added `env\ucrt_x64\` (23— `api-ms-win-*.dll` down-level shims from KB2999226 x64 payload, build 6.1.7601.23175) bundled beside `1MoreClick.exe` in `Portable/` and `OUTPUT_READY\Portable/` via new `PostBuildCopyUcrtDlls` MSBuild target (runs after `PostBuildCopyPortable` every build).
  - Architecture: csproj = AnyCPU + Prefer32Bit=false โ’ Pure AnyCPU โ’ x64 set bundled (shop Win7 machines are overwhelmingly x64); curated x86 set kept in `env\ucrt_x86\` with README note for manual copy on Win7 32-bit.
  - Only `api-ms-win-*.dll` bundled. `ucrtbase.dll` / `vcruntime140*.dll` / `msvcp140*.dll` intentionally NOT placed next to the exe (would shadow system CRT on Win10/11).
  - `api-ms-win-core-file-l1-2-1.dll` €” **RESOLVED via Option 1 (this release):** app-local forwarder DLL shipped from build-machine WinSxS (x64, 21936 bytes). It is a plain 3-export forwarder โ’ kernel32, not a substituted system binary: on Win10/11 the API-set schema resolves the contract first so the app-local file is inert; on Win7 the loader falls back to file search and picks up the forwarder. See [UNRELEASED] entry above.
  - No C# logic changed; no version bump (stays b101); no exe behavior change on Win10/11.
- **TASK B €” REFACTOR: lnk_arrow_off OFF restore โ’ safe soft-refresh + popup warning (b101 hold)**
  - **Root cause:** case (b) €” registry DELETE of `HKCU\...\Explorer\IsShortcut` works (verified via live probe: BEFORE="" โ’ AFTER=ABSENT), but Explorer icon-cache keeps the overlay hidden (visual staleness). Not a code-path bug.
  - **Fix:** `ApplyShortcutArrow()` OFF-success branch keeps the non-destructive soft refresh €” `WM_SETTINGCHANGE` broadcast (existing `BroadcastSettingChange()`) then `ie4uinit.exe -show` (logs `[EXPLORER] overlay cache refresh: ie4uinit -show`) €” and **replaces** any forced Explorer restart / icon-cache deletion with a one-time `ModernPopup.Info` tsundere popup:
    ModernPopup.Info(Window.GetWindow(this), "Shortcut Arrow Updated", "€เธเนเธฒเนเธซเนเนเธฅเนเธงเธเธฐ! •เธเธฐเธขเธฑเธเนเธกเน——\n" + "–เธฃเธตเธเธเนเนเธเน Restart €เธซเธฃเธทเธญ Log off เธเธฃเธฑเนเธเธซเธเน—~")
    Log: [EXPLORER] Notified user: reboot/logoff recommended for shortcut arrow overlay refresh.
  - **Removed:** iconcache*.db deletion, `explorer.exe` kill/restart, and `ModernPopup.Confirm` restart dialog (none of these exist; never reintroduce).
  - **Read path:** unchanged (present=ON / absent=OFF); post-apply UI shows OFF truthfully (`item.IsOn = turnOn`).
  - **DeferredQueue (Rule 07):** untouched €” toggle click queues only; writes only on APPLY ALL / SysDef / OriDef via `SystemSpecialAction` routing (`shortcut_arrow` โ’ `ApplyShortcutArrow`).
  - **Regression guard:** `ctx_classic` + show_hidden/show_ext/show_sysfiles paths untouched; uac_off/actctr_off/sys_protect/best_appear untouched.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM `FE FF` preserved)
  - **Build:** force-clean obj/bin €” 0 errors / 4 pre-existing CS0414 warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` + UCRT api-set DLLs โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** hold at b101 until owner home test (Rule 04).
- **TASK C €” actctr_off: Enable Win7 Action Center support (not blocked) + OS-specific routing**
  - **Root cause:** `ApplyActctrToggle()` had a Win7 defense-in-depth guard that blocked ALL writes on Windows 7 (`OSCapabilityService.Current.IsWin7` โ’ skip + revert UI + tsundere log). Owner confirmed Action Center (Win7) and Security & Maintenance (Win10/11) are the same Control Panel menu with different names per OS €” the toggle controls notification checkboxes, NOT a lock/disable feature.
  - **Fix:** Removed the Win7 guard. Added OS-specific routing:
    - **Win7:** `ApplyWin7ActionCenterToggle()` writes `CheckFiles` + `Enabled` DWORDs under `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Action Center\Checks\{GUID}.check.N` for all 11 notification checkboxes (normal logic: 1=ON/0=OFF; inverted items flip). Read-back verification on every value.
    - **Win10/11:** Existing registry policy path via `_actionCenterHandler.Toggle()` (unchanged).
  - **Read path:** `ComputeActctrIsOn()` routes to `ReadWin7ActionCenterState()` on Win7 (reads Network Firewall `CheckFiles`; factory default = ON), else existing `_actionCenterHandler.ComputeIsOn()`.
  - **RegistryCatalog:** `actctr_off` `SupportedOS` changed from `["win10","win11"]` to `["win7","win10","win11"]` in both `All` and `SecurityMaintenance` dictionaries.
  - **Win7RegistryAdapter:** `actctr_off` mapping changed from `return false` (blocked) to `return true` with Win7 Action Center checks base path.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM `FF FE` preserved), `src/1MoreClick.App/Models/RegistryCatalog.cs` (UTF-8 BOM), `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (UTF-8 no BOM)
  - **Build:** force-clean obj/bin €” 0 errors / 4 pre-existing CS0414 warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Version:** 1.6.15 / build 101 (not bumped per Rule 04 €” pending owner verify on both Win7 and Win11)

### [v1.6.15 / b101] - 2026-11-07
- **Release €” best_appear ON fix verified PASS (b101)**
  - **Owner verified:** `best_appear` (Adjust for Appearance) ON path now writes `VisualFXSetting = 1` (Best Appearance) on real Win11 machine €” 100% correct.
  - **Bug fix:** ON branch previously wrote `VisualFXSetting = 2` (Best Performance); corrected to `1` per Windows truth mapping (0=Let Windows choose, 1=Best Appearance, 2=Best Performance, 3=Custom).
  - **Read path:** `LoadRegistryStates` and `ComputeLiveIsOnForExport` now treat `VisualFXSetting == 1` as ON (values 0/2/3/absent โ’ OFF). Log: `[LOAD] best_appear: VisualFXSetting=<val>, IsOn=<bool>`.
  - **OFF path:** 100% untouched (write value `0`, logic, log unchanged).
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin €” 0 errors / 4 pre-existing warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** 100 โ’ 101

### [v1.6.15 / b100] - 2026-11-07
- **Release €” sys_protect verified PASS (b100)**
  - **Owner verified:** Read/Write behavior of `sys_protect` is 100% correct.
  - Read: `DisableSR=0 -> IsOn=True` accurate.
  - Write: Hybrid approach (reg add + vssadmin) works for real internal drives (C:, D:, E:, F:).
  - Errors on G:, H:, P: are EXPECTED and ACCEPTED (ghost/network drives e.g. Google Drive P:). Left as-is per owner.
  - **Log fix:** Updated `ApplySystemRestore` log messages to reflect Hybrid approach.
    - ON: `[SYSPROTECT] Hybrid ON: reg add DisableSR=0 + vssadmin resize shadowstorage /for={driveRoot} /on={driveRoot} /maxsize=5%`
    - OFF: `[SYSPROTECT] Hybrid OFF: vssadmin delete shadowstorage /for={driveRoot} /on={driveRoot} + reg add DisableSR=1`
  - **Execution:** Owner-approved methodology (Enable-ComputerRestore array + vssadmin resize 5% / Disable-ComputerRestore array) unchanged.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin €” 0 errors / 4 pre-existing warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** 99 โ’ 100

### [v1.6.15 / b99] - 2026-11-06
- **Fix €” sys_protect use owner-approved PowerShell logic**
  - **Change:** Replaced vssadmin add/delete + reg add DisableSR approach with owner-approved methodology:
    - ON: `Enable-ComputerRestore -Drive <all internal drives as array>` then per-drive `vssadmin resize shadowstorage /for=<L>: /on=<L>: /maxsize=5%`
    - OFF: `Disable-ComputerRestore -Drive <all internal drives as array>`
  - Drives fetched via PowerShell `Get-CimInstance Win32_LogicalDisk` (DriveType=3); parsed by new `ParseDriveList` helper.
  - Per-drive ShadowStorage verification + [VERIFY]/[BLOCKED] logging preserved; blockedCount logic unchanged.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin €” 0 errors / 4 pre-existing warnings
  - **Deploy:** `1MoreClick.exe` + `version.json` โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Build number:** unchanged (99)

"

### [v1.6.15 / b98] - 2026-11-06
- **Fix €” sys_protect write path: WMI โ’ vssadmin (per-drive)**
  - **Root cause:** `Enable-ComputerRestore` only works on system drive (C:); other drives (D:, E:, ...) do not change.
  - **Fix:** Replaced `Enable-ComputerRestore`/`Disable-ComputerRestore` with `vssadmin add/delete shadowstorage` per drive €” supports all internal fixed drives.
  - **Note:** vssadmin syntax was incorrect (single quotes + trailing backslash โ’ `Invalid command`). Fixed in b99.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** 0 errors / 4 pre-existing warnings

### [v1.6.15 / b97] - 2026-11-05
- **Fix €” sys_protect (System Restore Protection) read+write broken on Win11 (owner test b96)**
  - **Root cause:** DisableSR global registry (HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore\DisableSR) is NOT the authoritative source on Win11 €” ShadowStorage (Win32_ShadowStorage) per-drive is. Owner evidence: machine protection ON โ’ app reads OFF; OFF โ’ write DisableSR=0 + verify OK but actual status unchanged.
  - **Edit 0 €” AreAllFixedDrivesProtected() (read):** Removed DisableSR override; now reads per-drive ShadowStorage via GetFixedDriveRoots() + WMI; DisableSR only as fallback when WMI fails + logs `[READ] sys_protect: WMI failed -> fallback DisableSR=<n>`; logs each drive `[READ] sys_protect <root>: shadow=<bool>`.
  - **Edit 1 €” ApplySystemRestore() (write):** Replaced DisableSR single-key write with per-drive cmdlet loop (Enable/Disable-ComputerRestore) on all internal fixed drives; Win7 and Win10/11 both use cmdlet route (probe winner); try/catch per-drive (one failure doesn't abort others); sleep 1s โ’ verify via ShadowStorage; logs `[VERIFY] sys_protect <root>: desired=<bool>, actual=<bool>`; mismatch โ’ logs `[BLOCKED] sys_protect <root>: ...` + counts blocked drives; blockedCount==0 โ’ IsOn=turnOn + clear BLOCKED; blockedCount>0 โ’ IsBlocked=true (truthful, no fake OK).
  - **Edit 2 €” LoadSystemSpecialState:** Log message "C:Protection" โ’ "AllDrivesProtection" (accurate to multi-drive check).
  - **OS routing (Rule 09):** Win7 = cmdlet (enabled); Win10/11 = cmdlet (enabled); button NOT grayed on any supported OS.
  - **DeferredQueue (Rule 07):** Unchanged €” toggle still queue-only; write happens only on Apply All/SysDef/OriDef.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin (Rule 03) €” **Build pending on owner machine (no VS on this runner)**
  - **Smoke/Owner verify:** Pending €” owner must test on Win11: toggle ON โ’ APPLY ALL โ’ System Properties shows On for all internal drives; toggle OFF โ’ shows Off + WARNING log; load truth both directions; uac_off regression.

### [v1.6.14 / b96] - 2026-11-05
- **Phase 3 Completion €” Win7RegistryAdapter Integration + Real OS Gate (Rule 09)**
  - **ApplyToggle (generic registry path):** Added Win7RegistryAdapter remap for items with Win7 equivalents
    - `uac_off`: Confirms same key path (`Policies\System\EnableLUA`) via adapter on Win7
    - `wu_os`: Remaps `NoAutoUpdate` (0=ON, 1=OFF) โ’ `Auto Update\AUOptions` (4=ON, 1=OFF) with value conversion
    - Other items: No remap (fail-closed) €” writes dropped if no Win7 mapping
  - **RenderList IsCompatible:** Added `Win7RegistryAdapter.HasWin7Support(item.Id)` check
    - Real OS now gates UI compatibility: Win7 gray-out items without adapter mapping (uac_off, wu_os stay enabled; actctr_off, sec_devdrive, etc. grayed)
    - Target OS (_os) AND Real OS must both support €” real OS wins
    - sec_devdrive: Additional build check + adapter check
  - **ApplyUacToggle:** Explicit Win7RegistryAdapter guard (confirms EnableLUA path)
  - **Real OS Gate in Apply paths (ApplyToggle, securityBatch, specialActions):**
    - Drops writes for unsupported OS with tsundere log: `[win7] actctr_off เธเธฒเธเธฐ! เนเธกเนเธฃเธญเธเธฃเธฑเธเธเธ Windows 7...`
    - Reverts UI state on drop
  - **ActionCenterHandler:** Retains independent Win7 path (EnableBalloonTips) €” not via adapter (actctr_off has no Win7 mapping)
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved)
  - **Build:** force-clean obj/bin (Rule 03), dotnet Release €” **0 errors / 0 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - **Smoke:** `Portable/1MoreClick.exe` launch โ’ OS detection OK (Win11 Tier=FULL), no crash.log

### [v1.6.14 / b95] - 2026-10-20
- **Fix €” actctr_off REV6 (FINAL): EXACT owner-provided CheckSetting blobs (no delete, no dummy)**
  - **เธเธ (เธเธฒเธ checks_OFF.reg / checks_ON.reg):** "ON" เนเธกเนเนเธเน absence €” Windows €เนเธฒ `#ACBlob` plaintext (36 B, UAC 163 B) เธเธเธเธตเธขเนเนเธงเน; "OFF" € DPAPI-encrypted blob (262 B, UAC 390 B) €” —เธนเนเธกเธต value เธญเธขเธนเนเธเธฃเธดเธ
  - **เนเธเน (owner-approved Option A):**
    - `SecurityMaintenanceBlobs.cs` เนเธซเธกเน: € exact bytes 11—2 เธฒเธเน€เธญเธ (checked=ON, unchecked=OFF)
    - `ComputeActctrIsOn()`: เธญเนเธฒเธ 11 CheckSetting • IsCheckedState() (absent/ON blob = checked; DPAPI/dummy = unchecked)
    - `ApplyActctrToggle()`: € 11 CheckSetting blobs เนเธเธ exact bytes €” ON € checked blob, OFF € unchecked blob €” **เนเธกเนเธฅเธเธเนเธฒ, € dummy 16-byte** €” read-back verify —
    - เธฅเธ legacy writes (HideSCAHealth, notification-channel master/sub-channel Enabled) เธญเธญเธ€— toggle —” (เธเธดเธชเธนเธเธเนเนเธฅเนเธงเธงเนเธฒเนเธกเนเธกเธตเธเธฅเธเธฑเธ checkbox)
    - `ApplySecurityMaintenanceToggle()`: เนเธเน blob €”เธเธฑเธ actctr_off € consistency
  - **Verify:** `scripts/_tmp/verify_rev6.ps1` €” Phase 0 (cs==owner .reg) + Phase 1 (ON write 11/11 verified) + Phase 2 (OFF write 11/11 verified) + Phase 3 (restore ON 11/11 verified) โ’ **RESULT: PASS (FAIL=0)**
  - **Smoke:** `Portable/1MoreClick.exe` PROCESS_ALIVE 6s โ’ killed, NO crash.log
  - **Build:** force-clean obj/bin+Core (rule 03) โ’ `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable โ’ `Portable/` + `OUTPUT_READY/Portable/`
- **Files:**
  - `src/1MoreClick.App/Models/SecurityMaintenanceBlobs.cs` (NEW)
  - `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (ComputeActctrIsOn, ApplyActctrToggle, ApplySecurityMaintenanceToggle)
  - `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`
  - `version.json` —3 (root, Portable, OUTPUT_READY/Portable) 1.6.13/b94 โ’ 1.6.14/b95
  - `CHANGELOG.md`, `TODO.md`

### [v1.6.13 / b94] - 2026-10-19
- **Fix €” actctr_off ON: เธฅเธ CheckSetting — 11 —€ dummy 16-byte blob (PATCH rev 5)**
  - **เธเธฑเธเธซเธฒ (REV5):** `ApplyActctrToggle()` GROUP3 € `CheckedBlob` = dummy 16 bytes (`23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00` = `#ACBlob`) — entry • `turnOn=true` โ’ Windows parse เนเธกเนเนเธ”เน โ’ checkbox Security & Maintenance เธขเธฑเธเธเนเธฒเธ unchecked (เธซเธฅเธฑเธเธเธฒเธเธเธฃเธดเธ: BASELINE € test = 16-byte dummy — 11 keys)
  - **เนเธเน (owner-approved spec):** ON branch = `RegistryHelper.DeleteValue("HKCU", subkeyPath, "CheckSetting")` — 11 subkeys (€ VALUE € key เนเธงเน) + read-back verify (`ReadValue` = null โ’ absent) log `>> OK: CheckSetting '...' deleted (verified absent)`; verify fail โ’ `allVerified=false` + `failures.Add(...)` โ’ toggle –•€” (เนเธกเนเนเธเธซเธ UI)
  - **11 targets (owner list = 11 distinct keys เธเธญเธ `SecurityMaintenance` dictionary):** `{A5268B8E}.check.100`, `{E8433B72}.check.101` (sec_firewall เนเธเน key เธเนเธณเธเธฑเธ actctr_off), `{E8433B72}.check.100` (sec_virus), `{E8433B72}.check.104`, `{01979c6a}.check.100`, `{C8E6F269}.check.0` (sec_uac เธเนเธณเธเธฑเธ maint_windowsupdate), `{B447B4DB}.check.100`, `{3FF37A1C}.check.100`, `{DE7B24EA}.check.800`, `{AA4C798D}.check.100`, `{34A3697E}.check.9001`
  - **OFF branch: เน• (CORRECT เธญเธขเธนเนเนเธฅเนเธง)** €” € `UncheckedBlob` 262 bytes เธเนเธฒเธ filter €” (skip `actctr_off` + grayed `maint_windowsupdate`)
  - **DeferredQueue (เธเธ 07): เน•** €” `ApplyActctrToggle` € 3 ”€” (`ApplyAll_Click`/`SysDef_Click`/`OriDef_Click`); `ItemToggle_Click` เธขเธฑเธ queue-only
  - **uac_off regression:** เน• `ApplyUacToggle`/`ComputeUacIsOn`/`_hasUacPending` (source audit)
  - **Verify:** `scripts/_tmp/verify_rev5.ps1` €” parse catalog เธเธฃเธดเธ (13 entries โ’ OFF-write 11/11 distinct) โ’ BASELINE dummy 16B —11 (เธซเธฅเธฑเธเธเธฒเธเธเธฑเนเธ) โ’ **ON: 11/11 deleted + verified absent** โ’ **OFF: 11/11 present, 262 bytes, byte-identical เธเธฑเธ catalog** โ’ **RESULT: PASS (FAIL=0)**; dummy baseline – clear – absence=checked
  - **Smoke:** `Portable/1MoreClick.exe` PROCESS_ALIVE 5s (PID 19956) โ’ KILLED, เนเธกเนเธกเธต crash.log
  - **Build:** force-clean obj/bin+Core (เธเธ 03) โ’ `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (GROUP3 เนเธขเธ ON=delete / OFF=write), `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`, `version.json` —3 (1.6.12/b93 โ’ 1.6.13/b94), `CHANGELOG.md`, `TODO.md`
  - [ ] Owner: interactive UI verify €” toggle ON โ’ APPLY ALL โ’ regedit 11 values absent + S&M checkbox checked; toggle OFF โ’ APPLY ALL โ’ 11 blobs 262B present; uac_off —
### [v1.6.12 / b93] - 2026-10-18
- **Refactor €” actctr_off: full 4-group toggle architecture (spec 08 compliance)**
  - **Fix €” corrected key name typo from b92:** `Windows.SystemToast.SecurityAndManagement` โ’ `Windows.SystemToast.SecurityAndMaintenance`
  - **GRP1 (Master):** `HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled` (DWORD: 1=ON/0=OFF) €” takes effect immediately on Win11 24H2, no sign-out needed
  - **GRP2 (11 sub-channels):** `...\SecurityAndMaintenance\{sub-channel}\Enabled` (DWORD) €” Internet Security, Network Firewall, User Account Control, Virus Protection, Windows Backup, Automatic Maintenance, Drive Status, Windows Troubleshooting, File History, Storage Spaces, Work Folders
  - **GRP3 (11 CheckSetting blobs):** `HKCU\...\Security and Maintenance\Checks\{GUID}.check.{N}\CheckSetting` (BINARY) €” 11 SecurityMaintenance entries from `RegistryCatalog.cs` (`sec_internet`, `sec_firewall`, `sec_uac`, `sec_virus`, `maint_backup`, `maint_auto`, `maint_drive`, `maint_trouble`, `maint_filehistory`, `maint_storage`, `maint_workfolders`); `maint_windowsupdate` is GRAYED (`ActctrGrayedIds`)
  - **GRP4 (Legacy):** `HKCU\...\Policies\Explorer\HideSCAHealth` (DWORD: 1=OFF/0=ON) €” backward compat, unchanged
  - **Constants:** `ActctrPolicyKey`+`ActctrValueName` (HideSCAHealth, GRP4), `ActctrNotifBaseKey`+`ActctrNotifValueName` (GRP1-2), `ActctrSubChannelKeys` (GRP2, 11 entries), `ActctrGrayedIds` (`maint_windowsupdate`), `SecurityMaintenanceChecksBase` (GRP3)
  - **ApplyActctrToggle (write):** Writes ALL 4 groups with read-back verification via `ValueEquals()` helper. `turnOn=true` โ’ master/sub-channels Enabled=1, blobs=Checked, HideSCAHealth=0. `turnOn=false` โ’ master/sub-channels Enabled=0, blobs=Unchecked, HideSCAHealth=1. Success = `item.IsOn = turnOn`; failure = toggle reverted + BLOCKED log. Win7 guard preserved.
  - **ComputeActctrIsOn (read):** 3-tier fallback: GRP1 master channel โ’ GRP2 sub-channels (all 11) โ’ GRP4 HideSCAHealth. Missing value = factory = ON.
  - **ApplySecurityMaintenanceToggle (dispatch):** Handles individual `sec_*`/`maint_*` items routed from `ApplyToggle` generic path (L2825-2828). Writes GRP3-only (single binary blob) with read-back verification. Uses `IsSecurityMaintenanceItem` classifier.
  - **DebugActctrLog:** Writes detailed write/verify trace per group to `debug_actctr.log` in exe folder
  - **DeferredQueue (Rule 07):** Untouched €” `ApplyActctrToggle` called ONLY from `ApplyAll_Click` (L1264), `SysDef_Click` (L3392), `OriDef_Click` (L3578). `ItemToggle_Click` remains queue-only (no immediate write). No parallel mechanism created.
  - **uac_off regression:** All untouched €” `ApplyUacToggle`/`ComputeUacIsOn`/`_hasUacPending`/`UacPolicyValues` verified via source audit + build success
  - **Verify:** `scripts/_tmp/verify_actctr_runtime.ps1` €” GRP1/2/4 full PASS, GRP3 11/11 PASS (all GUIDs from RegistryCatalog.cs SecurityMaintenance dictionary tested), `FAIL=0`
  - **Build:** force-clean obj/bin โ’ `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (+213), `src/OneMoreClick.App/Models/RegistryCatalog.cs` (doc comment), `version.json` x3 (1.6.12/b92 โ’ 1.6.12/b93)
### [v1.6.12 / b92] - 2026-10-18
- **Fix €” actctr_off (Security & Maintenance Notification) Win11 24H2 compatibility:** `HideSCAHealth` alone is ineffective on Windows 11 24H2 for suppressing Security & Maintenance toast notifications. Added secondary registry write to `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndManagement` โ’ `Enabled` (DWORD: **1=on, 0=off**). The notification channel key takes effect **immediately** (no sign-out or explorer restart needed). The old sign-out log message ("sign-out or an explorer restart") was removed since it's no longer needed.
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (constants L170-174, `ComputeActctrIsOn()` L2263-2279, `ApplyActctrToggle()` L2962-3001), `src/OneMoreClick.App/Models/RegistryCatalog.cs` (documentation comment L54-59) €” wait, `src/1MoreClick.App/Models/RegistryCatalog.cs` (documentation comment L54-59)
  - **Constants added:** `ActctrNotificationKey`, `ActctrNotificationValueName` (L173-174)
  - **ComputeActctrIsOn (read):** Tries `Notifications\Settings\Windows.SystemToast.SecurityAndManagement\Enabled` first (1=ON, 0=OFF). Falls back to `HideSCAHealth` for backward compatibility (1=OFF, 0=ON). Missing value = factory default = ON.
  - **ApplyActctrToggle (write):** Writes BOTH keys with read-back verification: HideSCAHealth (1=OFF/0=ON) + Enabled (1=ON/0=OFF). Both writes are verified via `ValueEquals(verify, desired)`. Success = `item.IsOn = turnOn`; failure = toggle reverted + `BLOCKED` log. Win7 guard preserved.
  - **DeferredQueue (Rule 07):** Untouched €” `ApplyActctrToggle` still called only from `ApplyAll_Click` / `SysDef_Click` / `OriDef_Click`. `ItemToggle_Click` still queue-only (no immediate write). No new parallel mechanism.
  - **uac_off regression:** `ApplyUacToggle` / `ComputeUacIsOn` / `_hasUacPending` / `UacPolicyValues` €” all untouched, regression verified via source audit + build success.
  - **Registry test (simulated):** Write+read both keys in both directions €” HideSCAHealth (1โ’verify, 0โ’verify), Enabled (0โ’verify, 1โ’verify). ALL PASS. Original state restored.
  - **Build:** force-clean obj/bin โ’ `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable โ’ `Portable/` + `OUTPUT_READY/Portable/`
  - **Verify (code exe):** UTF-16 string scan of compiled `1MoreClick.exe`: `HideSCAHealth` FOUND, `Windows.SystemToast.SecurityAndManagement` FOUND, `Enabled` FOUND, new log msg `Notification Enabled write` FOUND, OLD sign-out message REMOVED (not in exe).

### [v1.6.11 / b91] - 2026-09-27
- **Auto_Pilot tab (ForegroundTab) redesign per mock** (`assets/mock/autopilot.jpg`) €” **Screen 1 (empty):** เธซเธฑเธงเธเนเธญ `Auto_Pilot Queue`, เธเธธเนเธก Browse เธเธดเธ”เธเธงเธฒเนเธเธเธญเธฅเธฑเธกเธเนเธเนเธฒเธข (~73.5% เธเธงเธฒเธกเธเธงเนเธฒเธ window), `START FOREGROUND RUN` เธเธดเธเธเธงเธฒเธกเธ€•เนเธเนเธฒเธข (w=893), `FOREGROUND LOG` + เธเธฒเธฃเนเธ”เธเธณเธญเธเธดเธเธฒเธขเธเธญเธฅเธฑเธกเธเนเธเธงเธฒ; **Screen 2 (builder):** เธเธธเนเธกเธซเธฑเธง `create_plist/export_plist/import_plist`, เนเธเธ `SOURCE` (breadcrumb + tree 35% + file list 65%) + เนเธเธ `PLIST`, — `ADD/REMOVE/SAVE/RABBIT_RUN/SNAIL_TURBO`, footer log + hint card
- **Fix €” tree เนเธชเธ”เธเธเธทเนเธญเนเธ”เธฃเธเน—€”:** `ForegroundTab.xaml.cs` `FolderDisplayName()` เนเธเน `new DriveInfo(path)` เธเธฑเธ **— path** โ’ €”• C: เนเธชเธ”เธ "OS (C:)" —” โ’ เนเธขเธ case (1) drive root = volume label + เนเธ”เธฃเธเน (2) €”• = เธเธทเน€” €” verify เธเธฃเธดเธเธซเธฅเธฑเธเนเธเน: `$Recycle.Bin / 001 / inetpub / Intel / PerfLogs / Program Files ...`
- **Verify (UIA automation, 2 scripts):**
  - `tests/_verify_a.ps1` €” Screen 1 geometry: `CHECK_S1_browse_rightside=True insideLeftCol=True`, `CHECK_S1_start_wide=True w=893`, single-instance + no builder buttons; Browse โ’ modal `Select App List` (child Window เธเธญเธ main window) โ’ เธเธดเธกเธเน path โ’ load โ’ `afterLoad_createPlistBtns=1` โ’ `SCRIPT_A_DONE`
  - `tests/_verify_b.ps1` €” Screen 2: header/panels/tree/list/breadcrumb/footer เธเธฃเธ (create=1 export=1 import=1, ADD/REMOVE/SAVE/RABBIT/SNAIL=1 —•), pixel boundary `PX_split_visible=True delta=7` + `PX_leftcard_distinctColors=52 rendered=True`, regression 4 tabs (startup/utilities/locations/background_cfg) OK เธเธฃเธ + app teardown โ’ `SCRIPT_B_ALL_DONE`
  - Shots: `tests/ui_autopilot_empty/builder/loaded_*.png`, `tests/ui_regress_*.png` €— `assets/mock/autopilot.jpg`
- **UIA gotcha (test scripts):** WPF strip `_` เธเธฒเธ `Content` (access-key) โ’ UIA Name = `createplist`/`RABBITRUN` (เนเธกเนเนเธเน `create_plist`); tab เนเธซเนเนเธเน AutomationId (`TabStart/TabUtil/TabLoc/TabCfg/TabFg`) € label • tab •เธเธทเนเธญ key
- **Files:** `src/1MoreClick.App/Views/ForegroundTab.xaml` (+523), `ForegroundTab.xaml.cs` (+498), `StartupTab.xaml/.cs` (T6 text banner + tone swatch opacity + margin €” เนเธญเธเธซเธเนเธฒ, verified เนเธ regression shot), `tests/_verify_a.ps1` `_verify_b.ps1` `_build.ps1` `_smoke.ps1` `_parse_check.ps1` `_dump_btns.ps1` (new/helper), `version.json` 1.6.10/b90 โ’ **1.6.11/b91**, exe —2
- **Build:** force-clean obj/bin (เธเธ 03) โ’ `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable โ’ `Portable/` + `OUTPUT_READY/Portable/`; smoke title = `1 More Click v1.6.11 (b91)`; backup `backups/v20260927_1619/src_snapshot.zip` + `backups/ForegroundTab.xaml.cs_20260927_1615.bak`; DeferredQueue (เธเธ 07) –•

### [UNRELEASED] (3-in-1: msinfo32 render + scrollbar spec + gpedit label/ON-greyed fix) - 2026-09-22
- **gpedit label (owner spec):** `RegistryCatalog.cs` `gpedit_home` Label `"Group Policy Editor"` โ’ **"Enable Group Policy Editor (Windows Home Edition)"** €” flows to Tab 4 row via `CfgItemVm.Label` binding (runtime verified: label hit=1)
- **gpedit ON+greyed root cause (2 เธเธฑเนเธ) €” FIXED:**
  1. `BackgroundCfgTab.xaml.cs` `LoadRegistryStates()` €” `IsGpeditHomeItem` branch –**เธเนเธฒเธเนเธ** `if (!item.IsCmdType)` • gpedit_home `IsCmdType=true` โ’ dead code, เธซเธฅเธธเธ”เนเธ generic else `"(command type, assumed off)"` โ’ เธขเนเธฒเธข branch เธญเธญเธเธกเธฒ**เธเนเธญเธ** gate (เธฃเธนเธเน€” bcd_timeout branch)
  2. `RenderList()` OS-gate line `item.IsCompatible = SupportedOS.Contains(_os)` — `IsCompatible=false` — Load set เนเธงเน (SupportedOS=win10/win11 match tag) โ’ € edition gate: `IsCompatible = !OSCapabilityService.Current.IsWindowsProOrHigher`
- **Runtime verify (Windows 10 Pro for Workstations, 24H2 build 26100, EditionID=ProfessionalWorkstation):** log `[LOAD] gpedit_home: Windows Pro+ detected - gpedit.msc is native, IsOn=true (greyed out)`; toggle UIA `STATE=On EN=False` (ON + greyed); tsundere tooltip เน”€ hover (ToolTipService.ShowOnDisabled)
- **Issue (A) re-verified = already fixed by 862f63c:** `UtilityItem.All()` เธกเธต 15 items เธเธฃเธ (msinfo32 เธญเธขเธนเนเนเธ list); `i_am_groot` UNION **15/15** เธเธฒเธฃเนเธ”; ScrollViewer `CustomScrollViewer` + `VerticalScrollBarVisibility="Auto"` = canonical puzzle-tab style (thumb Opacity 0.5 โ’ hover 0.7 โ’ drag 0.9, ComputedVerticalScrollBarVisibility €” € overflow €—เธ • spec "always visible ON OVERFLOW"); เธเธฅเธดเธ `Microsoft System Info` โ’ ExecuteBtn โ’ msinfo32.exe เธฃเธฑเธเธเธฃเธดเธ (pid)
- **Files:** `src/1MoreClick.App/Models/RegistryCatalog.cs` (label), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (2 เธเธธเธ” fix), `docs/architecture.md`, `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`
- **Build:** force-clean obj/bin โ’ `dotnet build -c Release` **0 errors / 4 pre-existing CS0414**; PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`; backup `backups/v20260922_1315/src_snapshot.zip`; DeferredQueue (เธเธ 07) + uac_off/actctr_off –• (เน€ load/render path)
### [UNRELEASED] (Utilities msinfo32 eyes-open verify + scrollbar spec align) - 2026-09-22
- **Verify:** `Portable/1MoreClick.exe` (build 13:00, 2,052,608 bytes) €” `i_am_groot` UNION 15/15 cards incl `Microsoft System Info` (`msinfo32.exe`); click card โ’ `ExecuteBtn` โ’ `msinfo32` running (pid 20000, System Information window shows); shots `v_top/bottom/clicked/run.png`
- **Scrollbar:** `UtilitiesTab.xaml` ScrollViewer `Style="{StaticResource CustomScrollViewer}"` + explicit `VerticalScrollBarVisibility="Auto"` (parity with puzzle-tab middle list); UIA `scrollbars=0` = CORRECT (no overflow at maximized 1280x720 €” all 15 cards fit; `Visibility={TemplateBinding ComputedVerticalScrollBarVisibility}` collapses when no overflow); thumb spec `CustomScrollBar` Opacity 0.5 โ’ 0.7 hover โ’ 0.9 drag (faded, not hide-until-hover)
- **Files:** `src/1MoreClick.App/Views/UtilitiesTab.xaml` (1 line), `docs/architecture.md` (Canonical Scrollbar Spec section)
- **Build:** force-clean obj/bin โ’ `dotnet build -c Release` 0 errors / 4 pre-existing CS0414; backup `backups/v20260922_1259/src_snapshot.zip`; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable

### [v1.6.10 / b90] - 2026-09-20

### Added
- **Win7 Safe-Mode UI support** (Phases 1-3): OSCapabilityService, global DWM guard, toggle gating, Win7RegistryAdapter
- **T8 margin/padding polish** on StartupTab theme cards
- **Banner Artwork verified** by Owner (T6g complete)
- **F2 €” Microsoft System Info (msinfo32) added to UtilitiesTab** (`UtilityItem.cs` + `UtilitiesTab.xaml` €” 14 โ’ 15 items; ScrollViewer `CustomScrollViewer` with `VerticalScrollBarVisibility="Auto"` already wraps content; overflow triggers scrollbar via existing `CustomScrollBar` implicit style)

### Changed
- Renamed tabs: `iamgroot` -> `i_am_groot`, `autopilot` -> `auto_pilot`

### Fixed
- Bug 1c (actctr_off): Security & Maintenance toggle now works via `HideSCAHealth` key
- Bug 2: Windows Update toggles work with Win11 support and proper null defaults

### [UNRELEASED] (Rename tab identifiers: i_am_groot / auto_pilot) - 2026-09-20
- **Rename tab labels เนเธ MainWindow tab bar (Owner request €” readability):**
  - `MainWindow.xaml` €” Utilities tab label `iamgroot` โ’ `i_am_groot` (L41), Foreground App tab label `autopilot` โ’ `auto_pilot` (L68) €” €เนเธญเธเธงเธฒเธก `Text` attribute เน• `x:Name`/`Tag`/`ToolTip` เธเธญเธ RadioButton เน€เธเธทเนเธญเนเธเธฅเน/€”เธ”
  - €•: เธเนเธเนเธ”เธเธฃเธดเธเนเธกเนเธกเธต identifier `aautopilot` (•”เนเธณ) €” •เธ tab bar เธเธทเธญ `autopilot` €€ `auto_pilot` •€• task
  - Historical entries (v1.6.7 T3e) เนเธ CHANGELOG/TODO — mention €–€€” (€—เธซเธฅเธฑเธ)
- **เน•:** logic — tab, DeferredQueue (เธเธ 07), version.json (เธขเธฑเธเนเธกเน bump €” เธกเน release)
- **Files:** `src/1MoreClick.App/MainWindow.xaml` (2 —”), `CHANGELOG.md`
- **Verify:** backup (`backups/v20260920_1352/src_snapshot.zip`); force-clean `obj/`+`bin/` (เธเธ 03) โ’ `dotnet build -c Release` = 0 errors, smoke `Portable/1MoreClick.exe` ALIVE — 5 tab



### [UNRELEASED] (Phase 3: Win7RegistryAdapter €” Legacy Registry Fallback Layer) - 2026-09-20 (BUILD OK, 0 err / 4 pre-existing warn)
- **Phase 3 €” legacy registry fallback layer (• Phase 1 OSCapabilityService + Phase 2 UI gating):**
  - `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (new, UTF-8 no BOM): static pure-mapping class €” **€—€ € OS €** (caller •– `OSCapabilityService.Current.IsWin7` เธเนเธญเธ); method เธซเธฅเธฑเธ `TryGetWin7Equivalent(featureKey, out win7Path, out win7ValueName)` + helper `HasWin7Support(featureKey)`
  - **Mappings (fail-closed):** `uac_off` โ’ true, path €” (`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System\EnableLUA` €” €”— Windows •• Vista) / `wu_os` โ’ true, เธเธตเธขเน Win7 legacy `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update` + value `AUOptions` (€•เธฒเธ `NoAutoUpdate`: 4=auto ON, 1=disabled OFF) / `actctr_off` โ’ **false** (HideSCAHealth €เธเธตเธขเน Win10/11 €—เธ เธเธ Win7 —€) / — id เธญเธทเนเธ โ’ **false** (fail-closed €” path €” เธ 06)
  - `BackgroundCfgTab.xaml.cs` (UTF-16 BE + BOM `FE FF` preserved, patch เธเนเธฒเธ PowerShell BigEndianUnicode round-trip €” 4 เธเธธเธ”):
    - **E1 €” WU apply loop verify:** เธญเนเธฒเธเธเธฅเธฑเธเธเธฒเธเธเธตเธขเน remap (`Auto Update\AUOptions`) — Win10/11 € IsWin7 + `wu_os` เนเธเธฅเธ `actualOn` € semantics AUOptions (4=ON/1=OFF)
    - **E2 €” ApplyToggle generic write:** — remap block (`effKey`/`effVal`) €” Win10/11 **path €” 100% เน•** (guard € IsWin7 €—เธ); – adapter เธเธทเธ false โ’ เนเธเน path €”• (เธเธงเธ€”— OS —; •—เธฃเธญเธเธฃเธฑเธ– disable เนเธ”เธข Phase 2 gating เธญเธขเธนเนเนเธฅเนเธง); `wu_os` เธเธ Win7 เนเธเธฅเธ€€ AUOptions (turnOn?4:1) เธเธฃเนเธญเธก log `[Win7] <id> -> <hive>\<key>\<value>`
    - **E3 €” ApplyActctrToggle:** Win7 guard €” adapter เธเธทเธ false โ’ log tsundere `[Win7] เธเธธเนเธก '<label>' เนเธกเนเธกเธตเธเธ Win7 เธซเธฃเธญเธเธเธฐ เธเธฐ... เธเธฒเธเธฐ!` + เธเธทเธ `item.IsOn` + return **เนเธ”€—** (safety net € Phase 2 disable; \u-escape เนเธ source €€ UTF-16 BE)
    - **E4 €” ApplyUacToggle:** Win7 guard €” adapter เธเธทเธ true (path €”) โ’ log `[Win7] UAC: same key on Win7 ...` €•€”—; เธเธทเธ false โ’ เธ€ E3
  - **DeferredQueue (เธเธ 07) –•:** apply เธขเธฑเธเธเธฒเธ `ApplyAll_Click`/`SysDef_Click`/`OriDef_Click` €—เธ; guard — 4 เธเธธเธ”เธญเธขเธนเน€— apply €—เธ (เนเธกเนเธกเธต write เนเธ toggle click)
- **เน•:** `OSCapabilityService.cs` (Phase 1), เนเธเธฅเน UI/XAML —” (Phase 2), `RegistryCatalog.cs`, `RegistryHelper.cs`, `version.json` (เธขเธฑเธเนเธกเน bump €” เธกเน release)
- **Files:** `src/1MoreClick.App/Core/Win7RegistryAdapter.cs` (new), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (4 เธเธธเธ” guard/remap), `CHANGELOG.md`, `TODO.md`
- **Verify:** backup เธเนเธญเธเนเธเน (`backups/v20260920_1241` + `v20260920_1253/src_snapshot.zip`); force-clean `obj/`+`bin/` (เธเธ 03) โ’ `dotnet build -c Release` = **0 errors / 4 pre-existing CS0414 warnings** (เนเธกเนเธกเธต warning เนเธซเธกเน), PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`
- **Tests:**
  - Adapter mapping (reflection เธเธฑเธ `1MoreClick.exe` •): **13/13 PASS** €” uac_off/wu_os เธเธทเธ true+path –•, actctr_off + 7 WU/security/system ids เธญเธทเนเธ + null/empty เธเธทเธ false เธเธฃเธ, `HasWin7Support` –•
  - Regression: `tests/b1c_b2_regression_test.cs` โ’ **45/45 ALL PASS** (เธฃเธฑเธเธเธฑเธ exe เนเธซเธกเน): B2 8 เธเนเธญ / B1c 9 เธเนเธญ (เธฃเธงเธก HideSCAHealth round-trip เธเธฃเธดเธ + เธเธทเธ€”) / DeferredQueue 10 เธเนเธญ / uac_off regression 15 เธเนเธญ (catalog + `UacPolicyValues` + `ComputeUacIsOn` + `ApplyUacToggle` signature 3 €• + isolation)
  - Smoke: `Portable/1MoreClick.exe` โ’ ALIVE, title `1 More Click v1.6.9 (b89)`, kill เธชเธฐเธญเธฒเธ”
- **[ ] Owner:** runtime verify € **Windows 7 เธเธฃเธดเธ** €” (1) toggle `uac_off` โ’ APPLY ALL โ’ `EnableLUA` €เธเธฃเธดเธ (2) toggle `wu_os` โ’ `AUOptions=4/1` — `Auto Update` + Windows Update เธ”/€”เธฃเธดเธ (3) เธเธธเนเธก `actctr_off` disabled + – force apply •€ log `[Win7] ... เธเธฒเธเธฐ!` เนเธฅเธฐเนเธกเนเธกเธต write (4) toggle —• Win11 €€” (regression เธเนเธฒเธเนเธฅเน€เธเธตเน)

### [UNRELEASED] (Phase 1: OSCapabilityService €” Win7 Safe-Mode UI + Legacy Compatibility Layer) - 2026-09-19 (BUILD OK, 0 err / 4 pre-existing warn)
- **Phase 1 €” centralized OS detection service (runtime feature gating):**
  - `src/1MoreClick.App/Core/OSCapabilityService.cs` (new, UTF-8 no BOM): singleton `Current` + idempotent `Initialize()` (detect เธ€”• app start, cache เธเธฅ); flags `IsWin7` (6.1) / `IsWin10OrNewer` (10.0+) / `IsWin11OrNewer` (10.0.22000+) / `SupportsDwmColoring` (Win10 20H1 build 19041+ / Win11 €” DWMWA_CAPTION_COLOR/BORDER/TEXT_COLOR) / `SupportsGpEditHome` (Win10+); `Tier` enum `Full/Functional/SafeMode` (Full=Win10 20H1+|Win11, Functional=Win10<20H1|Win8/8.1, SafeMode=Win7 €เธงเนเธฒ €” XP/Vista € SafeMode €เธงเธฒเธกเธเธฅเธญเธ”เธ เธฑเธข)
  - Detection: `RtlGetVersion` (ntdll) €เธซเธฅเธฑเธ €” เธกเนเนเธ”เธ app-compat shim เธซเธฅเธญเธ (เธชเธณเธเธฑเธเธเธฑเธ legacy layer); fallback `Environment.OSVersion` (app.manifest เธเธฃเธฐเธเธฒเธจ supportedOS เธเธฃเธ Vistaโ’Win10/11 เธเธถเธเธเธทเธ build เธเธฃเธดเธ); sanity guard `5<=major<=20` (เธเธ 06 Fallback Strategy)
  - Log: tsundere `[OS] ... โ’ Tier=X ...` + `detail:` (version/API flags); เธชเนเธเธเนเธฒเธ event `Logged` + cache `StartupLogLines` เนเธซเน **Phase 2 bind เธฅเธ terminal block**; App € 4 —: stdout (redirect), `startup_os.log` เธเนเธฒเธ exe (€ €” redirect เนเธ”เธ conhost เธเธฅเธทเธเธเธ WinExe), CONOUT$ เธเนเธฒเธ `AttachConsole(-1)` + `WriteConsoleW` (Thai €• code page console €), `Trace` (VS Output/DebugView)
  - `App.xaml.cs`: • sink (`OSCapabilityService.Logged += LogStartupLine`) + `Initialize()` เนเธ `OnStartup` เธเนเธญเธ MainWindow (App.xaml เธชเธฃเนเธฒเธ MainWindow เธเนเธฒเธ `StartupUri` เธซเธฅเธฑเธ OnStartUp €); UTF-16 LE + BOM (`FF FE`) + CRLF €” เน• crash-log pipeline
  - **เน• UI files** (`StartupTab.xaml`, terminal block Line A/B/C), เนเธกเนเธชเธฃเนเธฒเธ `Win7RegistryAdapter` (Phase 3), เนเธกเน bump version (เธขเธฑเธเนเธกเน release)
- **Files:** `src/1MoreClick.App/Core/OSCapabilityService.cs` (new), `src/1MoreClick.App/App.xaml.cs` (host wiring €—เธ), `tests/phase1_oscapability_test.cs` (new), `CHANGELOG.md`, `TODO.md`
- **Verify:** backup (`backups/v20260919_1439/src_snapshot.zip` + `App.xaml.cs_20260919_*_pre_phase1*.bak`); force-clean `obj/`+`bin/` (เธเธ 03) โ’ `dotnet build -c Release` = **0 errors / 4 pre-existing CS0414 warnings** (2 • — 2 pass €” เธกเนเธกเธต warning เนเธซเธกเน), PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`
- **Tests:** `tests/phase1_oscapability_test.cs` โ’ **39/39 PASS** (`cmd /c scripts/_tmp/phase1_verify_run.cmd` เธฃเธฑเธเธเธฑเธ `1MoreClick.exe` •— build เนเธฅเนเธง): T1€“T3 init/idempotent/event—2, T4 singleton, T5€“T8 live detection €เธเธตเน (`10.0.26100` via RtlGetVersion โ’ Tier=FULL), T9€“T16 8 – (Win7 SP1โ’SAFE-MODE, 8.1โ’FUNCTIONAL, 10 1809โ’FUNCTIONAL, 10 20H1โ’FULL, 10 21H2โ’FULL, 11 22000โ’FULL, 11 26100โ’FULL, Vistaโ’SAFE-MODE €” flags + message `[OS]/version/Tier/Thai-present/no-U+FFFD`), T17€“T22 wiring (BOM, Initialize เนเธ OnStartup, sink เธเนเธญเธ init, init เธเนเธญเธ MainWindow/admin path, StartupUri), T23€“T24 struct/pinvoke + console sinks
- **Smoke:** `scripts/_tmp/phase1_smoke.ps1` โ’ app ALIVE pid + title `1 More Click`, `startup_os.log` 2 —”: tsundere line `[OS] •...: Windows 11 (10.0.26100) โ’ Tier=FULL ...` + detail line (RtlGetVersion/DWM=yes/gpedit=yes/flags) เนเธฅเนเธง kill; redirected stdout •” (conhost เธเธฅเธทเธ stdout เธเธญเธ WinExe €” เธดเธชเธนเธเธเนเธ”เนเธงเธข harness เนเธฅเนเธง เนเธกเนเนเธเน crash)
- **[ ] Owner:** Phase 2 = bind `Current`/`StartupLogLines` เธฅเธ UI (`SupportsDwmColoring`โ’เธเนเธฒเธก `UpdateTitleBarChrome`, Tierโ’Safe-Mode theme/fallback + disable toggle) + Phase 3 `Win7RegistryAdapter`

### [1.6.9] (B1c + B2: actctr_off -> HideSCAHealth + WU catalog fixes) - 2026-09-17 (BUILD OK, 0 err / 4 pre-existing warn)
- **B1c €” actctr_off (Security & Maintenance Notification) €เน blob €” ’ เนเธเน—เธเนเนเธฅเนเธง (PM override spec 08):**
  - เธเธฅเนเธเนเธซเธกเน: `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` โ’ **`HideSCAHealth`** (DWORD 32-bit) €” **1 = เธเธดเธ”/เธเนเธญเธ**, **0 = €”**
  - `ComputeActctrIsOn()` เธญเนเธฒเธ€”: `1 โ’ OFF`, `0 โ’ ON`, **เนเธกเนเธกเธตเธเนเธฒ = factory = ON** (`MissingMeansOn=true`); log `[LOAD] actctr_off: HideSCAHealth=... -> IsOn=...`
  - `ApplyActctrToggle()` €เนเธฒเธ `RegistryHelper.WriteValue("HKCU", ..., DWORD, broadcast: false)` + **เธญเนเธฒเธเธเธฅเธฑเธเธกเธฒ verify เธเธฃเธดเธ** (`ValueEquals(verify, desired)`) โ’ € = log `>> OK: ...=1 (registry verified).`; € = `BLOCKED:` เธเนเธฒเธ `ClassifyWriteFailure` + เธเธทเธ toggle •€” (เนเธกเนเนเธเธซเธ UI)
  - **เธฅเธ placeholder/เธ€”—”:** เนเธกเน€ 11 subkey + เน€ `CheckSetting` blob (`CheckedBlob`/`UncheckedBlob` เนเธกเนเธญเธขเธนเน€— apply เธญเธตเธเนเธฅเนเธง €” เน— catalog €เธกเนเนเธซเน€”)
  - **DeferredQueue • 07 (เน•):** `ApplyActctrToggle` –€ **3 ”€—เธ** = `ApplyAll_Click` / `SysDef_Click` / `OriDef_Click`; `ItemToggle_Click` € **queue-only** (• `IsPending`/`PendingState` + `_actctrPendingState`/`_hasActctrPending` + `_systemPendingStates` + RenderList €—เธ €” € registry •”)
  - Catalog เนเธซเธกเน: `Hive=HKCU`, `ValueName=HideSCAHealth`, `ValueType=DWORD`, `CfgValue=0`, `DefaultValue=1`, `OnValue=0`, `MissingMeansOn=true` (HKCU โ’ • ACL bypass)
  - **เน• `uac_off`:** `ApplyUacToggle` / `UacPolicyValues` / `ComputeUacIsOn` / `RestoreUacFromSnapshot` / €— `_hasUacPending` €”—”
- **B2 €” Windows Update category (2 ”— PM €):**
  - **Fix #1:** `wu_os` (`NoAutoUpdate` — `Policies\...\WindowsUpdate\AU`) €• **`win11`** เนเธ `SupportedOS` (`win7`,`win10` โ’ `win7`,`win10`,`win11`) €” €”–– `IsCompatible=false` โ’ เธเธฒเธ+เธเธ”เนเธกเนเนเธ”เนเธเธ Win11
  - **Fix #3:** `wu_latest` (`IsContinuousInnovationOptedIn`) เนเธฅเธฐ `wu_msprod` (`AllowMUUpdateService`) € `MicrosoftDefault` € **`null`** โ’ OriDef **เธฅเธเธเนเธฒ** (เธเนเธฒเนเธฃเธเธเธฒเธ = เนเธกเนเธกเธตเธเนเธฒ/absent • `Windows Update Category List.md`) —€€ 0 €” `OnValue`/`DefaultValue`/`MissingMeansOn` €”€
  - **เน•:** 6 – WU —€, `WuItemIds`, `WuOnValues`/`WuOffValues`, HEADSHOT/SUPERCOMBO macro + `wuPending` queue, WU service ACL-bypass (`wu_service`/`wu_medic`/`wu_uso`)
- **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE + BOM preserved €” verified `FE FF` €), `src/1MoreClick.App/Models/RegistryCatalog.cs` (UTF-8 no BOM preserved), `tests/b1c_b2_regression_test.cs` (new), `version.json` (1.6.9/b89 —3: root + `Portable/` + `OUTPUT_READY/Portable/`), `CHANGELOG.md`, `TODO.md`, `.clinerules/00_project_map.md`, `.clinerules/08_notification_toggle_spec.md` (mark superseded)
- **Verify:** backup เธเนเธญเธเนเธเน (`backups/v20260917_2022/src_snapshot.zip` + เน€” `BackgroundCfgTab.xaml.cs_20260917_2025_pre_b1c.bak`, `RegistryCatalog.cs_20260917_2025_pre_b2.bak`); force-clean `obj/`+`bin/` (เธเธ 03) โ’ `dotnet build -c Release` = **0 errors / 4 pre-existing CS0414 warnings** (2 • — 2 pass €” เธกเนเธกเธต warning เนเธซเธกเน), PostBuildCopyPortable deploy `Portable/` + `OUTPUT_READY/Portable/`
- **Tests:** `tests/b1c_b2_regression_test.cs` โ’ **45/45 PASS** (เธฃเธฑเธเธเธฑเธ `1MoreClick.exe` •— build เนเธฅเนเธง)
  - **B2 8 เธเนเธญ:** `wu_os` เธกเธต win11 เธเธฃเธดเธ (`[win7,win10,win11]`), — 8 – WU เธกเธต win11, `wu_latest`/`wu_msprod` `MicrosoftDefault=null` เธเธฃเธดเธ + semantics €” (`OnValue=1`,`DefaultValue=0`,`MissingMeansOn=false`)
  - **B1c 9 เธเนเธญ:** catalog เธเธตเน `HKCU\...\Policies\Explorer` + `HideSCAHealth` DWORD + `On=0/Off=1/MissingMeansOn=true`; mapping `absentโ’ON / 0โ’ON / 1โ’OFF` เธเนเธฒเธ `ValueEquals` •เธ assembly; **round-trip €เธฃเธดเธ€เธเธตเน** (`write 1โ’เธญเนเธฒเธเนเธ”เน 1`, `write 0โ’เธญเนเธฒเธเนเธ”เน 0`) เนเธฅเนเธง **เธเธทเธ€”€** (`before=<absent> after=<absent>`)
  - **DeferredQueue 10 เธเนเธญ (source audit):** call site 3 เธเธธเธ” = `ApplyAll_Click,SysDef_Click,OriDef_Click` €—เธ, **เนเธกเนเธกเธตเนเธ `ItemToggle_Click`**, `ItemToggle_Click` queue-only (เนเธกเนเธกเธต write call), `ApplyActctrToggle` € HideSCAHealth + verify + **เนเธกเนเธกเธต `CheckSetting`/blob** + **เน• `UacPolicyKey`**
  - **uac_off regression 10 เธเนเธญ:** catalog `uac_off` €€”— field, `UacPolicyValues` €€”— 4 เธเนเธฒ (`EnableLUA/0/1 ConsentPromptBehaviorAdmin/0/5 PromptOnSecureDesktop/0/1 EnableInstallerDetection/0/1`), `ComputeUacIsOn` semantics €”, `ApplyUacToggle` signature 3 €•€” + €— `UacPolicyValuesโ’UacPolicyKeyโ’writeโ’verify` €”, `RestoreUacFromSnapshot` เธญเธขเธนเน, `_hasUacPending` wiring เธญเธขเธนเน, เธญเนเธฒเธ UAC registry เธเธฃเธดเธเนเธ”เน
  - **catalog cross-check 4 เธเนเธญ:** entry เนเธเนเธเธฅเน `RegistryCatalog.cs` •— compile € exe (เธฃเธงเธก `uac_off` –•)
- **Smoke:** `Portable/1MoreClick.exe` โ’ ALIVE, title `1 More Click v1.6.9 (b89)`, `CRASH_EVENTS=0`
- **Owner:** เธฃเธญ verify ”• €” Tab 4 โ’ System Settings โ’ `Security & Maintenance Notification` toggle โ’ APPLY ALL โ’ € `HideSCAHealth=1` เนเธ regedit + เนเธ€• Action Center เธซเธฒเธข; – OS Update เธเธ Win11 เธเธ”เนเธ”เน + OriDef เธเธญเธ `wu_latest`/`wu_msprod` เนเธฅเนเธงเธเนเธฒเนเธ registry เธซเธฒเธขเธเธฃเธดเธ (เนเธกเนเนเธเน 0)

### [1.6.8] (LAZ6 b88: optional Deep Repair stage 2 + silent Store cache reset) - 2026-09-16 (BUILD OK, 0 err / 4 pre-existing warn)
- **LAZ6 €” LAZARUS PIT STAGE 2 (opt-in Deep Repair) + Store cache reset:**
  - **ProcessHelper overload (new, non-breaking):** `RunCommand(string cmd, int timeoutMs, Action<string> onOutput)` €” custom per-command timeout (€” hard-code 10s — DISM/SFC – kill), process-**tree** kill เธเนเธฒเธ `taskkill /t /f` € timeout, stream stdout+stderr ——”€ callback (cap 2000 —”, lock `gate` thread-safe) + เธเธทเธ message เนเธเธ truncate 150 •€ overload €”; **`RunCommand(string)` €”–•€** (regression-safe); EOL normalize € CRLF
  - **Confirm dialog (LAZ6 opt-in):** checkbox `Deep Repair (DISM + SFC, 30-60 min)` €” default **UNCHECKED**, เธชเธต `TextMutedBrush`, •เธ”เน; caption live 1s (`Deep Repair running - Ns elapsed (do not interrupt)`) เธเนเธฒเธ `DispatcherTimer` (UI thread €—เธ); – disable เธฃเธฐเธซเธงเนเธฒเธเธฃเธฑเธ; `RUN RESCUE` เธญเนเธฒเธเธเนเธฒเธเธฒเธ checkbox **เธเธ UI thread** เนเธฅเน€ flag (background เน• UI object)
  - **Runner signature:** `RunLazarusRescueAsync(bool deepRepair, Action onStage2Started)` €” stage 2 — **เธซเธฅเธฑเธ** rescue 4 เธ€” (snapshot โ’ WMI โ’ ACL โ’ CachePurge โ’ Store) เนเธฅเธฐ **เน—/เธกเน abort** เธ€”
  - **`RunDeepRepairAsync(bool restartWuauserv, bool restartUsoSvc)`** sub-steps —เธ (FAIL เธเธฑเนเธเธซเธเธถเนเธเนเธกเนเธซเธขเธธเธ”เธเธฑเนเธเธญเธทเนเธ), —เนเธญเธเธเธฃเธญเธ `try/catch`:
    - (a) `DISM /Online /Cleanup-Image /RestoreHealth` streamed live 3600s, (b) `sfc /scannow` streamed live 1800s €” output € pipeline log เธเนเธฒเธ `Log()` (LAZ2 dispatcher marshalling)
    - (c) `net stop wuauserv / UsoSvc / cryptSvc /y` โ’ •” FAIL vs **OK-SKIP** เธ”เนเธงเธข service state เธเธฃเธดเธ (`ServiceController` เธเนเธฒเธ `IsServiceRunningNow`)
    - (d) wipe **€ contents** เธเธญเธ `C:\Windows\SoftwareDistribution` + `C:\Windows\System32\catroot2` €” `Directory.Delete(child, recursive)` •€—เธ **•€”เธกเน rename/เนเธกเนเธฅเธ** (—€ System32 ACL); —– = log SKIP + เธเธทเนเธญเนเธเธฅเน เนเธฅเน•
    - (e) `net start` €— toggle • (`wu_service` / `wu_uso` capture เธเธ UI thread) + `cryptSvc` €€”เธฃเธดเธเนเธเธเธฑเนเธ (c)
    - (f) summary `[LAZARUS] Deep Repair: n/m sub-steps OK` + เธชเน€ result dialog
  - **เนเธกเนเธกเธต reboot/shutdown API เนเธ”เน** (•เธญเธเธงเธฒเธกเนเธเธฐเธเธณ reboot €€”)
  - **`wsreset.exe -i` silent Store cache reset:** เธซเธฅเธฑเธ AppX re-register เนเธ `AttemptStoreResetAsync` เธงเธดเนเธเธเนเธฒเธ overload เนเธซเธกเน (60s) €” build-machine probe เธขเธทเธเธขเธฑเธ silent (เนเธกเนเธกเธต Store window, เนเธกเนเธกเธต output) • `...\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache` เธเธฃเธดเธ; € abort (log €—เธ) โ’ `[LAZARUS] Store cache reset: OK/FAIL - variant wsreset.exe -i (silent, 60s timeout)`
  - **Result dialog:** เนเธชเธ”เธ `Deep Repair included.` €เธฑเนเธเธฃเธฑเธ stage 2 เธเธฃเธดเธ (flag เธเธฒเธ runner)
  - **เน•:** DeferredQueue/Apply mechanism, toggle —•, rescue 4 เธ€”, tabs เธญเธทเนเธ, theme, snapshot format, registry
  - **Files:** `src/1MoreClick.App/Core/ProcessHelper.cs` (CRLF), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved €” verified `FE FF` after write), `tests/laz6_stage2_test.cs` (new harness), `version.json` (1.6.8/b88 —3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`
  - **Verify:** backup เธเนเธญเธเนเธเน (`backups/BackgroundCfgTab.xaml.cs_<stamp>_pre_laz6.bak`, 530,908 bytes); force-clean obj/bin (rule 03) + dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; harness `tests/laz6_stage2_test.cs` โ’ **17/17 PASS**
    (`T3`: production call `wsreset.exe -i` เธเนเธฒเธ overload เนเธซเธกเน โ’ ok=True, silent=True, marker เนเธ LocalCache –เธฃเธดเธ, streams=0; `T2`: timeout 1500ms โ’ FAIL เนเธ 1.7s "process tree killed"; `T1` stream 3 —”; `T4` exit 3 โ’ FAIL; `T5` truncation parity old==new 154 chars; `T6` reflection signature เธเธฃเธ; `T7` dialog เธชเธฃเนเธฒเธเธเธฃเธดเธ + checkbox default UNCHECKED + ticker/caption start/stop เนเธกเน throw; `T8` result dialog เนเธชเธ”เธ "Deep Repair included.")
    + static safety audit โ’ **24/24 PASS** (delete = children only, เนเธกเนเธกเธต Move/Rename/robocopy /MIR/rd /s, เนเธกเนเธกเธต shutdown API เนเธเนเธเนเธ”, timeouts 3600/1800s, net stop 3 services, per-child SKIP, gated restarts, n/m summary, try/catch, wsreset 60s)
    + smoke `Portable/1MoreClick.exe` โ’ `PROCESS_ALIVE pid=14792 title=[1 More Click v1.6.8 (b88)]`, CRASH_EVENTS=0, killed
  - **[ ] Owner:** runtime verify Deep Repair เธเธฃเธดเธ€€ (30-60 — **เธซเนเธฒเธก interrupt**) เธเธฃเธ 6 เธเธฑเนเธ + เธ”เธน log `Store cache reset` + เธขเธทเธเธขเธฑเธเธงเนเธฒ rescue 4 เธ€”เนเธฒเธ (regression)


### [1.6.8] (LAZ5 b87: component-level WU repair script LAZ5-REPAIR) - 2026-09-14 (BUILD OK, 0 err / 4 pre-existing warn)
- **LAZ5-REPAIR €” AGGRESSIVE WU COMPONENT REPAIR (scripts/LAZ5-REPAIR.ps1, elevated only): DISM RestoreHealth (600s timeout) -> sfc /scannow -> stop wuauserv/cryptsvc/UsoSvc/WaaSMedicSvc -> force-delete SoftwareDistribution/* + System32/catroot2/* (no backup) -> regsvr32 /s wuapi/wuaueng/wuaueng1/wucltui/wups/wups2/wuweb -> start services back -> every step [LAZ5] PASS/FAIL/TIMEOUT/OK-SKIP to pipeline log + timestamped log file; WARN: 10-20 min do NOT interrupt; DO NOT: registry/toggles/tabs/theme.**
- **Files:** `scripts/LAZ5-REPAIR.ps1` (new, PSParser 1191 tokens 0 errors), `version.json` (1.6.8/b87 x3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`
- **Verify:** force-clean obj/bin, dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; script syntax check 0 errors; [ ] Owner: run elevated `scripts/LAZ5-REPAIR.ps1` (10-20 min, do NOT interrupt) + check [LAZ5] pipeline log
### [1.6.8] (LAZ3 b84: fresh snapshot + warnings + cache robustness) - 2026-09-14 (BUILD OK, 0 err / 4 pre-existing warn)
- **LAZ3 €” LAZARUS PIT: FRESH SNAPSHOT + WARNINGS + CACHE ROBUSTNESS (BackgroundCfgTab only):**
  - **Snapshot (owner decision — lost เนเธเนเธฅเนเธง):** •” `HasSnapshot()` reuse branch เธญเธญเธเธเธฒเธ `EnsureRescueSnapshot()` €” — RUN RESCUE €เธเธฅเน€ `snapshots\lazarus_rescue_<yyyyMMdd_HHmmss>.json` (payload €” `_allItems` WYSIWYG + pending overlay) + log path เธเนเธฒเธ pipeline; เน€เธกเน auto-delete
  - **Confirm dialog warning (TextMuted 12px):** "Warning: Windows Update cache will be moved to a backup folder. Pending updates may need to re-download."
  - **Post-run notice modal:** `LazarusResultDialog : Window` (code-only) €” scrim + card `BgMainBrush` radius 16 + app shadow (10/3/0.15 € dialog เธญเธทเนเธ), info icon `AccentBrush` (circle + "i" cutout EvenOdd), title "LAZARUS PIT", body 2 เธเธฃเธ“เธต: all pass โ’ "All steps completed. A reboot is recommended to apply changes." / some fail โ’ "Some steps failed. Check the pipeline log. A reboot may still help." + เธเธธเนเธก OK (accent-filled pill); **NEVER call reboot APIs** €” เธเนเธเนเธญเธเธงเธฒเธกเนเธเธฐเธเธณ
  - **Cache robustness (เธเธฒเธ b81 runtime log):**
    - `net stop` เธเธถเนเธ "service is not started" โ’ log `[LAZARUS] CachePurge: {svc} OK-SKIP (service is not started).` — error
    - cryptSvc เธซเธขเธธเธ”เนเธกเนเนเธ”เน โ’ log `SKIP catroot2 rename (cryptSvc holding lock - continue)` + continue €” **เนเธกเน FAIL**
    - wuauserv start € error 2186 โ’ log waiting 3s, `Thread.Sleep(3000)`, retry เธ€” ’ log เธเธฅ retry
  - **เน•:** Revive step, WMI/ACL/Store, tabs เธญเธทเนเธ, theme, DeferredQueue/Apply mechanism
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 BE BOM preserved), `version.json` (1.6.8/b84 —3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`
  - **Verify:** force-clean obj/bin, dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; [ ] Owner: runtime verify rescue เธเธฃเธดเธ (snapshot file — run, notice modal — 2 เธเธฃเธ“เธต, log OK-SKIP/SKIP/retry)

### [1.6.8] (LAZ2 b81: cache-purge thread bug fix + hard-disable revive) - 2026-09-14 (BUILD OK, 0 err / 4 pre-existing warn)

- **LAZ2 €” LAZARUS PIT: THREAD BUG FIX + HARD-DISABLE REVIVE STEP (BackgroundCfgTab only):**
  - **Thread bug fix (Cache Purge FAIL "calling thread cannot access this object"):** root cause = `Log()` € `LogText.Text` / `LogScroll` (WPF UI objects) • เธเธฒเธ `Task.Run` background thread; fix = `Log()` marshal เธเนเธฒเธ `Dispatcher.CheckAccess()` โ’ `Dispatcher.Invoke(() => AppendLogLine(...))` (เนเธขเธ `AppendLogLine` helper); `AttemptCachePurgeAsync` € signature เธฃเธฑเธ `restartWuauserv`/`restartUsoSvc` — capture เธเธ UI thread (`IsToggleOn`) เธเนเธญเธ background work €” background thread เน• `_allItems` VMs •; WMI/ACL/CachePurge/Revive/Store helper €” `Task.Run` wrapping sync €”
  - **New step "Hard-Disable Revive"** (เธซเธฅเธฑเธ ACL Reset, เธเนเธญเธ Cache Purge): `AttemptReviveAsync` €” engine pass •เนเธฒ 8 เธฃเธฒเธขเธเธฒเธฃ category "wu" (wu_os/wu_store/wu_latest/wu_driver/wu_msprod/wu_service/wu_medic/wu_uso) € System Default เธเนเธฒเธ **เธเธฅเนเธ toggle engine €”** (`RegistryCatalog` + `GetValueToApply(item,true)` + routing €” `ApplyToggle`: WuServiceIds/RequiresAclBypass โ’ `WriteValueWithAclBypass`) + verify per item; raw pass เธเธฑเธเธเธฑเธ start types: wuauserv=Manual(3), UsoSvc=Manual(3), cryptSvc=Auto(2), WaaSMedicSvc=Manual(3) €” log `[LAZARUS] Revive coverage: wuauserv=engine(3), WaaSMedicSvc=engine(3), UsoSvc=raw(3; engine gave 2), cryptSvc=raw(2)`; result line เธเนเธฒเธ pipeline €”: `[LAZARUS] Hard-Disable Revive: PASS/FAIL - ...`
  - **New order:** snapshot -> WMI -> ACL -> **Revive** -> CachePurge -> Store -> summary (เธขเธฑเธ independent 5 เธเธฑเนเธ เนเธกเน abort เธเธ partial failure)
  - **Legacy capture:** `CaptureReviveSpecs()` เธชเธฃเนเธฒเธ `ReviveItemSpec` (immutable POCO) เธเธ UI thread €” background thread เน€เนเธฒ snapshot
  - **Confirm dialog:** € bullet `Re-enables hard-disabled Windows Update (services + policies)`
  - **เน•:** category logic, tabs เธญเธทเนเธ, startup tab, DeferredQueue/Apply mechanism, rescue internals €—
  - **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 preserved), `version.json` (1.6.8/b81 —3: root + Portable + OUTPUT_READY/Portable), `CHANGELOG.md`, `TODO.md`, `tests/laz2_thread_test.cs` (backend thread-pattern verification), `scripts/build_release.ps1` (EXITCODE capture)
  - **Verify:** force-clean obj/bin, dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; backend thread test `tests/laz2_thread_test.exe` โ’ `THREAD-TEST: PASS - 2 rescue passes, 200 log lines, no cross-thread exception`; [ ] Owner: runtime verify rescue —2 €เธเธฃเธดเธ (• shell เนเธกเนเธกเธต elevate interactive session)
### [1.6.7] (LAZ1 b80: LAZARUS PIT danger zone + confirm dialog) - 2026-09-13 (BUILD OK, 0 err / 4 pre-existing warn)

- **LAZ1 €” LAZARUS PIT DANGER ZONE + CONFIRM DIALOG (BackgroundCfgTab + ThemeLibrary only):**
  - **Tokens:** `ThemeLibrary.cs` € `Danger` / `DangerBg` (light/dark pairs, เนเธกเนเธเธนเธ accent/mood): light `#C4373C` / `#F6D5D6`, dark `#E06C75` / `#4A2B2C` €” expose เธเนเธฒเธ `Palette` + `Set1Palette`; `StartupTab.xaml.cs` `ApplySet1Palette()`/`ApplySet2Palette()` € `DangerBrush`/`DangerBgBrush` live; `Styles.xaml` € fallback brushes (UTF-16 BOM preserved)
  - **Sidebar:** –” `CatRescue` RadioButton เธญเธญเธเธเธฒเธ category list; € 1px separator (BorderBrush token) + standalone Button `LazarusPitBtn` €” CornerRadius 12, Background `DangerBgBrush`, Border 2px `DangerBrush`, lifebuoy icon (ring + 4 spokes Path) เธชเธต `DangerBrush` + เธเนเธญเธเธงเธฒเธก "LAZARUS PIT" bold `DangerBrush`; category logic/Tag เธญเธทเนเธเน เน•
  - **Confirm dialog:** `LazarusConfirmDialog : Window` (code-only) €” scrim semi-transparent (NO real blur), card `BgMainBrush` radius 16 + app shadow (10/3/0.15 € ModernDialogBase), warning triangle `DangerBrush`, title "LAZARUS PIT Rescue" `TextPrimaryBrush` bold, desc "Snapshot current settings, then restore rescue defaults." `TextMutedBrush`, bullets —2 `TextMutedBrush`, เธเธธเนเธกเธเธงเธฒ CANCEL (outline muted/transparent) + RUN RESCUE (filled `DangerBrush` white, radius full) €” ”€ icon + RUN button; CANCEL/Esc/overlay click เธเธดเธ”เนเธ”—; — surface เนเธเน `SetResourceReference` โ’ live theme switch recolors dialog —€”
  - **RUN RESCUE sequence:** (a) snapshot เธ€ €” reuse `SnapshotManager` API – `snapshot.json` เธเนเธฒเธ exe เธญเธขเธนเนเนเธฅเนเธ –เธกเธต export current settings (เธเธฒเธ `_allItems` WYSIWYG เธเธฃเนเธญเธก pending overlay) เนเธ `snapshots\lazarus_rescue_<timestamp>.json` + log path —เน; (b) เธฃเธฑเธ rescue logic €” 4 เธเธฑเนเธ UNCHANGED (WMI/ACL/CachePurge/Store); (c) result lines เธเนเธฒเธ `Log()` writer €”; (d) dialog เธ€” (เธเธธเนเธก disabled) เธเธเธเธเธเนเธญเธขเธเธดเธ”
  - **เน•:** category logic, tabs เธญเธทเนเธ, startup tab, persistence format (snapshot.json format €”), rescue internals, DeferredQueue/Apply mechanism
  - **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/Resources/Styles.xaml` (UTF-16 preserved), `src/1MoreClick.App/Views/BackgroundCfgTab.xaml`, `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 preserved), `version.json` (b80 —3: root + Portable + OUTPUT_READY/Portable)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - **Verify:** smoke launch `Portable/1MoreClick.exe` PROCESS_ALIVE (pid=4680, title "1 More Click v1.6.7 (b80)") โ’ killed; [ ] Owner: runtime verify dialog (light/dark/set2 + live switch เธเธ“เธฐ dialog €”) + CANCEL/Esc/overlay + snapshot path log

### [1.6.7] (T6i b79: logo+banner matched to master mock) - 2026-09-10 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6i €” LOGO + BANNER MATCHED TO MASTER MOCK (StartupTab only):** เธเธฃเธฑเธ layout เธเธญเธ left hero panel เธเธฒเธ StackPanel (VerticalAlignment=Center) € absolute positioning (Grid + Margin) • master mock — PM เธงเธฑเธ””• (content-area relative, default window 1280x768):
  - **logo:** Height 90โ’100, Margin left 64 top 87 (Width auto, Stretch=Uniform)
  - **BannerArt:** Height 90โ’Width 680 (Height auto, Stretch=Uniform), Margin left 27 top 167
  - **terminal block:** move VERTICAL ONLY to top 480 (x unchanged) €” banner bottom = 167+~293 = ~460, must not overlap; mock gap ~20
  - **เธเธฅเนเธ:** € outer container เธเธฒเธ StackPanel € Grid (VerticalAlignment=Top) เนเธฅเธฐเนเธเน Margin เธชเธณเธซเธฃเธฑเธ absolute positioning เธเธญเธ logo, BannerArt, เนเธฅเธฐ terminal block
  - **เน•:** banner Source switching (T6g), terminal block internal structure (T6d), right action panel, theme panel, tabs เธญเธทเนเธ, dialogs, logic, MoodToneArt, ThemeLibrary
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (layout change), `version.json` (b79 —3: root + Portable + OUTPUT_READY/Portable)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - [ ] Owner: runtime verify logo เนเธฅเธฐ banner •• master mock (•เธ + เธเธเธฒเธ”)



- **T6g €” BANNER ARTWORK PER THEME (StartupTab only):** —— live-font banner TextBlocks (Bundy/Janetta) เธ”เนเธงเธข `<Image x:Name="BannerArt" Stretch=Uniform>`. Banner • theme state:
  - SET1 (accent): `accent_0{index+1}_{dark|light}.png` (8 เนเธเธฅเน €” isDark เธเธฒเธ ThemeManager)
  - SET2 (mood+tone): `{mood}_0{tone+1}.png` (16 เนเธเธฅเน €” เธกเนเธกเธต dark/light suffix)
  - Fallback: `accent_01_{dark|light}.png` –เธฅเนเนเธกเนเธเธ (เนเธกเน crash, report missing names)
  - **เธเธฅเนเธ:** `UpdateBannerArt()` €— theme state change point: `ApplySet1Palette()`, `ApplySet2Palette()`, `ThemeBtn_Click()`, `Accent_Click()`, `Mood_Click()`, `ToneSwatch_Click()`, `LoadAndApplyPersistedTheme()` (— set1 + set2 restore paths)
  - **เน•:** terminal block, logo, theme panel, tabs เธญเธทเนเธ, dialogs, logic, MoodToneArt, ThemeLibrary
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (TextBlocks โ’ Image), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (UpdateBannerArt + 7 calls), `src/1MoreClick.App/1MoreClick.App.csproj` (24 Resource entries), `Resources/Images/banner/` (24 PNGs), `version.json` (b78 —3: root + Portable + OUTPUT_READY/Portable)
  - **PNG:** 24 เนเธเธฅเนเธเธฑเธ”เธฅเธญเธเธเธฒเธ `assets/banner/` โ’ `Resources/Images/banner/` (byte-identical)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
  - [ ] Owner: runtime verify banner –• accent/mood/tone/light/dark/system


### [1.6.7] (T6f b76: terminal fonts +2) - 2026-09-09 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6f €” TERMINAL FONTS +2 (StartupTab only):** Line A 16โ’18, Line B 15โ’17, Line C 16โ’18. ALL positions unchanged (Line B top stays 43, dot stays 46, chip frame stays (16,34) 275—40). Verified Line B + dot still sit inside chip (17px text from y43 bottom โ63 < chip bottom 74; dot bottom 56 < 74).
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b76 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260909_1730/StartupTab.xaml.bak`
  - **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T6e b75: nudge terminal Line B up) - 2026-09-09 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6e €” NUDGE LINE B UP (StartupTab only):** Line B text (64,46) โ’ (64,43); dot (46,49) โ’ (46,46) €” move up 3px inside chip. Chip frame and ALL other layers DO NOT MOVE (chip stays (16,34) 275—40; Line A, Line C unchanged).
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b75 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260909_1705/src_snapshot.zip` (4.41 MB)
  - **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T6d b74: terminal block polish per owner mock) - 2026-09-09 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6d €” TERMINAL BLOCK POLISH (StartupTab only):** เธเธฃเธฑเธ geometry เธเธญเธ fake-chip block • owner mock €” container 400—110 (was 100), chip 275—40 (was 34) เธชเธนเธเธเธถเนเธ + € BgBarBrush โ’ TextMutedBrush Opacity=0.15 (tint •” page bg เธเธฑเธ”เธเธถเนเธ); Line A @ (26,6) font 16 (was 15 @16,16); dot @ (46,49) + Line B @ (64,46) font 15 (was 14 @46,40/64,36) €” vertically centered เนเธ chip (center Y=54); Line C @ (46,80) font 16 (was 15 @16,74) €” indent chip+30 เนเธฅเนเธง close under chip ~6px
  - **Checklist (owner complaints fixed):** (1) chip •” page bg เธเธฑเธ”เธเธถเนเธ + เธชเธนเธ 40px; (2) gap Line A bottom โ’ chip top ~8px (was overlapping/too tight); (3) dot+Line B vertically centered เนเธ chip (center Y=54); (4) Line C indent chip+30 + close under chip ~6px (was flush-left/floating); (5) fonts +1-2px ——”
  - **Offsets (เธชเธณเธซเธฃเธฑเธ PM fine-tune):** container 400—110 @ tab (36,388.15); chip 275—40 @(16,34) radius 8 TextMutedBrush Opacity=0.15; dot 10—10 @(46,49); LineA @(26,6) font 16; LineB text @(64,46) font 15; LineC @(46,80) font 16
  - **เน•:** banner, logo, theme panel, tabs เธญเธทเนเธ, dialogs, ThemeLibrary, logic, .cs เนเธเธฅเน, brushes เธญเธทเนเธ (XAML-only + version.json)
  - **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b74 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260909_1640/src_snapshot.zip` (4.42 MB)
  - **Verify:** Smoke `Portable/1MoreClick.exe` PROCESS_ALIVE 5s โ’ killed
  - **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T6c b72: hero fake-chip code block per owner mock) - 2026-09-08 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6c €” FAKE CHIP CODE BLOCK (owner mock, addendum):** € subtext 2 —” + BUILD_STATUS chip €” (dot + "BUILD_STATUS: READY // ...ENGINE_v1.2") เธญเธญเธ โ’ Block เนเธซเธกเนเนเธ hero panel เธ”เนเธงเธข **ABSOLUTE positioning** (Grid 400—100 + explicit margins + Panel.ZIndex), เนเธกเนเนเธเน padded container:
  - **Z0 €” fake chip:** `Border` BgBarBrush, CornerRadius 8, fixed **275—34 @ (16,28)**
  - **Z1 €” Line A:** `= ["lazy_click", "lazy_work", "still_best_job"] => {` (Pixelify Sans 15 / TextMutedBrush) @ **(16,16)** €” € chip, —เธเธ (text bottom 34 > chip top 28 โ’ overlap ~6px; pixel-proof 459 ink เนเธ bandเธเธญเธเธเธ)
  - **Z1 €” Line B:** Ellipse dot 10—10 **AccentBrush LIVE** @ **(46,40)** = chip.left + 30 (indent 30px) •” `WORK_SMART && {"NOT_HARD"}=;` (Pixelify Sans 14 / TextPrimaryBrush) @ **(64,36)** €” vertically centered เธเธ chip (44.4 vs 45); text เธญเธฒเธ overflow เธเธญเธ chip €” € The LOOK เนเธกเนเนเธชเน padding
  - **Z1 €” Line C:** `}` (Pixelify Sans 15 / TextMutedBrush) @ **(16,74)** €” • chip, indent เธเธฑเธ”เธเธฑเธ Line A
  - **Offsets (เธชเธณเธซเธฃเธฑเธ PM fine-tune):** container 400—100 @ tab (36,388.15); chip 275—34 @(16,28) radius 8; dot 10—10 @(46,40); LineA @(16,16); LineB text @(64,36); LineC @(16,74)
- **Font €” Pixelify Sans (เนเธซเธกเน):** Google Fonts OFL `PixelifySans[wght].ttf` โ’ `Resources/Fonts/PixelifySans-Regular.ttf` + `<Resource>` เนเธ csproj; family name verified via GlyphTypeface = **"Pixelify Sans"** (en-US); runtime resolves `/1MoreClick;component/Resources/Fonts/#Pixelify Sans` €” no FONT-DEBT
- **Theme-aware:** — brush € DynamicResource (TextMutedBrush/TextPrimaryBrush/AccentBrush dot) โ’ recolor live — tone/accent/mood/theme + restore-from-registry
- **เน•:** banner T6, theme panel, tabs เธญเธทเนเธ, dialogs, logic, .cs เนเธเธฅเน (XAML-only + csproj + font)
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/1MoreClick.App.csproj`, `src/1MoreClick.App/Resources/Fonts/PixelifySans-Regular.ttf` (เนเธซเธกเน), `version.json` (b72 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1944/src_snapshot.zip` (4.08 MB)
- **Verify:** harness `scripts/_tmp/T6c_verify.cs` €” **39/39 PASS** (geometry/z-order/brushes/font-path/pixel proof); bincheck exe €” `Pixelify Sans`, `WORK_SMART`, `still_best_job` FOUND, `BUILD_STATUS` gone; Smoke `Portable/1MoreClick.exe` PROCESS_ALIVE 10s
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
### [1.6.7] (T5k b71: arrow restored + theme box spacing rebalanced) - 2026-09-08 (BUILD OK, 0 err / 4 pre-existing warn)

- **T5k - ARROW RESTORED (ROOT CAUSE proven, not guessed):** b70 arrow vanished because MoodToneContainer (fixed-height 324 Grid) has a render surface clipped at its RenderSize bottom edge - everything drawn below y=324 is cut off. Proven by harness scripts/_tmp/T5k_diag.cs: b70 expanded arrow at container-relative y 321-339 > 324 -> ink=4/84 (invisible); sweep container.Height=333+ -> ink returns 50-57; union.Effect / ZIndex / ClipToBounds experiments all ruled out. Fix: container Height 324->372 + bottom margin 0->-48 (flow advance 372-36-48 = 288 = before -> zero layout shift) -> render surface covers the expanded box (366px) + 6px headroom -> expanded triangle ink=57/84 (was 4), collapsed ink=63/84 - arrow visible in BOTH states.
- **T5k €” SPACING TABLE (spec T5k; verify 27/27):** panel Padding `12,12,12,8`; header artworkโ’row1 = pad-top 12 + row1 top-margin 12 = **24**; row gaps (1โ’2, 2โ’3, 3โ’4) = **18** uniform; tone rowโ’arrow = **10**; arrowโ’box bottom edge = **8**; side padding = **12**
- **T5k €” FIT:** tone row เธญเธขเธนเนเนเธ panel (row4Bottom 238 < innerBottom 267), arrow เธญเธขเธนเนเนเธ panel (248€“266), panel bottom 365 < container 372 โ’ เนเธกเนเธกเธตเธเธฒเธฃ clip; UNION shadow = card.ActualHeight + panel.ActualHeight = 364 €” resize เธซเธฅเธฑเธ show arrow (b70 bug: เธงเธฑเธ”เธเนเธญเธ โ’ union เธชเธฑเนเธ 28px €• arrow)
- **T5k €” GAP-TO-START:** panel 276px โ’ expanded bottom (runtime) = 365; JustRunIt top margin 44โ’**58** โ’ gap = 382โ’365 = **17px** (โฅ16 spec)
- **KEEP:** single-box look (seamless), arrow-only toggle (handler €”), zero layout shift (verify 6d: START flow top 346 == 346 เธฃเธญเธเนเธ-เธเธฅเธฑเธ), selection logic, opacity 0.2, bk/wh switch, live ActualHeight margin, banner T6
- **เน• (• spec):** ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, colors
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (container 372/โ’48, panel pad 12,12,12,8 + margin โ’48, row margins 18—3, arrow margin 10, START margin 58), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (`PanelUnclipBottomMargin = โ’48`, arrow visibility เธเนเธญเธ size union shadow), `version.json` (b71 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1614/src_snapshot.zip` (4.04 MB)
- **Verify:** harness `scripts/_tmp/T5k_verify.cs` €” **27/27 PASS**; b70 diagnostic `scripts/_tmp/T5k_diag.cs` เนเธชเธ”เธ ink=4 (arrow €) vs เธซเธฅเธฑเธ fix 57
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T5j b70: unified theme box + bottom arrow + symmetric rows) - 2026-09-08 (BUILD OK, 0 err / 0 warn)

- **T5j €” KILL THE SEAM (expanded = ONE box):** expanded โ’ `MoodToneCard` Effect=null + BorderThickness `1,1,1,0` (เนเธกเนเธกเธต border เธฅเนเธฒเธ) + CornerRadius `16,16,0,0`; `MoodTonePanel` Effect=null + BorderThickness `1,0,1,1` (เนเธกเนเธกเธต border เธเธ) + CornerRadius `0,0,16,16` โ’ € (เธชเธงเนเธฒเธ/เธกเธทเธ”) —•; collapsed โ’ card/panel Effect เธเธทเธเธเนเธฒเธ `ClearValue(EffectProperty)` (NeoCard style setter reapply) + BorderThickness=1 + CornerRadius=16
  - **UNION SHADOW (deviation •):** Effect เธซเนเธฒเธกเนเธชเนเธเธ fixed-324 Grid •  €” T5i เธเธดเธชเธนเธเธเนเนเธฅเนเธงเธงเนเธฒ Effect render subtree เธฅเธ surface เธเธเธฒเธ” RenderSize (324px) โ’ panel —• cap 28px (arrow + tone row เธฅเนเธฒเธ) เธเธฐเน”•”เธณ โ’ one outer shadow เธเธญเธ union เธกเธฒเธเธฒเธ underlay เนเธซเธกเน `MoodToneUnionShadow` (Border ZIndex -1, Width 320, Background BgBarBrush, CornerRadius 16, Effect = NeoCard params €” Opacity halved 0.25โ’**0.125**, Height live = card.ActualHeight + panel.ActualHeight • expand, Collapsed •) €” silhouette underlay = union เธเธญเธ”เธต โ’ €€”€” €—•
- **T5j €” ARROW AT BOTTOM:** € `MoodToneArrowBtnPanel` เนเธ panel • row 4 (hit area 28x18, Margin-top 14, Path เธซเธกเธธเธ 180ยฐ = เธเธตเนเธเธถเนเธ, Click เนเธเน handler €” `MoodToneArrowBtn_Click`); expanded โ’ card arrow `Collapsed` (**เนเธกเนเธกเธต arrow —•**) + panel arrow `Visible`; collapsed โ’ card arrow เธเธฅเธฑเธเธกเธฒ (เธเธตเนเธฅเธ) + panel arrow เธเนเธญเธ
- **T5j €” ROWS UP + SYMMETRIC (G=14):** panel Padding `24,16,24,16` โ’ **12** (—”เธฒเธ); row1 Margin `0,0,0,16` โ’ **`0,2,0,14`** (gap artwork bottom โ’ row1 top = 12+2 = **14**); row2/row3 Margin bottom 16 โ’ **14**; row4 bottom 0 (€”); row4 โ’ arrow = **14** โ’ G=14 —เธงเธ
- **T5j €” GAP-TO-START:** panel เธชเธนเธเธ€ 262px (border 2 + padding 24 + rows 160 + gaps 14—4=56 + row1 top 2 + arrow 18) โ’ expanded bottom = 90+262 = **352**; JustRunIt Margin top 32 โ’ **44** โ’ gap = (324+44)โ’352 = **16px** (โฅ16 • spec; – 32 € 4px)
- **KEEP เธเธฃเธ:** arrow-only toggle (card + panel arrow เนเธเน handler €”), zero layout shift (Grid เธขเธฑเธ fix 324, panel € overlay ZIndex 10 + unclip -16 €”), selection logic, opacity 0.2, bk/wh switch (TextPrimaryBrush), live ActualHeight margin, banner T6 เน•
- **เน• (• spec):** ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, เธชเธต, logic
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b70 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1514/src_snapshot.zip` (4.03 MB)
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 0 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- Owner runtime verify pending: expanded €เธ€” (€—•), €€” union, arrow เธเธตเนเธเธถเน• row 4 (เนเธกเน— joint), gaps 14 uniform, gap-to-START 16px, collapsed arrow เธเธตเนเธฅเธ 88px card


### [1.6.7] (T6 b69: banner with real fonts Bundy Yellow + Janetta Silloam) - 2026-09-08 (BUILD OK, 0 err / 4 pre-existing warn)

- **T6 €” Banner with real fonts:** เธฅเธ TextBlock "1 MORE CLICK" (Black 52) €” ’ เน€ 2 —” เธชเธก 2 •:
  - Line 1: "1 MORE" (Bundy Yellow Solid, 60px, TextPrimaryBrush) + "TIME" (Janetta Silloam, 54px, TextPrimaryBrush)
  - Line 2: "NO" (Janetta Silloam, 54px, TextPrimaryBrush) + "MORE CLICK" (Bundy Yellow Solid, 60px, **AccentBrush**)
  - **Fonts embedded (3 เนเธเธฅเน โ’ `Resources/Fonts/` + `<Resource>` เนเธ csproj €” €” SignPainter):** `BndyYlwHS.ttf` (family "Bundy Yellow HollowShadowed" €” • spec • *เนเธกเนเนเธเน* เนเธเน€), `BndyYlwSolid.ttf` (family "Bundy Yellow" €” **•—เน = SOLID variant**), `Janetta Silloam.ttf` (family "Janetta Silloam"). Family names resolve เธเนเธฒเธ WPF GlyphTypeface (เธงเธฑเธ”เธเธฃเธดเธ €”)
  - **Baseline sync (ground truth เธงเธฑเธ”เธเธฃเธดเธเธ”เนเธงเธข FormattedText .NET48):** Bundy@60 baseline = **54.0px** / Janetta@54 baseline = **48.6px** โ’ Janetta —• `TranslateTransform Y=+5.4` (เธฅเธเธฅเนเธฒเธ), Bundy `Y=0` โ’ baseline •— 54.0px — 2 —”; word gap = Margin 10px
  - **COLOR SYNC:** "MORE CLICK" เนเธเน `{DynamicResource AccentBrush}` €” ApplySet1Palette/ApplySet2Palette € AccentBrush เธญเธขเธนเน— path (tone/accent/mood/theme click + restore-from-registry load) โ’ recolor live — mood/tone light+dark **เนเธ”เธขเน•”€**
  - €”: subtext ("lazy click..." / "WORK SMART, NOT HARD"), BUILD_STATUS chip, เนเธเธฃเธเธชเธฃเนเธฒเธ hero panel
- **เน• (• spec):** theme panel, tabs, dialogs, logic, ThemeLibrary values, code-behind
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/1MoreClick.App.csproj`, `Resources/Fonts/{BndyYlwHS,BndyYlwSolid,Janetta Silloam}.ttf` (เนเธซเธกเน —3), `version.json` (b69 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260908_1438/src_snapshot.zip` (3.50 MB)
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- Owner runtime verify pending: •”–•— 2 —”, baseline •, "MORE CLICK" €เธชเธต live • tone/accent — mood light+dark

### [1.6.7] (T3e b68: darker muted text for earth/ocean) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **T3e €” darker muted text for earth/ocean:** unselected tab labels (iamgroot/jumper/puzzle/autopilot, MainWindow) + puzzle sidebar category labels (BackgroundCfgTab) เนเธเน `PillBtn` style €” €” unselected `Foreground` €” `{DynamicResource TextSecondaryBrush}` (light `#475569` / dark `#94A3B8`) เธญเนเธฒเธเธขเธฒเธเธเธเธเธทเนเธ SET2 earth (`#C9C5BD`) / ocean (`#7FA3B8`) € palette writers €€ TextSecondaryBrush โ’ €€ token เนเธซเธกเน `TextMuted`:
  - `ThemeLibrary.cs` €” € token `TextMuted` (owner values): set1 light / smooth = `#475569` (เธเธ muted hex €”), set1 dark / neon = `#94A3B8` (€”), earth = `#4E5A64`, ocean = `#2E4356`; expose เธเนเธฒเธ `Palette.TextMuted` + `Set1Palette.TextMuted`
  - `Styles.xaml` €” `PillBtn` unselected `Foreground` โ’ `{DynamicResource TextMutedBrush}` (selected = OnAccentBrush / hover = AccentBrush เน•; UTF-16 LE BOM preserved FF FE)
  - `StartupTab.xaml.cs` €” `ApplySet1Palette()` + `ApplySet2Palette()` € `TextMutedBrush` (load/restore path € 2 •เนเธฅเนเธง โ’ เธเธฃเธญเธเธเธฅเธธเธก)
- **เน• (• spec):** selected tab/category styles, TextPrimary, OnAccent, backgrounds, logic, tabs เธญเธทเนเธ, dialogs, banner
- **Verification:** CLI harness `scripts/_tmp/T3e_harness.cs` **42/42 PASS** (SET1 light/dark + 4 moods — 4 tones — light/dark + fallback + regression TextPrimary/OnAccent)
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `src/1MoreClick.App/Resources/Styles.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b68 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1805/src_snapshot.zip` (3.50 MB).
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: mood earth/ocean โ’ unselected tab + sidebar category labels เธญเนเธฒเธเธเธฑเธ”เธเธเธเธทเนเธ Base.

### [1.6.7] (T-SHADOW b67: halve shadow intensity app-wide) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **T-SHADOW €” Halve DropShadowEffect Opacity app-wide (visual only):** multiplied every `DropShadowEffect.Opacity` by 0.5 across 4 files / 9 instances:
  - `Resources/Styles.xaml` €” NeoCard (0.5โ’0.25), NeoBtn normal (0.5โ’0.25), NeoBtn pressed (0.5โ’0.25), ToggleSwitch thumb (1โ’0.5), ItemRow (1โ’0.5)
  - `Views/StartupTab.xaml` €” hero panel border (0.8โ’0.4), START button (0.9โ’0.45)
  - `Views/ForegroundTab.xaml` €” text-block effect (0โ’0, unchanged since 0—0.5=0)
  - `Views/BackgroundCfgTab.xaml.cs` €” code-behind DropShadowEffect (0.3โ’0.15)
  - BlurRadius / ShadowDepth / Direction / Color unchanged; no logic, colors, layout, theme, tab, dialog, or banner changes.
  - Build Release 0 errors / 4 pre-existing CS0414; deployed Portable/ + OUTPUT_READY/Portable/; version.json b67 —3.

### [1.6.7] (T4 b66: persist theme selection) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **T4 €” Persist theme selection across restarts:** `StartupTab.xaml.cs` €” registry storage `HKCU\Software\1MoreClick\Theme` (values: `activeSet` SZ set1/set2, `mode` SZ light/dark/system, `accentIndex` DWORD 0-3 = Teal/Blue/Red/Purple, `mood` SZ, `toneIndex` DWORD 0-3).
  - **ON LOAD** (`LoadAndApplyPersistedTheme`): read + validate/clamp (rule 06 fallback to defaults set1+light+accent0+smooth+tone0 on missing/garbage), then apply EXACTLY like the last live click €” set1 path โ’ `SetAccent`+`ApplySet1Palette`+`UpdateThemeButtonStates` (mood/tone rows fade 0.2); set2 path โ’ `ApplySet2Palette`+`ClearThemeButtonHighlight`+`ClearAccentHighlight`+`UpdateMoodButtonStates`+`RefreshToneSwatches`. Writes all 6 palette keys + DWM title bar chrome + MoodToneArt bk/wh switch.
  - **ON EVERY selection change** (ThemeBtn_Click / Accent_Click / Mood_Click / ToneSwatch_Click): `SavePersistedTheme` writes current state. Accent_Click also tracks `_activeAccentIndex`.
  - **set2 restored** = pixel-identical to pre-close (title accent, on-accent contrast, faded rows).
- **Verification:** CLI harness `scripts/_tmp/T4_harness.cs` 33/37 PASS (registry roundtrip + clamp + partial key); runtime harness `scripts/_tmp/T4_runtime.cs` 21/21 PASS €” scenario A set2+neon+tone3โ’accent `#FF6D00`/onAccent `#363636`/neon surfaces; B set1+light+Blueโ’row1 highlighted/mood-tone faded 0.2/light artwork; C no-registryโ’Teal default.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b66 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1357/src_snapshot.zip`.
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: neon+orange โ’ close โ’ reopen โ’ title orange + on-accent dark gray; set1 blue โ’ close โ’ reopen โ’ set1 blue active + set2 rows faded 0.2.

### [1.6.7] (T5i b65: unclip tone row + START lower) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **ROOT CAUSE (proven, not guessed):** tone row clipped at panel bottom edge = **เนเธกเนเธกเธต Height/MaxHeight/clip เธเธ `MoodTonePanel` Border เธซเธฃเธทเธญ inner StackPanel €** €” ••เธฃเธดเธเธเธทเธญ fixed-324 container Grid (•• T5b € zero layout shift) — arrange slot เธเธญเธ panel € `324 โ’ 88 = 236px` “— panel content •เธฒเธฃ **242px** (border 2 + padding 32 + rows 56+24+48+32 = 160 + gaps 16—3 = 48) โ’ deficit 8px —เธฅเนเธฒเธ; `DropShadowEffect` เธเธญเธ NeoCard — panel – render เธฅเธ surface เธ”€— arrange bounds —”เธ cap โ’ tone circles –•”—เธฅเนเธฒเธ panel (screenshot b64).
- **UNCLIP (T5i):** neutralize cap เธ”เนเธงเธข negative bottom margin €” `MoodTonePanel` Margin `0,88,0,0` โ’ **`0,88,0,-16`** (slot = 324โ’88+16 = 252 โฅ 242) โ’ panel **size •€€• 242px**: เธเธฃเธ 4 – + bottom padding 16 + border เธฅเนเธฒเธ เธญเธขเธนเนเนเธเธเธฃเธญเธ panel €; overflow 6-8px เธงเธฒเธ”• container € overlay (ZIndex 10 + ClipToBounds=False เธกเธตเธญเธขเธนเนเนเธฅเนเธง) €” Grid เธขเธฑเธ fix 324 โ’ **zero layout shift €”**.
- **CODE-BEHIND (T5i):** `StartupTab.xaml.cs` €” € const `PanelUnclipBottomMargin = -16` + toggle handler € Margin € `new Thickness(0, MoodToneCard.ActualHeight, 0, PanelUnclipBottomMargin)` (€” bottom = 0 เธเธฐ reset cap ——” toggle). live ActualHeight margin €” (เน€• bottom).
- **START LOWER (T5i):** `JustRunIt` Margin `0,24,0,16` โ’ **`0,32,0,16`** €” panel bottom (runtime) = card ActualHeight 90 (incl. border 1—2) + panel 242 = 332; START top = 324 + 32 = 356 โ’ **gap = 24px** (€” margin 24 โ’ gap 18).
- **KEEP (• spec):** spacing symmetric €” Padding `24,16,24,16` €”, row gaps 16 uniform €”; collapsed card **88px** เน•; single-box cornerRadius, arrow-only toggle, zero layout shift (fixed-324 container เน•), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin (fallback top `0,88` €”).
- **เน• (• spec):** ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, colors, logic (code-behind เน€ margin-glue 1 —” + const €” • logic).
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b65 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1339/src_snapshot.zip` (3.49 MB).
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: expand โ’ tone circles + bottom padding €•เธกเนเน”•”; gap panelโ’START โ24px; collapsed card 88; expand/collapse START เนเธกเนเธเธขเธฑเธ; uac/— tab •.


### [1.6.7] (T5h b64: START down + raise boxes + airier panel) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **START DOWN (T5h):** negative top margin moved OFF the right StackPanel โ’ `Margin="24,-24,0,0"` โ’ **`24,0,0,0`** (START •เธ• pre-T5g) €” raise เธขเน—— fixed-324 Grid (card+panel container) — €เธกเนเนเธซเน START เนเธ”เธ column raise.
- **BOXES UP (T5h):** fixed-324 Grid `Margin` (เนเธกเนเธกเธต) โ’ **`0,-36,0,0`** €” column offset -24 โ’ -36 เธขเธ Mood&Tone card + expanded panel เธ€ (START เนเธกเนเนเธ”เธ raise).
- **PANEL AIRIER (T5h):** row gaps – 1-3 (theme buttons / accent swatches / mood) `0,0,0,12` โ’ **`0,0,0,16`** €” uniform 16px, –”— (tone) เธเธ `0,0,0,0`; Padding —” 16/16 โ’ 20/20 • gap-to-START € 10px < 16 spec โ’ **trim padding เธเธฅเธฑเธ `24,16,24,16`** เธ• spec (•” gaps – 14).
- **GAP-TO-START = 18px (โฅ16 spec โ“):** panel เธชเธนเธ 242px (rows 56+24+48+32=160 + gaps 16—3=48 + padding 32 + border 2); top=88 (card ActualHeight) โ’ panel bottom = 330; START top = 324 (container) + margin 24 = 348 โ’ gap = **18px**.
- **KEEP (• spec):** collapsed card **88px** เน• (Padding 16,8,16,8 + art 56 + gap 16), single-box cornerRadius mechanism, arrow-only toggle (MoodToneArrowBtn), zero layout shift (เนเธกเน• expand/collapse €” fixed-324 container), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin (fallback `0,88` €”).
- **เน• (• spec):** `StartupTab.xaml.cs`, ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b64 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1233/src_snapshot.zip` (3.49 MB).


### [1.6.7] (T5g b63: raise theme column + symmetric panel spacing) - 2026-09-07 (BUILD OK, 0 err / 4 pre-existing warn)

- **Right column raised 24px (T5g):** right StackPanel (Mood&Tone card + expanded panel + START) `Margin="24,0,0,0"` โ’ **`24,-24,0,0`** €” VerticalAlignment=Center เนเธกเนเธกเธต top margin เนเธซเนเธฅเธ” เธเธถเธเนเธเน negative top margin —เธญเธฅเธฑเธกเธเนเธเธถเนเธ 24px (card/panel/START เธเธขเธฑเธเธเธถเนเธเธเธฃเนเธญเธกเธเธฑเธ €” relative layout เธ เธฒเธขเนเธเธเธญเธฅเธฑเธกเธเน€).
- **Panel spacing symmetric (T5g):** `MoodTonePanel` Padding `24,16,24,12` โ’ **`24,16,24,16`** (เธเธ/เธฅเนเธฒเธ = 16 €—, เธเนเธฒเธเธเธ 24); row gaps – 1-3 (theme buttons / accent swatches / mood) `0,0,0,8` โ’ **`0,0,0,12`**, –”— (tone) โ’ **`0,0,0,0`** €” uniform 12px เธฃเธฐเธซเธงเนเธฒเธ rows 1-4.
- **Gap-to-START โ 30px (โฅ16 spec โ“):** panel เธชเธนเธ โ 230px (rows 56+24+48+32=160 + gaps 12—3=36 + padding 32 + border 2); top=88 (card ActualHeight) โ’ bottom โ 318 เนเธ container 324 โ’ € 6px + START top margin 24 = **~30px** €” เธกเน overlap START, • trim padding.
- **KEEP (• spec):** collapsed card **88px** เน• (Padding 16,8,16,8 + art 56 + gap 16), single-box cornerRadius mechanism, arrow-only toggle (MoodToneArrowBtn), zero layout shift (START เนเธกเน• expand/collapse €” fixed-324 container), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh live switch, live ActualHeight margin (fallback `0,88` €”).
- **เน• (• spec):** `StartupTab.xaml.cs`, ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b63 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260907_1209/src_snapshot.zip` (3.49 MB).
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: เธเธญเธฅเธฑเธกเธเนเธเธงเธฒเธชเธนเธเธเธถเนเธ 24px, panel padding เธเธ=เธฅเนเธฒเธ=16, gaps 12px uniform, tone row เนเธกเนเธกเธต bottom margin, gap เธฃเธฐเธซเธงเนเธฒเธ panel เธเธฑเธ START โฅ16px, collapsed card เธขเธฑเธ 88, expand/collapse START เนเธกเนเธเธขเธฑเธ.


### [1.6.7] (T5f b62: compact Mood&Tone card + panel spacing) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Collapsed card shorter (T5f):** `MoodToneCard` Padding `16,12,16,12` โ’ **16,8,16,8**; artwork bottom gap 20 โ’ **16** โ’ collapsed card height **100 โ’ 88** (8 pad + 56 art + 16 gap + 8 pad) €” artwork 56 + arrow เธขเธฑเธ fit (€ gap €€ arrow).
- **Expanded panel compact (T5f):** `MoodTonePanel` Padding `24` โ’ **24,16,24,12** (top 16 / bottom 12, เธเนเธฒเธเธเธ 24); row margins เธฃเธฐเธซเธงเนเธฒเธ rows 1-4 — 4 – `0,0,0,16` โ’ **`0,0,0,8`** (theme buttons / accent swatches / mood / tone) €” panel Height=Auto เธขเธฑเธเนเธเธงเนเธเธฃเธ 4 – เนเธกเนเธกเธต clipping; fallback Margin `0,100` โ’ `0,88`.
- **KEEP (• spec):** single-box look (CornerRadius swap 16,16,0,0 / 0,0,16,16 + Margin top = ActualHeight), arrow-only toggle (MoodToneArrowBtn), zero layout shift (START เนเธกเนเธเธขเธฑเธ €” fixed-324 container), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh artwork live switch (`UpdateMoodToneArt` untouched), ThemeLibrary, other tabs, dialogs, banner, colors, logic.
- **เน• (• spec):** `StartupTab.xaml.cs` (toggle เนเธเน `MoodToneCard.ActualHeight` live เธญเธขเธนเนเนเธฅเนเธง), ThemeLibrary, tabs เธญเธทเนเธ, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `version.json` (b62 —3: root + `Portable/` + `OUTPUT_READY/Portable/`). Backup: `backups/v20260906_1943/src_snapshot.zip`.
- **Build:** force-clean obj/bin (rule 03), dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify pending: collapsed card เธชเธนเธ 88, expand เนเธฅเนเธง panel compact + rows 1-4 เธเธฃเธ–•”, single-box •€, START เนเธกเนเธเธขเธฑเธ, arrow rotate •.


### [1.6.7] (T5e b61: Mood&Tone single-box pulldown polish) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Card shorter (T5e):** `MoodToneCard` Padding 24 โ’ **16,12,16,12**; artwork bottom gap 16 โ’ **20** (`MoodToneArt` เธขเธเธเธถเนเธเนเธเธฅเน arrow) โ’ collapsed card height **120 โ’ 100** (12 pad + 56 art + 20 gap + 12 pad) €” artwork 56 + arrow เธขเธฑเธ fit เธเธญเธ”เธต.
- **Arrow-only toggle:** `<Button x:Name="MoodToneHeaderBtn">` — artwork DELETED €” artwork € plain `<Image x:Name="MoodToneArt">` (เธเธฅเธดเธเนเธกเนเนเธ”เน); solid triangle `MoodToneArrow` € content เธเธญเธ `<Button x:Name="MoodToneArrowBtn">` €” hit area เนเธเธฃเนเธเนเธช **28—18**, `Cursor=Hand`, `Focusable=False`, `FocusVisualStyle={x:Null}`, template = ContentPresenter € โ’ **เนเธกเนเธกเธต hover highlight**; click arrow = toggle expand/collapse; rotation 180ยฐ €”.
- **Single-box look:** • expand โ’ `MoodToneCard.CornerRadius=(16,16,0,0)` + `MoodTonePanel.CornerRadius=(0,0,16,16)` (local value override `NeoCard` style setter `CornerRadius=16` €” • ThemeLibrary) + panel Margin top = `MoodToneCard.ActualHeight` (gap = 0) โ’ card+panel €เธ€” (NeoCard background/border/shadow €”—เธนเน); • collapse โ’ card `CornerRadius=16` €•€€”.
- **Panel complete:** `MoodTonePanel` Height=Auto (auto-size •€) €” rows 1-4 — 4 – เนเธกเนเธกเธต clipping (tone row –•”); XAML fallback Margin `0,120` โ’ `0,100`.
- **KEEP (• spec):** zero layout shift (START เนเธกเนเธเธขเธฑเธ €” fixed-324 container), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh artwork live switch (`UpdateMoodToneArt` untouched), ThemeLibrary, other tabs, dialogs, banner, colors, logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (card padding/arrow button/single-box corner), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (`MoodToneHeaderBtn_Click` โ’ `MoodToneArrowBtn_Click` + CornerRadius swap), `version.json` (b61 —3). Backup: `backups/v20260906_1915/src_snapshot.zip`.
- **Build:** force-clean obj/bin, dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 989,696-byte exes, MD5 37F5B0C2222CF5171963D82C640D841F).
- Owner runtime verify pending: click € arrow (artwork เธเธฅเธดเธเนเธกเนเนเธ”เน); expand €€”•€; tone row –•”; START เนเธกเนเธเธขเธฑเธ.


### [1.6.7] (T5d b60: in-window theme panel overlay + color match + artwork size) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **In-window overlay (T5d):**
  - WPF `<Popup x:Name="MoodTonePopup">` REMOVED €” rows 1-4 (theme buttons / accent swatches / mood / tone) moved verbatim into `<Border x:Name="MoodTonePanel">` = child of the fixed-324 Grid, `VerticalAlignment="Top"`, `Panel.ZIndex="10"`, `Visibility="Collapsed"`.
  - Panel is ATTACHED TO THE WINDOW €” drag window while expanded โ’ panel follows (no more detached Popup layer).
  - Position: Margin top = `MoodToneCard.ActualHeight` (set live in `MoodToneHeaderBtn_Click`) โ’ panel sits EXACTLY below the collapsed card, no sideways/downward offset. XAML fallback Margin="0,120,0,0" (= 24 pad + 56 art + 16 gap + 24 pad).
  - `ClipToBounds="False"` explicit on root Grid / right StackPanel / fixed-324 Grid / panel; `Panel.ZIndex="10"` also on the 324 Grid so the overlay draws above the START button sibling.
- **Same background (no color jump):** expanded panel previously used its own `BgMainBrush` background + separate border/shadow €” now uses `Style="{StaticResource NeoCard}"` = IDENTICAL brush token (BgBarBrush) + border/shadow style as the collapsed card.
- **Artwork:** `MoodToneArt` Height 44 โ’ **56**; `VerticalAlignment="Top"` + `Margin="0,0,0,16"` €” shifted UP, clears the bottom-center triangle arrow (arrow top at y59 vs art bottom y56). Collapsed card height 92 โ’ 120.
- **KEEP (• spec):** zero layout shift (START never moves €” fixed-324 container untouched), arrow rotation 180ยฐ, selection logic, opacity 0.2, bk/wh artwork live switch (`UpdateMoodToneArt` untouched), ThemeLibrary, other tabs, dialogs, banner.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (Popup โ’ in-window panel, artwork 56), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (toggle Popup.IsOpen โ’ Panel Visibility + margin), `version.json` (b60 —3). Backup: `backups/v20260906_1854/src_snapshot.zip`.
- **Build:** force-clean obj/bin, dotnet Release €” **0 errors / 4 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 989,696-byte exes, SHA 8F6618294D2D79C5).
- Owner runtime verify pending: drag window while expanded โ’ panel follows; expand โ’ same color as card; artwork bigger and clear of arrow; START never moves.

### [1.6.7] (T5c b59: Mood & Tone header as owner artwork) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Mood & Tone header artwork (T5c):**
  - 3 TextBlocks (Mood/&/Tone, SignPainter) DELETED €” replaced by single `<Image x:Name="MoodToneArt" Height="44" Stretch="Uniform" centered>` inside `MoodToneHeaderBtn` (transparent template untouched).
  - Owner transparent PNGs copied from `assets/icon/` โ’ `src/1MoreClick.App/Resources/` + embedded `<Resource>` in csproj: `Mood_Tone_bk.png` (dark artwork โ’ LIGHT theme) / `Mood_Tone_wh.png` (light artwork โ’ DARK theme).
  - **bk/wh switch lives in `StartupTab.xaml.cs` โ’ `UpdateMoodToneArt(bool isDark)`** €” called ONLY from the code paths that write `TextPrimaryBrush`: `ApplySet1Palette()` (resolved isDark = `ThemeManager.IsDark` €” fires on load + every Light/Dark/System click) and `ApplySet2Palette()` (resolved isDark = `_currentMood == "neon"` per SET2 RULE) โ’ switches live with theme change.
- **KEEP (• spec):** solid triangle arrow `MoodToneArrow` bottom-center + rotation, transparent button template, Popup expand logic, fixed 324 container, zero layout shift.
- **เน• (• spec):** colors, logic, other tabs, dialogs, banner, ThemeLibrary, START button markup, selection/opacity logic.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/1MoreClick.App.csproj`, `src/1MoreClick.App/Resources/Mood_Tone_bk.png` + `Mood_Tone_wh.png` (new), `version.json` (b59 —3). Backup: `backups/v20260906_1836/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 989,696-byte exes).
- Owner runtime verify pending: artwork switches bkโ”wh on Light/Dark/System; popup expand/collapse + arrow rotation unchanged.


### [1.6.7] (T5b b58: Mood & Tone pulldown polish) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Mood & Tone pulldown polish (T5b):**
  - No hover/focus highlight: `Focusable="False"`, `FocusVisualStyle="{x:Null}"`, custom Template = `ContentPresenter` only €” blue selection box never appears.
  - ZERO layout shift: NeoCard wrapped in fixed-height container `Height="324"` (exact b56 pre-pulldown card height read from commit before aa38d9c), NeoCard `VerticalAlignment="Top"`.
  - Rows 1-4 moved from `MoodTonePanel` into `MoodTonePopup` (`StaysOpen`, `Placement=Bottom`, anchored to button, offset +8) €” expands DOWNWARD as overlay; START + window stay pixel-identical during expand/collapse.
  - Button/card moved up so "Mood & Tone" text sits at the same Y as the old panel header (pre-pulldown position).
  - Arrow: line-chevron removed; replaced by solid filled triangle `Data="M0,0 L12,0 L6,7 Z"` `Fill=TextPrimaryBrush`, centered at bottom edge of card (Margin 0,0,0,6), rotates 180ยฐ when expanded.
  - Typography per owner mock: "Mood" 34 (TranslateY -6) / "&" 48 / "Tone" 34 (TranslateY +6), all SignPainter, Foreground=TextPrimaryBrush.
- **เน• (• spec):** selection logic, opacity (0.2), colors, other tabs, popups (dialogs), banner, ThemeLibrary, START button markup.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b58 —3). Backup: `backups/v20260906_1754/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (identical 976,896-byte exes, SHA 6EC5741B€).

### [1.6.7] (T5 b57: Mood & Tone pulldown) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **Mood & Tone pulldown (T5):**
  - Header "Mood & Tone" SignPainter 28 becomes a transparent button with small chevron Path.
  - Rows 1-4 (theme buttons, accent swatches, mood radios, tone swatches) wrapped in `MoodTonePanel` StackPanel.
  - DEFAULT state: `Visibility="Collapsed"` (hidden) €” NeoCard shrinks to just the button.
  - Click button โ’ toggles panel Visible/Collapsed; chevron rotates 180ยฐ.
  - Click button again โ’ hides panel. Nothing else auto-closes it.
- **เน• (• spec):** selection logic, opacity logic (0.2), colors, fonts, other tabs, popups, banner, ThemeLibrary.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b57 —3). Backup: `backups/v20260906_manual/`.
- **Build:** force-clean obj/bin, Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.

### [1.6.7] (T3b5 b56: fade 0.2 selection + uniform secondary icons) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **PART 1 €” Fade selection (T3b5):**
  - Non-selected mood buttons + tone swatches: Opacity = **0.2** (was 0.8). Selected = 1.0. NO rings, NO borders.
  - ONE shared constant `UnselectedOpacity = 0.2` in `StartupTab.xaml.cs` €” applied in every path: load, `Mood_Click`, `ToneSwatch_Click`, row1/row2 clicks, `RefreshToneSwatches`, `UpdateMoodButtonStates`.
  - set1 active: both rows all 0.2.
- **PART 2 €” Uniform secondary button icons (T3b5):**
  - All 4 secondary buttons (System Default, Original Default, Export, Import) icon Fills = `{DynamicResource TextPrimaryBrush}`.
  - System Default icon changed from `AccentBrush` โ’ `TextPrimaryBrush`; other 3 icons (๐/๐“ค/๐“ฅ) got explicit `Foreground="{DynamicResource TextPrimaryBrush}"`.
- **เน• (• spec):** row-1 (Light/Dark/System), ThemeLibrary, popups, banner, other visuals, accent swatches row-2.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/BackgroundCfgTab.xaml`, `version.json` (b56 x3). Backup: `backups/v20260906_manual/`.
- **Build:** force-clean obj/bin, Release €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.

### [1.6.7] (T3b3 b55: fade 80% + tone clears set1 + on-accent wiring) - 2026-09-06 (BUILD OK, 0 err / 4 pre-existing warn)

- **PART 1 €” StartupTab.xaml.cs (logic):**
  - Non-selected opacity 0.7 โ’ **0.8** (mood + tone rows; set1 active โ’ both rows 0.8). Selected = 1.0.
  - **TONE CLICK:** after `ApplySet2Palette()` โ’ `ClearThemeButtonHighlight()` (€ row-1, เนเธกเนเธกเธต code path เนเธ” re-highlight) โ’ `RefreshToneSwatches()` (selected tone 1.0 / เธญเธทเนเธ 0.8) โ’ `ClearAccentHighlight()`.
  - **MOOD CLICK:** clear row-1; selected mood 1.0 / เธญเธทเนเธ 0.8; tones — 0.8.
  - **ROW1/ROW2 CLICK (set1):** `_toneSelected=false` + `UpdateMoodButtonStates()` + `RefreshToneSwatches()` โ’ mood + tone rows เธเธฅเธฑเธ 0.8 —–.
  - `UpdateThemeButtonStates()`: selected button Foreground = `OnAccentBrush` (เนเธกเนเนเธเน hard-coded White).
- **PART 2 €” On-accent wiring (XAML app-wide):**
  - `Styles.xaml` €” `AccentBtn` Foreground White โ’ `{DynamicResource OnAccentBrush}` (Run Services / OPEN LOCATION / APPLY ALL / START FOREGROUND RUN); `PillBtn` IsChecked trigger Foreground White โ’ `{DynamicResource OnAccentBrush}` (selected tab text+icon).
  - `StartupTab.xaml` €” START button icon+text White โ’ OnAccentBrush; LightThemeBtn Foreground White โ’ OnAccentBrush; mood —4 + tone —4 initial Opacity 0.7 โ’ 0.8.
  - `UtilitiesTab.xaml` + `LocationsTab.xaml` €” icon tile White โ’ OnAccentBrush; selected row Name/Command(Path) text โ’ OnAccentBrush เธเนเธฒเธ DataTrigger `{Binding IsSelected}`; sidebar SideIcon White โ’ OnAccentBrush.
  - `MainWindow.xaml.cs` €” € `UpdateTitleBarChrome()` เนเธเน DwmSetWindowAttribute (DWMWA_CAPTION_COLOR=35 / BORDER=34 / TEXT=36) — title strip + window frame • AccentBrush/OnAccentBrush เนเธเธ live (no restart); €•” + —— palette € (ApplySet1Palette/ApplySet2Palette). เธเธ OS —เธฃเธญเธเธฃเธฑเธ = no-op เธเธฅเธญเธ”เธ เธฑเธข.
- **เน• (• spec):** popup buttons (T3d เนเธฅเนเธง), row-2 accent swatches, theme panel internals, log box, ThemeLibrary, banner fonts, SelectionTextBrush.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `src/1MoreClick.App/Views/StartupTab.xaml`, `src/1MoreClick.App/Views/UtilitiesTab.xaml`, `src/1MoreClick.App/Views/LocationsTab.xaml`, `src/1MoreClick.App/Resources/Styles.xaml` (UTF-16 LE BOM preserved), `src/1MoreClick.App/MainWindow.xaml.cs`, `version.json` (b55 —3). Backup: `backups/v20260906_1303/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release เธเนเธฒเธ dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/` (975,360 bytes @ 2026-09-06 13:52).
- **Runtime:** smoke launch OK €” pid=2004 title=`[1 More Click v1.6.7 (b55)]` (elevated, —).
- [ ] Owner: runtime verify via Portable/1MoreClick.exe €” click smooth+yellow tone โ’ title strip + frame €€——, title text •; click neon green โ’ strip €, text €—€ (live, no restart); mood/tone/row1/row2 opacity 0.8/1.0 • spec.

- **Dialogs/popups —•เธญเธ (code-only, เธญเธขเธนเนเนเธ `Views/BackgroundCfgTab.xaml.cs`) เธเธนเธ theme tokens เธเธฃเธ:**
  - **Dialog background:** chrome Border €” `BgSurfaceBrush` โ’ **`BgMainBrush`** €” เธทเนเธ dialog • light/dark/set2 เธเธฃเธดเธ
  - **Title bar + content panel:** `titleBar` Grid (€เธกเธตเธเธทเนเธ) + `Body` StackPanel โ’ **`BgBarBrush`**
  - **Message body:** `MakeMessage()` TextBlock € **`Background = BgLogBrush`** (Foreground = `TextPrimaryBrush` €”) €” –€เธฑเธ theme — light/dark
  - **OK/confirm (primary) ALWAYS highlighted:** `MakeDialogButton(label, bool isPrimary)` เนเธซเธกเน €” primary = `Background/BorderBrush = AccentBrush` + `Foreground = OnAccentBrush` (TryFindResource fallback White); secondary/cancel = plain (`BgBarBrush` + `TextPrimaryBrush` + `BorderBrush`) €” subordinate ”€
  - **Primary wiring —”:** `ModernMessageDialog` เธเธธเนเธกเนเธฃเธ (•/เธขเธทเธเธขเธฑเธ) โ’ primary; `CloseGuardDialog` Apply-now โ’ primary (Discard/Cancel plain); `TamperBlockDialog` + `TamperEnableDialog` €” Windows Security โ’ primary (Later plain)
  - เธเธนเน—”: ModernPopup.Info/Error/Confirm (— confirm dialog เนเธเนเธญเธ), crash dialog (App.xaml.cs เนเธเน ModernPopup.Error), TP popups, CloseGuard €” เธกเนเธกเธต MessageBox.Show €• policy €”
- **เน• (• spec):** เธเนเธญเธเธงเธฒเธก dialog, outcomes, tab wiring, ThemeLibrary, ThemeManager, theme XAML, banner, fonts, layout, DeferredQueue/apply logic
- **Files:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (UTF-16 LE BOM preserved FF FE), `version.json` (b54 —3). Backup: `backups/v20260905_1942/` + `backups/BackgroundCfgTab_xaml_cs_t3d_20260905_1942.bak`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- [ ] Owner: runtime verify €” €” popup (TP popup / confirm) เนเธ light + dark + set2: OK เธกเธตเธชเธต accent + foreground เธเธฑเธ”, Cancel €/, เธเธทเนเธ dialog •


### [1.6.7] (T3b2 b53: tone click clears row-2 accent highlight €” logic only) - 2026-09-05 (BUILD OK, 0 err / 4 pre-existing warn)

- **StartupTab.xaml.cs €” LOGIC ONLY • task T3b2:**
  - `ToneSwatch_Click` (tone-click handler €” — set1/set2 €€ handler €”): เธซเธฅเธฑเธ `ApplySet2Palette()` + `RefreshToneSwatches()` โ’ € `ClearAccentHighlight()` €• row-2 (accent) €” deselect — 4 accent swatches
  - € `CollectAccentSwatches()` €” XAML row-2 € anonymous buttons เธเธถเธเธซเธฒเธเนเธฒเธ visual tree (UniformGrid เธเนเธญเธเธซเธเนเธฒ mood grid, filter เธ”เนเธงเธข Tag Teal/Blue/Red/Purple) เนเธฅเธฐเธเธณ base fill €” XAML เนเธงเน
  - € `ClearAccentHighlight()` €” — 4 swatch = unselected look: เธเธทเธ base fill • (เนเธกเนเธกเธต accent fill €), `BorderBrush = Transparent`, `BorderThickness = 0`, `Opacity = 1.0` €” €—€— `ClearThemeButtonHighlight()` — mood click เน€ row-1
- **เน• (• spec):** ThemeLibrary, tabs เธญเธทเนเธ, popups, banner, Mood_Click (€ row-1 เธญเธขเธนเนเนเธฅเนเธง), StartupTab.xaml
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml.cs`, `version.json` (b53 —3). Backup: `backups/v20260905_1901/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release เธเนเธฒเธ dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- [ ] Owner: runtime verify via Portable/1MoreClick.exe (เธเธ” tone swatch โ’ เธงเธ accent row-2 •เธกเนเธ– selected)



### [1.6.7] (b51: swap smooth mood icon to vivid artwork €” assets only) - 2026-09-05 (BUILD OK, 0 err / 4 pre-existing warn)

- **Asset-only swap เธเธญเธ "smooth" mood icon € artwork — owner เธชเนเธเธกเธญเธ (`assets/icon/smooth 2.png`):** overwrite-copy byte-identical เธฅเธ 3 เนเธเธฅเน:
  - `assets/icon/smooth.png`
  - `assets/logo/smooth.png`
  - `src/1MoreClick.App/Resources/MoodIcons/smooth.png` (embedded WPF Resource €” เธฑเธ”เธเธฒเธฃเธเนเธฒเธ csproj `<Resource>` €” เธกเนเนเธเน csproj)
  - SHA256 — 4 เนเธเธฅเน (เธฃเธงเธก owner file) •: `C2C8AB14A4955B33DAB629E37740B7A44C3242FB9DE37C98E04011E865A3F956` (240,736 bytes)
- **เธซเน”• spec:** `assets/icon/smooth 2.png` (owner file) เธเธเธญเธขเธนเนเนเธกเนเธฅเธ; เน• XAML, .cs, ThemeLibrary, theme logic, เนเธเธฅเน asset —”
- **Files:** smooth.png —3, `version.json` (b51 —3), `build_log.txt` (scripts/_tmp). Backup: `backups/v20260905_1830/src_snapshot.zip`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; deploy `Portable/` + `OUTPUT_READY/Portable/` (exe SHA256 `F2EF44B4...` •—เธนเน)
- [ ] Owner: runtime verify via Portable/1MoreClick.exe (mood "smooth" icon เธซเธเนเธฒ UI •€ artwork เนเธซเธกเน)


### [1.6.7] (T3c b50: app-wide theme token wiring €” XAML only) - 2026-09-03 (BUILD OK, 0 err / 4 pre-existing warn)

- **XAML-only wiring เธเธญเธ SET1/SET2 palette keys — StartupTab.xaml.cs €เธเธ dynamic €” เธกเนเนเธเน .cs €:**
  - **STEP 1 €” Styles.xaml fallback brushes (SET1 light):** `BgMainBrush #E9ECF0` / `BgBarBrush #F5F7F9` / `BgLogBrush #F8FAFB` (TextPrimaryBrush/AccentBrush เธกเธตเธญเธขเธนเนเนเธฅเนเธง; OnAccentBrush € dynamic เนเธ ctor เธเนเธญเธ render)
  - **STEP 2 €” cards/panels/tab bars โ’ `DynamicResource BgBarBrush`:** MainWindow top tab bar; sidebars/panels — 4 tabs (BackgroundCfgTab L/R, ForegroundTab log sidebar, UtilitiesTab/LocationsTab sidebar); StartupTab BUILD_STATUS chip; ForegroundTab queue item card; `NeoCard` + `ItemRow` styles (€” `BgMainBrush`/`BgAltBrush` €” — panel • SET1/SET2 palette เธเธฃเธดเธ)
  - **STEP 3 €” pipeline log โ’ `BgLogBrush` + `TextPrimaryBrush`:** `TerminalBox` style (Styles.xaml) Background €” `TerminalBgBrush` โ’ `BgLogBrush`; BackgroundCfgTab `LogText` (TextBox) Foreground/Background โ’ `TextPrimaryBrush`/`BgLogBrush`; ForegroundTab `LogText` (TextBlock) Foreground โ’ `TextPrimaryBrush` €” • #363636 เธเธ #F8FAFB (light) / #898989 เธเธ #2A2A2A (dark) เธญเนเธฒเธ”—เนเธซเธกเธ”
  - **STEP 4 €” row-1 highlight icon:** Path icon — 3 เธเธธเนเธก theme (Light/Dark/System) เนเธ”เน `Path.Style` + DataTrigger `Foreground.Color == #FFFFFFFF` (state selected — .cs €€”) โ’ `Fill = {DynamicResource OnAccentBrush}`; unselected เธเธ Fill=Foreground (TextPrimary) €” XAML-only, เน• selection logic
- **เธซเน”• spec:** hard-coded accent circles `#FF0D9488/#FF0078D4/#FFDC2626/#FF7C3AED` (row 2 swatches) เนเธฅเธฐ PENDING `#FFB347` / BLOCKED `#FF4C4C` (Foreground text) **เน•** €” € data swatches/เธชเธต text • T3b/B-3; popups/banner/fonts/layout/ThemeLibrary/StartupTab.xaml.cs €” 100%
- **Files:** `Resources/Styles.xaml` (UTF-16 round-trip เธเนเธฒเธ scripts/_tmp), `MainWindow.xaml`, `Views/StartupTab.xaml`, `Views/BackgroundCfgTab.xaml`, `Views/ForegroundTab.xaml`, `Views/UtilitiesTab.xaml`, `Views/LocationsTab.xaml`, `version.json` (b50 —3). Backup: `backups/v20260903_1941/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`
- [ ] Owner: runtime verify via Portable/1MoreClick.exe (– theme panel โ’ เธเธทเนเธ tabs/panels/log €• SET1/SET2; icon เธเธธเนเธก theme —€เธ accent)


### [1.6.7] (T3b b49: theme state machine + SET2 live apply, StartupTab only) - 2026-09-03 (BUILD OK, 0 err / 0 warn)

- **StartupTab.xaml.cs €” theme state machine (T3b):**
  - State: `_activeSet` (1=set1 row1/row2, 2=set2 mood/tone), `_currentMood`, `_currentToneIndex`, `_toneSelected`, `_activeAccentHex` (first accent green `#FF0D9488`)
  - **Behavior 1 €” load:** activeSet=set1 โ’ € keys เธเนเธฒเธ `ApplySet1Palette()`: `BgMainBrush/BgBarBrush/BgLogBrush/TextPrimaryBrush = GetSet1Palette(ThemeManager.IsDark)` + `AccentBrush = #FF0D9488` + `OnAccentBrush = #FFFFFF`; mood buttons + tone swatches —• Opacity=0.7
  - **Behavior 2 €” row1 (mode) / row2 (accent) click:** activeSet=set1 โ’ € SET1 palette (resolved isDark • mode เธเธฑเธเธเธธเธเธฑเธ) + accent hex (เธเธฒเธ swatch background) + `OnAccentBrush=#FFFFFF`; row1 highlight logic €”; mood+tone rows เธเธฅเธฑเธ 0.7 —–
  - **Behavior 3 €” mood click:** activeSet=set2 + `_toneSelected=false` โ’ CLEAR row1 highlight (— 3 เนเธญเธเธญเธ unselected) **เนเธ”เธขเน• AccentBrush / € app color**; selected mood Opacity=1, เธญเธทเนเธ 0.7; tone swatches — 0.7
  - **Behavior 4 €” tone click:** apply —— (live) เธเนเธฒเธ `ApplySet2Palette()`: `AccentBrush = tone hex`, `OnAccentBrush = palette.OnAccent`, `BgMainBrush/BgBarBrush/BgLogBrush/TextPrimaryBrush = GetPalette(mood, toneIndex, mood=="neon")`; selected tone 1.0 / เธญเธทเนเธ 0.7; mood เธเธ 1.0
  - **SET2 RULE:** mood defines its own luminance €” neon โ’ TextPrimary `#898989`, mood เธญเธทเนเธ dark text (light path เธเธญเธ GetPalette)
  - **Keys written:** `AccentBrush`, `OnAccentBrush`, `BgMainBrush`, `BgBarBrush`, `BgLogBrush`, `TextPrimaryBrush` (direct Application.Current.Resources €” เธเธฐ merged dicts €)
- **StartupTab.xaml:** เธฅเธ `SelRing` (เธงเธเนเธซเธงเธ selected tone) เธญเธญเธเธเธฒเธ template — 4 swatch; € inner `Opacity=0.6` เธญเธญเธ (— Button.Opacity 0.7/1.0); mood buttons + tone swatches €• Opacity=0.7
- **Opacity rule (global):** non-selected = 0.7 / selected = 1.0
- **Not touched (as instructed):** ThemeLibrary.cs, Styles.xaml, other tabs, popups, banner, logic files (ThemeManager/Core)
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `Views/StartupTab.xaml.cs`, `version.json` (b49 —3), `scripts/_tmp/bump49.ps1`. Backup: `backups/v20260903_1926/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 0 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T3a2 b48: vivid neon orange + OnAccent hard-coded contrast table, data only) - 2026-09-03 (BUILD OK, 0 err)

- **ThemeLibrary.cs €” T3a2 (DATA ONLY, no UI/XAML touched):**
  - **Neon tone3:** `#FF8C00` โ’ **`#FF6D00`** (vivid orange)
  - **OnAccent logic REPLACED with hard-coded table (no formula):** €”€ rule "default #FFFFFF + neon tone0/tone1 exception" €” •€•••• mood • tone:
    - smooth: `#FFFFFF #363636 #363636 #363636`
    - neon:   `#363636 #363636 #FFFFFF #363636`
    - earth:  `#FFFFFF #363636 #363636 #363636`
    - ocean:  `#FFFFFF #363636 #363636 #FFFFFF`
  - **SET1 OnAccent:** `Set1Palette` € property `OnAccent` = `#FFFFFF` —— light/dark €” exposed via `GetSet1Palette(isDark)`
  - **GetPalette signature unchanged:** `Palette GetPalette(string mood, int toneIndex, bool isDark)` €” OnAccent เธ”เธถเธ• hard-coded เธเนเธฒเธ `GetOnAccent()` (clamp 0..3, fallback = smooth • 06)
  - All other values untouched (tones, Base, LightBg, DarkBg, SET1/SET2 surfaces, Mix derives)
- **Not touched (as instructed):** XAML, other .cs files, UI wiring, version logic beyond bump
- **Verify:** CLI harness (csc + reference built exe) €” **52/52 PASS**: neon tone3 —2, OnAccent table —32 (light+dark), SET1 OnAccent —2, regression tones/Base/BgBar/BgLog/SET1/fallback —16
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `version.json` (b48 —3), `scripts/_tmp/T3a2_harness.cs` + runner. Backup: `backups/v20260903_1907/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T3a b47: theme tokens v2 €” surface tokens + OnAccent, data only) - 2026-09-03 (BUILD OK, 0 err)

- **ThemeLibrary.cs €” tokens v2 (DATA ONLY, no UI/XAML touched):**
  - **Neon tone3:** `#9D00FF` โ’ **`#FF8C00`** (orange)
  - **OnAccent per tone added:** default `#FFFFFF`; neon tone0 (`#39FF14`) + tone1 (`#00FFFF`) โ’ `#363636` (เธเธทเนเธเธชเธงเนเธฒเธเธเธฑเธ” •€) €” exposed as `Palette.OnAccent` via `GetOnAccent()` helper
  - **SET1 surface tokens (fixed, not mood-bound):** light BgMain `#E9ECF0` / BgBar `#F5F7F9` / BgLog `#F8FAFB` / TextPrimary = •€€” `#363636`; dark BgMain `#363636` / BgBar `#404040` / BgLog `#2A2A2A` / TextPrimary `#898989` €” exposed via new `GetSet1Palette(isDark)` returning `Set1Palette { BgMain, BgBar, BgLog, TextPrimary }`
  - **SET2 surface tokens (per mood, BgMain = Base):** smooth BgBar `#F8F2E6` / BgLog `#FAF7F0`; neon `#454545` / `#2E2E2E`; earth `#D6D3CC` / `#EFEAE2`; ocean `#8FB0C2` / `#EAF2F6` €” exposed as `Palette.BgBar` / `Palette.BgLog`; `GetPalette().BgMain` now = mood Base per SET2 spec
  - **GetPalette signature unchanged:** `Palette GetPalette(string mood, int toneIndex, bool isDark)` €” now returns BgMain, BgBar, BgLog, Accent, AccentSoft, OnAccent, TextPrimary, Base (+ legacy BgSurface/TextSecondary kept, derive rules untouched)
  - All other existing values untouched (tones, Base, LightBg, DarkBg, Mix derives)
- **Not touched (as instructed):** XAML, other .cs files, version logic beyond bump
- **Verify:** CLI harness (csc + reference built exe) €” 39/39 PASS: neon tone3, OnAccent per tone —7, SET2 BgMain/BgBar/BgLog —12, SET1 —8, TextPrimary/Base regression, fallback regression
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `version.json` (b47 —3), `scripts/_tmp/T3a_harness.cs` + runner. Backup: `backups/v20260903_1815/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings**; PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`

### [1.6.7] (T2-fix2 b46: theme panel owner visual feedback round) - 2026-09-03 (BUILD OK, 0 err)

- **Visuals only €” StartupTab theme panel per owner feedback (T2-FIX2):**
  - **FIX 1 €” Header:** "Mood & Tone" FontSize 20 โ’ **28** (SignPainter kept)
  - **FIX 3 €” Row 2 spacing:** accent circles moved into UniformGrid Columns=4 **Width=232** (same plane as rows 3-4); per-button Margin 6โ’0 + centered (kept 24px circles perfectly round in 58px cells)
  - **FIX 4 €” Mood tentative state:** after MOOD click selected mood Opacity=0.7 / others 0.55 (`_moodConfirmed` flag); only after TONE click selected becomes 1.0
  - **FIX 5 €” Split direction "/":** swatch gradient StartPoint(0,0)โ’EndPoint(1,1) €” top-left = Base, bottom-right = tone, hard stops @0.5 (was (0,1)โ’(1,0))
  - **FIX 5.1 €” removed permanent 2px Base ring** from tone swatch template; both halves at Opacity=0.6 (inner Ellipse); selected keeps extra outer ring 1.5px TextPrimary (SelRing)
  - **FIX 8 €” feedback split:** MOOD click โ’ clear row-1 highlight (all 3 theme icons unselected look, icon TextPrimary) WITHOUT touching AccentBrush (`ClearThemeButtonHighlight()`); TONE click โ’ AccentBrush = selected tone hex (app-level override, `ApplyAccentFromTone()`) + restore row-1 highlight on active mode with new accent
- **Not touched (as instructed):** T4/T5/T6, logic files, tabs, BUILD_STATUS chip, rows alignment, neon tones
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml`, `Views/StartupTab.xaml.cs`, `version.json` (b46 —3). Backup: `backups/v20260903_1639/`.
- **Build:** dotnet build Release €” 0 errors / 4 pre-existing CS0414; auto-deployed Portable/ + OUTPUT_READY/Portable/

### [1.6.7] (T2-redo b45: theme panel redesign per mockup + FINAL color table) - 2026-09-03 (BUILD OK, b45)

- **STEP 0 €” ThemeLibrary.cs: replaced editable table with FINAL owner-verified values:**
  - TONES: smooth `#98D8C8 #FFB5A7 #C9B2FF #F7DC6F` / neon `#39FF14 #00FFFF #FF1493 #9D00FF` / earth `#8B7355 #D4A574 #F5EBE0 #E6B89C` / ocean `#006080 #FF6B6B #F4D4A8 #2C3E50`
  - BASE (swatch left half + ring): smooth `#F2EBDD` / neon `#363636` / earth `#C9C5BD` / ocean `#7FA3B8` €” exposed as `Palette.Base`
  - BG: LightBg kept T1 values; **DarkBg ALL moods = `#363636`**
  - TEXT: light theme TextPrimary = DarkBg (#363636, dark text kept); dark theme TextPrimary = `#898989`
  - `GetPalette`: Accent = Tones[toneIndex] (unchanged) + Base property added
- **STEP 1 €” Assets:** `assets/icon/{smooth,NEON,earth,ocean}.png` โ’ `Resources/MoodIcons/` + `SignPainter HouseScript Regular.ttf` โ’ `Resources/Fonts/` (all `<Resource>` in csproj). Font family resolved via PowerShell GlyphTypeface: **"SignPainter HouseScript"** (en-US) €” matches XAML reference, NO fallback needed โ’ **no FONT-DEBT**.
- **STEP 2 €” Header:** "Mood & Tone" TextBlock, SignPainter 20px, top-center (kept from in-progress state).
- **STEP 3 €” Row 1 theme buttons:** MDI icons from @mdi/svg (downloaded, never guessed): `weather-sunny` (d=645 chars, fixed corrupted data in previous in-progress state) / `weather-night` (d=632) / `desktop-classic` (d=287). Selected = rounded-rect highlight AccentBrush + icon White; unselected = NO background + icon TextPrimary (XAML default + `UpdateThemeButtonStates` now use `Brushes.Transparent`). Handlers kept.
- **STEP 4 €” Row 2:** accent circles 24px UniformGrid Columns=4 kept, `Accent_Click` kept.
- **STEP 5 €” Row 3 mood:** radios REMOVED €” Image buttons 48px in **UniformGrid Columns=4 (Width=232)**, selected Opacity=1 / others 0.55, Click โ’ `_currentMood` + refresh row 4 (`Mood_Click` kept).
- **STEP 6 €” Row 4 tone:** 32px circle swatches in UniformGrid Columns=4 **Width=232 (same plane as row 3)**; ring 2px = Base; inner Ellipse LinearGradientBrush StartPoint=(0,1) EndPoint=(1,0) with hard stops Base@0.5 โ’ tone@0.5; selected = extra outer ring 1.5px TextPrimary (`SelRing` in template, toggled in `RefreshToneSwatches()` €” rewritten, also fixed the undeclared `accentBrush` compile error left in the in-progress state). Click โ’ `_currentToneIndex`.
- **Removed:** old mood RadioButtons + old 36px square swatch style. **Not touched (as instructed):** palette app-wide (T3), persistence (T4), panel hiding (T5), banner (T6), logic files, Styles.xaml app brushes, tabs, BUILD_STATUS chip. Panel stays visible.
- **Files:** `src/1MoreClick.App/Theme/ThemeLibrary.cs`, `Views/StartupTab.xaml`, `Views/StartupTab.xaml.cs`, `1MoreClick.App.csproj`, `Resources/MoodIcons/{smooth,NEON,earth,ocean}.png`, `Resources/Fonts/SignPainter HouseScript Regular.ttf`, `version.json` (b45 —3). Backup: `backups/v20260903_1609/`.
- **Build:** force-clean obj/bin, Release via dotnet SDK €” **0 errors / 4 pre-existing CS0414 warnings** (BackgroundCfgTab fields, unrelated); deployed via PostBuildCopy to `Portable/` + `OUTPUT_READY/Portable/`.
- **Runtime verify pending owner:** run `Portable\1MoreClick.exe` elevated โ’ header font + row 1 icons + mood/tone rows per mockup.

### [1.6.7] (T2-fix b44: mood+tone rows visible at runtime) - 2026-09-03 (BUILD OK, b44)

- **Root cause (proven, not guessed):** rows 3-4 (Mood/Tone) are structurally inside the NeoCard StackPanel in source (StartupTab.xaml lines 144-214) €” but the exe the owner ran was a stale compilation whose shipped `views/startuptab.baml` did NOT contain the T2 rows. Evidence via compiled-BAML size: pre-T2 build = 4,125 bytes vs T2 build = 5,411 bytes (exact byte-identical between the old deployed exe `c1b293e5€` and a force-clean rebuild of the tagged source).
- **Container walk (no code change required):** StartupTab root Grid (`Margin=36`) โ’ right StackPanel (`VerticalAlignment=Center`) โ’ NeoCard Border (`Width=320 MaxWidth=360`, style = Background/CornerRadius/BorderThickness/BorderBrush/Effect only) โ’ inner StackPanel โ’ MainWindow `ContentControl` (`Grid.Row=1 Height="*"`). No fixed Height, MaxHeight, Clip, Visibility=Collapsed, or fixed Grid row anywhere. `StartupTab.xaml.cs` also verified: no row-hiding code, no `Children.Clear()` on load.
- **Fix applied:** force-clean rebuild (obj/bin wiped, rule 03_force_clean) + Release via dotnet SDK (0 errors / 2 pre-existing CS0414 warnings) โ’ PostBuildCopyPortable redeployed to `Portable/` + `OUTPUT_READY/Portable/` (identical 273,408-byte exes). New `startuptab.baml` confirmed to carry T2 rows (5,411 bytes).
- **Files:** `version.json` b43 โ’ b44 (root + `Portable/` + `OUTPUT_READY/Portable/`). No `src/` edits (markup verified correct). Backup: `backups/v20260903_1319/`.
- **Runtime verify:** agent shell not elevated (UAC manifest `requireAdministrator`) €” cannot launch from shell. Owner to run `Portable\1MoreClick.exe` elevated and confirm Mood (row 3) + Tone (row 4) render below accent swatches inside the theme card.

### [1.6.7] (T2: render mood+tone selectors) - 2026-09-02 (BUILD OK, 0 err)

- **UI €” Mood (row 3) + Tone (row 4) selector rows in theme panel** (StartupTab NeoCard, below Light/Dark/System row + accent swatch row) €” render only, palette NOT applied yet (T3), config NOT saved yet (T4).
  - **Row 3 "Mood":** Label + 4 grouped RadioButtons (smooth/neon/earth/ocean, GroupName=MoodGroup) €” only one active; default `smooth`.
  - **Row 4 "Tone":** Label + 4 clickable 24x24 swatches; fill = `ThemeLibrary.GetPalette(_currentMood, i, ThemeManager.IsDark).Accent`; selected = 2px `AccentBrush` border, unselected = no border; default toneIndex `0`.
  - **Wiring:** `_currentMood` (string) / `_currentToneIndex` (int) private fields; `Mood_Checked` โ’ refresh swatches; `ToneSwatch_Click` โ’ move border; `RefreshToneSwatches()` also called from `Accent_Click` (border color) and after mode detect at load; null-guard for the XAML-parsed `IsChecked=True` firing before swatches exist.
  - Panel lives in **StartupTab** (PM-confirmed), so handlers are in `StartupTab.xaml.cs` €” not MainWindow as the original T2 brief assumed.
- **Files:** `src/1MoreClick.App/Views/StartupTab.xaml` (rows 3-4 inserted after accent swatch StackPanel), `src/1MoreClick.App/Views/StartupTab.xaml.cs` (using OneMoreClick.Theme + fields + handlers). Backup: `backups/v20260902_1929/`.
- **Build** (clean obj/bin, Release via dotnet SDK): **0 errors / 2 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable. Runtime visual verify (radios switch swatch colors, border moves) pending PM manual test €” agent shell cannot elevate for UAC launch.



### [1.6.7] (b42: lock vertical thumb direction to Explorer-standard) - 2026-09-01 (BUILD OK, b42)

- **UI €” Vertical ScrollBar thumb direction locked to Explorer-standard** €” the `CustomScrollBar` `Track` in `Styles.xaml` had `IsDirectionReversed="false"` on the vertical `PART_Track`, causing the thumb to move opposite to content scroll (wheel-down โ’ thumb up instead of down). For WPF vertical `Track`, `IsDirectionReversed="True"` is required so thumb and content move in the correct Explorer-standard relation: wheel-down โ’ thumb moves DOWN + content moves UP; drag thumb down โ’ content moves UP.
  - **Vertical Track** (`PART_Track`, Orientation=Vertical): `IsDirectionReversed` changed `false` โ’ `True`.
  - **Horizontal Track** (`PART_TrackH`, Orientation=Horizontal): `IsDirectionReversed` stays `false` (correct for horizontal €” wheel-right โ’ thumb right + content left).
  - **Content scroll direction unchanged** €” wheel-down still scrolls content up (was already correct at b41); no `PreviewMouseWheel` inversion code added or modified.
  - Colors, shape, opacity, widths, RepeatButton arrows, triggers €” all unchanged from b41.
  - Same behavior in toggle lists (BackgroundCfgTab checklists) AND pipeline log (TerminalBox panel) €” implicit `Style TargetType="ScrollBar"` themes all scrollable surfaces.
- **Files:** `src/1MoreClick.App/Resources/Styles.xaml` (1 line changed: vertical Track `IsDirectionReversed`). Backup: `backups/v20260901_1554/`.
- **Build** (clean obj/bin, Release via dotnet SDK): **0 errors / 4 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 266,752 bytes; version.json b42 in both locations + root).


### [1.6.7] (b41: global semi-transparent themed scrollbar €” Explorer-standard) - 2026-09-01 (BUILD OK, b41)

- **UI €” Global semi-transparent themed scrollbar (CustomScrollBar)** €” `Styles.xaml` now has an implicit `Style TargetType="ScrollBar"` with a custom `ControlTemplate` that themes EVERY scrollable surface: default `ScrollViewer` lists, combo-box popups, and the pipeline log panel (`CustomScrollViewer` + `TerminalBox`).
  - **Shape:** classic Explorer-style €” up/down `RepeatButton` arrow buttons (–/– via `Path` geometry) + rounded `Thumb` (CornerRadius 4, Width 12).
  - **Color:** `Thumb.Fill` = `{DynamicResource AccentBrush}`, Opacity 0.5 โ’ hover 0.7 โ’ dragging 0.9; `Track` background light semi-transparent (`{DynamicResource BgSurfaceBrush}` Opacity 0.5, `#99555B61` base). All colors via DynamicResource โ’ theme switch recolors live.
  - **Direction:** standard Windows Explorer €” `IsDirectionReversed="false"`; wheel down / drag down โ’ content moves up. Scanned codebase: no `PreviewMouseWheel` inversion code found.
  - **Hover-wheel:** WPF default routes wheel to hovered `ScrollViewer` without prior click; verified `CanContentScroll` + ScrollViewer nesting does not swallow wheel input.
- **Files:** `src/1MoreClick.App/Resources/Styles.xaml` €” added `CustomScrollBar` ControlTemplate (arrow RepeatButtons with `Path` arrows, `Track` + rounded `Thumb` with opacity triggers, horizontal fallback layout, `Orientation` trigger) + implicit `<Style TargetType="ScrollBar" BasedOn="{StaticResource CustomScrollBar}"/>`. Backup: `backups/v20260901_1501/`.
- **Build** (clean obj/bin, Release via dotnet SDK): **0 errors / 4 pre-existing CS0414 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 266,752 bytes; version.json b41 identical in all 3 locations).

### [1.6.7] (b40: merged parent row visual sync at LOAD + OriDef + APPLY ALL €” System Startup Delay shows real timeout state) - 2026-08-31 (BUILD OK, b40)

- **BUG FIX €” merged parent row "System Startup Delay" showed OFF at LOAD and right after OriDef even though child `bcd_timeout` logged live=True (`[LOAD] bcd_timeout: live=True (timeout=30)` / `[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)`):** parent IsOn was never recomputed from children.
- **Root cause (2 layers):**
  - Parent rows are VIRTUAL VMs (created fresh in `RenderList()` from `MergedRowDefs`; not stored in `_allItems`) €” child-only writes (`LoadRegistryStates` / `UpdateToggleUI`, which fan-out to `_allItems` only) never propagated to the displayed parent row, so its checkbox never repainted.

  - Truth semantics bug: parent used `children.All(c => c.IsOn)` but `ApplySystemStartupDelay` writes only the `bcdedit /timeout` command and merely flips `no_logevent`'s VM flag (`LogEvent` registry stays at the Windows default, OnValue=0) โ’ on a fresh machine `no_logevent=False` + `bcd_timeout=True` โ’ `All()` = **False** โ’ visible row OFF forever despite timeout=30. `Any()` matches the real behavior (children are always queued together, so the deferred-queue path is unaffected).
- **Fix:** merged parent truth = ANY child live ON (`children.Any(c => c.IsOn)`, plus new `RefreshMergedParentRows()` recomputes EVERY merged parent row (System Startup Delay + Sleep Mode) from children live states, forces PropertyChanged via two-step write (same technique as `UpdateToggleUI`), syncs PENDING chip, and logs `[UI-SYNC] <parentId> merged row refreshed to IsOn=<bool> (children: <id>=<state>, ...)`:
  1. After `LoadRegistryStates()` completes (bcd_timeout live query included) €” so the row is ON at fresh boot with timeout=30, no manual toggle.

  2. After the OriDef-REFRESH loop (bcd_timeout just went live-true via `UpdateToggleUI`โ’ row flips ON immediately, no second render needed)€
  3. After APPLY ALL's post-apply `RenderList()` €” verify recompute happens from post-apply child states€

`SetItemOnOff` in `ApplySystemStartupDelay` remains unchanged €” manual toggle OFFโ’APPLY / ONโ’APPLY unchanged (toggle = queue only, write on Apply All, 07_deferred_queue intact; uac_off/actctr_off paths untouched)€
- Files: `Views/BackgroundCfgTab.xaml.cs` (MergedRowDefs/RenderList/LoadRegistryStates/UpdateToggleUI/ApplyAll_Click), `version.json` (1.6.7 / build  €40)€ Backup: `backups/v20260831_1947/` (full src snapshot)€
- Build (obj/bin wiped, Release via dotnet SDK): **0 errors / 0 warnings**; deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 265,216 bytes, timestamp 20:00:27, SHA256=8F70D3AE82AF3E00, version.json b40 both identical)€
- Owner runtime verify pending (fresh boot, elevated) €” DoD:
  1. Fresh boot (timeout=30): merged row€System Startup Delay€= ON at load, no manual toggle, log `[LOAD] bcd_timeout: live=True (timeout=30)` + `[UI-SYNC] system_startup_delay merged row refreshed to IsOn=True (children: no_logevent=False, bcd_timeout=True)`€

  2. Press OriDef: merged row stays ON immediately (`[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)` + `[UI-SYNC] system_startup_delay ... IsOn=True`)€ 
  3. Manual toggle OFFโ’APPLY / ONโ’APPLY still works (no regression; DeferredQueue + uac_off/actctr_off untouched)€
  4. Regression: uac_off toggle โ’ queue โ’ Apply All still passes (07_deferred_queue)€

### [1.6.7] (b39: bcd_timeout live query at LOAD phase €” System Startup reads real timeout on startup) - 2026-08-31 (BUILD OK, b39)

- **BUG FIX €” LOAD phase ignored the b38 `QueryBcdTimeout()` fix:** b37/b38 added the live `bcdedit /enum` query, but it was only wired into the snapshot-restore loop, ORIDEF-REFRESH, and EXPORT. `LoadRegistryStates()` (the actual startup LOAD path) had NO `bcd_timeout` branch, so it fell into the generic `else` for command-type items โ’ `[LOAD] bcd_timeout: (command type, assumed off)` with no `[BCDEDIT-QUERY]` logs. Meanwhile the same b38 query DID work at OriDef refresh (`[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)` €” owner log), proving the query itself is fine.
- **Fix:** `LoadRegistryStates()` now has an explicit `bcd_timeout` branch BEFORE the `if (!item.IsCmdType)` / command-type fallback:
  - `var timeoutVal = QueryBcdTimeout();` โ’ `item.IsOn = timeoutVal.HasValue && timeoutVal.Value > 0;`
  - Logs `[LOAD] bcd_timeout: live=<bool> (timeout=<int>)`; on query failure logs `[ERROR] bcd_timeout query failed - using assumed off` (never silent, parity with the restore-loop site).
  - ON = boot-menu timeout > 0 (same semantics as LOAD restore-loop, ORIDEF-REFRESH, EXPORT, ApplySystemStartupDelay).
- Guardrails intact: DeferredQueue untouched (toggle = queue only, write on Apply All), uac_off/actctr_off paths untouched, WU HEADSHOT mapping, snapshot.json untouched (snapshot seed for bcd_timeout no longer force-written as 0 at LOAD; existing snapshot.json keeps its stored value, TakeIfNotExists semantics unchanged).
- Files: `Views/BackgroundCfgTab.xaml.cs` (LoadRegistryStates only), `version.json` (1.6.7 / build 39). Backup: `backups/v20260831_1856/` (full src snapshot).
- Build (obj/bin wiped, Release): **0 errors** (4 pre-existing CS0414 warnings); deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable (exe 263,680 bytes @ 19:04, version.json b39 both).
- Owner runtime verify pending (fresh boot, elevated) €” DoD:
  1. `[BCDEDIT-QUERY] Executing: C:\Windows\System32\bcdedit.exe /enum` + `ok=True, output length=1243` in the LOAD section.
  2. `[LOAD] bcd_timeout: live=True (timeout=30)` โ’ System Startup toggle = ON at load on machine with timeout=30.
  3. OriDef โ’ System Startup stays ON (no regression to b38 behavior).
  4. Regression: uac_off toggle โ’ queue โ’ Apply All still passes (07_deferred_queue).

### [1.6.7] (b38: QueryBcdTimeout fixed €” bcdedit /enum live query + BCDEDIT-QUERY debug logs) - 2026-08-31 (BUILD OK, b38)

- **BUG FIX €” `QueryBcdTimeout()` returned null at both LOAD and post-OriDef refresh:** `bcdedit /timeout` with NO value is a SET-only command €” it errors with "The timeout value is not valid as specified" / "The parameter is incorrect" (exit code != 0), so the query got `ok=false` โ’ null every time. That is why APPLY (`bcdedit /timeout 30`) always worked while the READ path never did. Live-proven on the owner machine via `cmd /c bcdedit /timeout`.
- **Fix €” read-only live query via `bcdedit /enum`:** `QueryBcdTimeout()` (now instance, uses `Log`) expands `%SystemRoot%` via `Environment.ExpandEnvironmentVariables`, runs `"C:\Windows\System32\bcdedit.exe" /enum` through the NEW `ProcessHelper.RunCommandFull()` and parses both formats:
  - Format 1 `/enum`: `timeout                 30` (BCD element id is not localized) €” primary.
  - Format 2 `/timeout` display text: last bare integer 0..9999 €” fallback.
- **Fix €” full-output capture:** old `RunCommand` truncates output to 150 chars, which also would have cut the `timeout` line sitting deeper than 150 chars in `/enum` output. New `RunCommandFull(cmd)` expands env vars, runs via `cmd.exe /c`, and returns untruncated `(ok, output)`. `RunCommand` itself is UNCHANGED for all other callers.
- **Debug logs (PM-requested):** `[BCDEDIT-QUERY] Executing: <expanded path> /enum` โ’ `[BCDEDIT-QUERY] ok=<bool>, output length=<n>` โ’ `[BCDEDIT-QUERY] raw output:\n<full bcdedit output>` (plus `[BCDEDIT-QUERY] exception: ...` on crash).
- **LOAD error log:** query failure now logs `[ERROR] bcd_timeout query failed - using assumed off` before falling back (never silent).
- **EXPORT case aligned:** `ComputeLiveIsOnForExport` `bcd_timeout` branch routed through the same `QueryBcdTimeout()` (it had the same broken `/timeout` query + dead regex). Live semantics now consistent everywhere: **ON = boot-menu timeout > 0** (matches LOAD, ORIDEF-REFRESH, and ApplySystemStartupDelay ON = show menu 30s / OFF = hide 0).
- Guardrails intact: DeferredQueue untouched (toggle = queue only, write on Apply All), uac_off/actctr_off paths untouched, WU HEADSHOT mapping, snapshot.json untouched.
- Files: `Views/BackgroundCfgTab.xaml.cs`, `Core/ProcessHelper.cs` (new `RunCommandFull`), `version.json` (1.6.7 / build 38). Backup: `backups/v20260831_1720/` (full src snapshot).
- Build (obj/bin wiped + restore): **0 errors** (2 pre-existing CS0414 warnings); deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable.
- Owner runtime verify pending (fresh boot, elevated €” raw `[BCDEDIT-QUERY]` logs must be pasted):
  1. `[BCDEDIT-QUERY] Executing: C:\Windows\System32\bcdedit.exe /enum` + `ok=True` + full raw output in log.
  2. `[LOAD] bcd_timeout: live=True (timeout=30)`.
  3. OriDef โ’ `bcdedit /timeout 30` succeeds โ’ `[ORIDEF-REFRESH] bcd_timeout: IsOn=True (timeout=30)` โ’ System Startup toggle = ON immediately.
  4. Regression: uac_off toggle โ’ queue โ’ Apply All still passes (07_deferred_queue).

### [1.6.7] (B36: TP popup both directions + dequeue gate + bcdedit path + crash log) - 2026-08-31 (BUILD OK, b36)

- **BUG FIX** €” `ShowTamperEnablePopup()` was defined but never called.** The method existed (line 2270, opens `TamperEnableDialog`) but `FlagTamperEnableBlocked()` (line 2308) only logged cleanup €” the dialog never fired on the CASE B path (apply/re-apply of `sec_tamper` while TP self-defense is active).
- **Fix €” wire the popup into both CASE B call sites:**
  - `FlagTamperEnableBlocked(item)` now calls `ShowTamperEnablePopup();` first (line 2310) before the cleanup log.
  - Both `ApplyAll` (line 3288) and re-apply (line 3296) CASE B branches call `FlagTamperEnableBlocked(item)` โ’ popup fires once per session.
  - Session guard `_tpEnableSessionPopupShown` (bool) prevents duplicate popups across multiple blocked attempts in the same run.
- **Fix €” `item.IsPending` gate at line 4147:** the re-apply pass used to call `FlagTamperEnableBlocked(item)` unconditionally for every `sec_tamper` item, which could unblock/dequeue an item that was intentionally blocked. Added `&& item.IsPending` so the popup/cleanup only fires for items still in the pending queue (the re-apply pass skips non-pending items via the same gate at line 4146).
- **Fix €” bcdedit full path at all 4 sites** (`%SystemRoot%\System32\bcdedit.exe`): lines 1569, 3002, 3171, 3449. Previously line 3002 (SysDef) and 3171 (OriDef) used bare `bcdedit` €” on systems where PATH is not set or the binary moved, these would fail silently. All sites now use the full path; line 3449 (Export query) already had it.
- **Crash log detection on boot:** `App.xaml.cs` now checks for `crash.log` next to the exe at startup (line 658-659) and logs `[BOOT] previous crash.log detected.` so a prior crash is visible in the next session's log.
- Guardrails intact: `uac_off`/`actctr_off` paths untouched, DeferredQueue untouched (toggle = queue only, write on Apply All), WU HEADSHOT mapping, Export/Import, snapshot.json.
- Files: `Views/BackgroundCfgTab.xaml.cs` (popup wire + IsPending gate + bcdedit paths), `App.xaml.cs` (boot crash.log check), `version.json` (1.6.7 / build 36).
- Build (obj/bin wiped): **0 errors** (4 pre-existing CS0414 warnings); deployed `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable.
- Owner runtime verify pending:
  1. TP ON โ’ toggle sec_tamper OFF โ’ Apply All โ’ CASE B fires, `TamperEnableDialog` shown once, cleanup logged, item stays BLOCKED.
  2. Second Apply All (same session) โ’ popup does NOT re-fire (session guard).
  3. Re-apply pass with a non-pending sec_tamper item โ’ no popup, no dequeue (IsPending gate).
  4. SysDef / OriDef bcdedit writes succeed with full path even when PATH is unset.

### [1.6.7] (b35: System Restore direct registry + UI sync + crash handler) - 2026-08-30 (BUILD OK, b35)

- **BUG FIX €” System Restore (`sys_protect`) did nothing on Win11:** the
  `Enable-ComputerRestore`/`Disable-ComputerRestore` cmdlets run without error but
  the registry never changes (PM-verified Win11 bug).
- **Fix €” direct registry write** of `DisableSR`
  (`HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore`):
  - ON = DisableSR 0 (factory, C: protected) / OFF = DisableSR 1 €” C: system drive only,
    other drives stay disabled. Write via `RegistryHelper.WriteValueWithAclBypass`
    (plain write first, SeTakeOwnershipPrivilege fallback per rule 06).
  - Post-write proof: `Get-ItemProperty` re-query logged (`[SYSPROTECT]` lines);
    verify mismatch โ’ sys_protect chip BLOCKED (truthful reporting, H1 hardening kept).
  - `IsSystemDriveProtected()` now reads DisableSR FIRST (authoritative €” the app writes
    it), Win32_ShadowStorage query demoted to fallback (value absent only).
  - OriDef `sys_protect` site simplified: routes through `ApplySystemRestore(true)`.
- **FIX €” UI not syncing after OriDef-REFRESH:** new `UpdateToggleUI(id, isOn)` helper
  forces the `IsOn` PropertyChanged notification even when the value is unchanged
  (two-step write) + clears PENDING + resyncs merged-row parent link. The OriDef
  post-batch loop (sys_protect / bcd_timeout / sec_devdrive / sec_exclusion) now routes
  through it โ’ `[UI-SYNC] <id> refreshed to IsOn=<bool>` logged per item.
- **Crash investigation (PM request):** global exception handlers in `App.xaml.cs`
  (`DispatcherUnhandledException` + `AppDomain.CurrentDomain.UnhandledException`) log the
  full stack trace to `crash.log` next to the exe and show a user-friendly dialog
  (UI-thread exceptions keep the app alive; terminating ones exit after logging).
  Command-correlation logs added: `[BCDEDIT] Executing bcdedit /timeout <n>` before every
  bcdedit write (3 sites) and `[SYSPROTECT] Executing direct registry write...` before
  the DisableSR write €” if a crash happens, crash.log + the last in-app log line show
  which command preceded it.
- **Problem 3 (Tamper Protection self-defense) = correct behavior, no code change** (PM).
- Guardrails intact: DeferredQueue untouched (toggle = queue only, write on Apply All),
  uac_off/actctr_off paths untouched, WU HEADSHOT mapping, Export/Import, snapshot.json.
- Files: `Views/BackgroundCfgTab.xaml.cs` (R1€“R7 + ACL-bypass write),
  `App.xaml.cs` (crash handlers), `version.json` (1.6.7 / build 35).
- Build (obj/bin wiped): **0 errors** (4 pre-existing CS0414 warnings); deployed
  `Portable/` + `OUTPUT_READY/Portable/` via PostBuildCopyPortable.
- Backend proof run (elevated shell): DisableSR write + Get-ItemProperty re-read = OK
  (`DisableSR=0` verified). Owner runtime verify pending:
  1. OriDef โ’ System Restore = ON (C:, DisableSR=0) + `[SYSPROTECT] verified` log.
  2. OriDef โ’ System Startup = ON, UI shows ON, timeout=30 + `[UI-SYNC]` lines.
  3. Force-crash scenario โ’ crash.log created with full stack trace.


### [1.6.7] (label-truth flip: no_remote / no_autoreboot) - 2026-08-30 (BUILD OK, b34)

- **BUG FIX €” `no_remote` (Remote Assistance) and `no_autoreboot` (Reboot on Failure)
  had POSITIVE labels but NEGATIVE mappings** (`OnValue=0`, `MissingMeansOn=false`,
  `CfgValue=0`, `DefaultValue=1`). At Microsoft factory (registry=1) both toggles
  displayed OFF while the labels read as enabled features = UI lied.
- **Fix €” align semantics to the labels (dev phase, IsOn meaning flipped for these
  2 ids):**
  - `no_remote`: `OnValue=1, CfgValue=1, DefaultValue=0, MissingMeansOn=true,
    MicrosoftDefault=1 (unchanged)` €” toggle ON = Remote Assistance Allowed
    (fAllowToGetHelp=1); missing value = ON.
  - `no_autoreboot`: `OnValue=1, CfgValue=1, DefaultValue=0, MissingMeansOn=true,
    MicrosoftDefault=1 (unchanged)` €” toggle ON = automatically restart ON
    (AutoReboot=1); missing value = ON.
- **Labels and ids unchanged.** Log strings in `ApplyNoRemote`/`ApplyNoAutoReboot`
  already said "Allowed/ON" / "Automatically restart ON" for value 1 €” write paths
  (`isOn ? 1 : 0`) now agree with the READ path (`ComputeIsOn`: `current == OnValue`).
- **OriDef writes 1 for both** (MicrosoftDefault already 1, unchanged) โ’ after OriDef
  both toggles display ON truthfully, `[VERIFY] <id>: desired=1, actual=1`.
- **SysDef snapshot restore unaffected** €” raw values via `RestoreRegistryValue`
  (registry RAW values, not catalog semantics).
- Guardrails intact: DeferredQueue (toggle = queue only, write on Apply All),
  WU HEADSHOT mapping, Export/Import, snapshot.json untouched.
- Files: `src/1MoreClick.App/Models/RegistryCatalog.cs` (2 rows), `version.json`
  (1.6.7 / build 34).
- Build (obj/bin wiped): **0 errors**; deployed `Portable/` + `OUTPUT_READY/Portable/`.
- Owner runtime verify (single round) pending:
  1. Fresh load with registry=1 โ’ both toggles ON.
  2. Run OriDef โ’ both ON, registry both =1, `[VERIFY]` logs actual=1.
  3. Toggle OFF โ’ APPLY ALL โ’ registry=0, toggle OFF; toggle ON โ’ APPLY ALL โ’ registry=1.

### [1.6.6] (OriDef factory corrections + dialog button order) - 2026-08-30 (BUILD OK, b33)

- **B1 sec_tamper:** `MicrosoftDefault` corrected 4 โ’ **5** (Tamper Protection ON
  is the Microsoft factory for consumer devices €” PM-verified). OriDef now
  writes 5 instead of 4.
- **B2 sys_protect OriDef:** factory restore now `Enable-ComputerRestore` on the
  system drive (C:) ONLY + `Disable-ComputerRestore` on every other fixed drive
  (per-drive try/catch, partial failure โ’ chip BLOCKED, truthful).
  Log: `[ORIDEF] sys_protect: C:=ON (factory), others=OFF`.
- **B3 no_remote:** `MicrosoftDefault=1` added (factory = Remote Assistance ON,
  fAllowToGetHelp=1 €” was falling through to DELETE).
- **B4 no_autoreboot:** `MicrosoftDefault=1` added €” OriDef now WRITES
  AutoReboot=1 explicitly (item semantics unchanged: item-ON = AutoReboot 0;
  factory = item-OFF).
- **B5 bcd_timeout:** unchanged €” OriDef keeps `bcdedit /timeout 30`.
- **B6 POST-ORIDEF LIVE RE-QUERY:** after the OriDef batch, command-type items
  (`sys_protect`, `bcd_timeout`, `sec_devdrive`, `sec_exclusion`) are re-queried
  via the read-only `ComputeLiveIsOnForExport()` path and toggle `IsOn`
  refreshed truthfully. Log: `[ORIDEF-REFRESH] <id>: IsOn=<bool>`.
- **Dialog button order (all ModernDialogBase dialogs):** two-button dialogs now
  render [•/primary] LEFT, [€/secondary] RIGHT €” `Array.Reverse` removed
  from `ModernMessageDialog` (affects all confirms/info/error popups + Tamper
  Block + CloseGuard). Three-button CloseGuard order unchanged
  ([Apply now] € [Cancel] rightmost). Position/margin only €” no text/color/style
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
- Owner runtime verify pending: run OriDef on Win11 โ’ check
  `[ORIDEF-REFRESH]` lines + TP=5 / fAllowToGetHelp=1 / AutoReboot=1 /
  timeout=30 via Get-ItemProperty; open any confirm popup โ’ OK is LEFT.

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
  €” `pending=none` when the item has no queue entry, otherwise the pending
  bool; `exported` is the value actually written into the JSON.
- **WARNING banner replaced:** the old
  `[EXPORT] WARNING: N pending (unapplied) queue entries €” export captures LIVE...`
  banner is gone. New banner (only when N > 0):
  `>> Export includes N pending (unapplied) toggle(s) as their pending state.`
- **Import path unchanged:** wrapper/legacy parsing and the deferred-queue
  import (Id/IsOn โ’ pending โ’ APPLY ALL) untouched. `profileVersion` stays
  `1.2.0` (item shape `{Id, Category, IsOn, Value}` unchanged).
- Guardrails intact: DeferredQueue/apply paths untouched (export is still a
  strictly read-only pass €” overlay happens in the serialization list only).
  UTF-16 LE BOM preserved (FF FE).
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  (1.6.5 / build 32), `tests/export_roundtrip_test.cs` (new backend test).
- Build `dotnet build -c Release` (obj/bin wiped, restore split): 0 errors
  (4 pre-existing CS0414 warnings); PostBuildCopyPortable deployed `Portable/`
  + `OUTPUT_READY/Portable/` (254,464 bytes @ 2026-08-29 19:03, b32 €”
  version.json b32 in both). New `[EXPORT] ... live=/pending=/exported=`
  strings verified inside the deployed exe binary. Backend round-trip test
  with the shipped Newtonsoft.Json.dll (tests/export_roundtrip_test.cs):
  wrapper serializeโ’parse OK / legacy root-list OK โ’ RESULT: PASS.
- Owner runtime verify pending: toggle 3 items WITHOUT APPLY โ’ Export โ’ JSON
  shows the 3 toggled values + `[EXPORT]` triples; APPLY โ’ Export again โ’
  same values (live now matches).

### [1.6.5] (Export/Import integrity: live-state export + round-trip fix) - 2026-08-29 (BUILD OK, b31)

- **Stale export root cause fixed:** `ExportCfg_Click` previously read the cached
  UI ViewModel (`i.IsOn`), which can be stale/dirty (toggle clicks only QUEUE
  until APPLY ALL; UI state never re-syncs with the machine). Export now reads
  LIVE state per item via new `ComputeLiveIsOnForExport()` €” a strictly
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
  fall back to VM state with an explicit `[EXPORT] ... falling back` line €”
  never silent). A `[EXPORT] WARNING: N pending (unapplied)` banner appears
  when the deferred queue is non-empty (export = LIVE committed state).
- **Profile format version bumped to 1.2.0:** payload now carries
  `profileVersion: "1.2.0"` alongside legacy `appVersion` + `timestamp`
  (item entry shape `{Id, Category, IsOn, Value}` unchanged €” old consumers
  of the items array unaffected).
- **Export round-trip fixed (root-level bug):** `ImportCfg_Click` used to
  `DeserializeObject<List<...>>` on the ROOT, but b30's export writes a wrapper
  object €” importing your OWN export threw and logged "Import failed". Import
  now accepts BOTH the wrapper (`{ ... items:[...] }` โ’ parses `items`) and
  legacy root-list profiles; legacy semantics preserved. The deferred-queue
  import path (Id/IsOn โ’ pending โ’ APPLY ALL) is untouched.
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
  OK / legacy parse OK / serializeโ’parseโ’ToObject OK. Owner runtime verify
  pending: toggle 3 items โ’ APPLY โ’ Export โ’ JSON matches live registry.

### [1.6.4] (DeadEnd ON color โ’ neutral dark gray) - 2026-08-27 (BUILD OK, b30)

- **DeadEnd ON color fixed (owner request):** extreme-active card label +
  locked-row hint text in `RenderWuUi()` HEADSHOT cards now use
  `new SolidColorBrush(Colors.DarkGray)` (#FFA9A9A9, frozen per render pass)
  instead of `AccentBrush` (theme teal/green). Whole locked board now reads
  dead/inactive gray/black like the OFF state €” no teal/green, no ShockingPink.
- BLOCKED chips (~line 420) intentionally untouched €” that chip reports
  write-blocking (TP/admin), not DeadEnd state. ShockingPink/NeonGreen
  definitions KEPT in Styles.xaml for future use.
- Guardrails intact: DeferredQueue/apply paths, WU/HEADSHOT macro logic,
  reverse-mapping, Thai tsundere texts unchanged. UTF-16 LE BOM preserved (FF FE).
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`.
- Build `dotnet build -c Release` (obj/bin wiped): 0 warnings / 0 errors;
  PostBuildCopyPortable deployed `Portable/` + `OUTPUT_READY/Portable/`.
  Live visual verify pending owner run (DeadEnd ON โ’ gray/black, not green/pink).

### [1.6.4] (TP popup URI โ’ threatsettings page) - 2026-08-27 (BUILD OK, b29)

- **TP popup URI round two:** b28's `windowsdefender://threat` still landed on the
  MAIN "Virus & threat protection" page €” owner needs the SETTINGS page (where
  "Manage settings" lives). All three launch paths ([DEP] toggle-time, [POPUP]
  APPLY ALL, legacy `ShowTamperProtectionDialog`) now chain three tiers:
  `windowsdefender://threatsettings` FIRST โ’ `ms-settings:windowsdefender`
  fallback โ’ last resort `windowsdefender://` root.
- **Log line:** primary success emits `[POPUP] Opened Virus & threat protection
  settings page` on every path ([DEP]/legacy paths keep their banner prefixes);
  per-tier fallback logs unchanged in style.

### [1.6.4] (TP popup URI fix + DeadEnd ON color revert) - 2026-08-27 (BUILD OK, b28)

- **TP popup URI:** all three launch paths ([DEP] toggle-time, [POPUP] APPLY ALL,
  legacy `ShowTamperProtectionDialog`) now open `windowsdefender://threat` €”
  the "Virus & threat protection settings" page DIRECTLY. Was
  `windowsdefender://Threats` (+ `threat/` variant on legacy path);
  fallback `ms-settings:windowsdefender` unchanged.
- **DeadEnd ON color reverted to theme default (teal/green):** extreme-active
  card label + locked-row hint text in `RenderWuUi()` HEADSHOT cards use
  `AccentBrush` (teal/green per active theme) instead of ShockingPink.
  BLOCKED chips (~line 414) intentionally untouched €” that chip reports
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
  from `version.json` โ’ title shows `1 More Click v1.6.4 (b27)` (fallback
  `1 More Click` when version.json missing/unreadable). No more stale numbers.
- **Popup palette revert (popups ONLY):** ShockingPink/NeonGreen removed from all
  popup surfaces in `Views/BackgroundCfgTab.xaml.cs` โ’ theme defaults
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

### [1.6.4] (ALL popups โ’ Tsundere Thai + Modern style) - 2026-08-26 (BUILD OK, b27)

- **Zero MessageBox.Show policy enforced:** scan of src/ shows NO remaining
  `MessageBox.Show`. All 14 leftover call sites now use dialogs inheriting the
  existing `ModernDialogBase` chrome (WindowStyle=None + AllowsTransparency +
  CornerRadius=8 + DropShadowEffect BlurRadius=10 / ShadowDepth=3 / Opacity=0.3 +
  custom title bar with • and full-surface drag move).
- **New generic dialog:** `ModernMessageDialog : ModernDialogBase` (code-only) with
  static helpers `ModernPopup.Info` / `.Error` / `.Confirm` €” one-liner call sites.
  Palette rule applied: ShockingPink (#FFFF007F) for error/warning glyphs,
  NeonGreen (#FF39FF14) for confirm primary action.
- **Converted in `Views/BackgroundCfgTab.xaml.cs` (all Thai tsundere, varied phrasing):**
  ctor non-admin warning; APPLY ALL admin error; Explorer-restart info;
  legacy `ShowTamperProtectionDialog` (now reuses `TamperBlockDialog`, still opens
  `windowsdefender://threat/`); UAC-fail error (keeps per-key failure list);
  UAC-restart-required info; SysDef admin error + snapshot-restore confirm;
  OriDef admin error + factory-reset confirm ("เธเธฐเธเธทเธเธเนเธฒเนเธฃเธเธเธฒเธเธเธฃเธดเธเน €?");
  Import-profile confirm ("เธเธฐ import เนเธเธฃเนเธเธฅเนเธเธฃเธดเธเน €?"); Lazarus Pit confirm
  ("LAZARUS PIT €!").
- **Converted elsewhere:** `App.xaml.cs` startup non-admin warning โ’
  `ModernPopup.Error(null, ...)` (CenterScreen when no owner; silent exit fallback if
  theme not ready); `MainWindow.xaml.cs` tab-open exception handler โ’ tsundere
  modern dialog wrapped in try/catch (never crashes inside the crash handler).
- **TP popup opens Virus & threat protection DIRECTLY:** both `[DEP]` and `[POPUP]`
  paths now launch `windowsdefender://Threats` FIRST with `ms-settings:windowsdefender`
  as fallback (was ms-settings first). Doc comment updated. No apply/queue logic touched.
- **Title bar version:** unchanged mechanism €” reads `version.json`
  (`"version":"1.6.4"`, `"build_number":27`) โ’ title shows build marker [b27].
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
    returned BLOCKED with NO popup mark €” this was the owner's repro log case.
  - RTP durability revert ("RTP self-defense reverted ... Requires Tamper Protection
    OFF first") also re-arms the popup (`sec_rtp` โ TamperDependentIds).
- Signature: `MarkDefenderTpBlock(item, turnOn, classified, string rawError = null)`;
  all 4 call sites pass the raw write error / exception message.
- **OriDef/DeadEnd (Bug 2):** fix already present since b25 and VERIFIED in place €”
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
  family (master `sec_defender` + all `TamperDependentIds`), not just the master €”
  any TP self-defense OFF block re-arms the guided popup. Trigger still requires the
  exact `ClassifyWriteFailure` self-defense message; "Defender engine still active"
  branch stays popup-free.
- **TP Block Popup merged + localized (tsundere Thai):** `TamperDependencyDialog` +
  `TamperActiveDialog` merged into ONE `TamperBlockDialog`. Title
  *"Tamper Protection €”เธเธฐ!"*; buttons **[เนเธ”— Windows Security €”เธตเน]** โ’
  `ms-settings:windowsdefender` FIRST (fallback `windowsdefender://Threats`) /
  **[€เนเธญเธ (Later)]** keeps toggle PENDING. Toggle-time path (`[DEP]`) and
  APPLY ALL path (`[POPUP]`) both use it.
- **OriDef/DeadEnd state conflict fixed:** pressing OriDef while DeadEnd/Paradise7
  extreme is ON now clears `_deadEndExtreme`/`_paradise7Extreme`, sets macro heads to
  Microsoft factory (DeadEnd=0, OS=1, Driver=1, Store=1, Paradise7=0), clears WU
  pending flags, refreshes HEADSHOT buttons and re-renders โ’ board UNLOCKED, UI
  reflects factory values. `[ORIDEF] DeadEnd/Paradise7 cleared - HEADSHOT board unlocked`
  logged.
- **Modern custom-chrome popups:** new abstract `ModernDialogBase` €” WindowStyle=None +
  AllowsTransparency + rounded CornerRadius=8 + DropShadowEffect (BlurRadius=10,
  ShadowDepth=3, Opacity=0.3) + custom title bar with • close button + full-surface
  drag move. All app popups (CloseGuard, TamperBlock) inherit it.
- **Close Guard UX-1 tsundere Thai:** Title *"€”เนเธญเธ! เธขเธฑเธเนเธกเนเนเธ”เน—"*;
  buttons [—€ (Apply now)] / [—เธ (Discard)] / [เธเธดเธ”เธเนเธญเธ (Cancel)];
  Apply-now button uses NeonGreen success treatment.
- **Palette expansion (`Resources/Styles.xaml`):** `ShockingPinkBrush #FFFF007F` +
  `NeonGreenBrush #FF39FF14` (+ Color twins). ShockingPink applied to extreme-active
  HEADSHOT card labels, locked-row lock indicators, BLOCKED chips and the TP popup
  warning glyph. NeonGreen applied to the close-guard Apply-now success action.
- **Button/card shadows reduced 50%:** NeoCard + NeoBtn (normal & pressed)
  DropShadowEffect Opacity 1 โ’ 0.5.
- **Encoding guard:** both edited files restored to their original UTF-16 LE BOM
  encoding after edits (Thai strings compile/display correctly).
- Files: `Views/BackgroundCfgTab.xaml.cs`, `Resources/Styles.xaml`, `version.json`
  (1.6.2 / build 25).
- Build 0 errors / 4 pre-existing CS0414 warnings (clean obj/bin, Release);
  deployed Portable/ + OUTPUT_READY/Portable/ €” 3 exe copies identical
  (246,784 bytes, SHA256 prefix AE50BF41CC4449DC). Interactive runtime verification
  (popup click-through + OriDef round-trip on elevated Win11) pending owner session.

### [1.6.1] (TP auto-open popup €” Defender OFF blocked by Tamper self-defense) - 2026-08-26 (BUILD OK, b24)

- **When Defender (`sec_defender`, master) OFF is blocked during APPLY ALL by the
  Tamper Protection self-defense, a guided modal popup shows ONCE per APPLY ALL session:**
  - Title **"Tamper Protection Active"**; message *"Windows Defender cannot be disabled
    while Tamper Protection is ON. You must disable it manually in Windows Security."*
  - **[Open Windows Security]** โ’ `Process.Start("ms-settings:windowsdefender")`
    (fallback `windowsdefender://Threats`, else a `[POPUP]` error line).
  - **[Later]** โ’ closes the popup; the Defender toggle **stays PENDING** (re-queued OFF
    in `_systemPendingStates` + `_hasSystemPending`), so a later APPLY ALL retries after
    Tamper Protection is disabled manually in Windows Security.
- **Detection reuses the existing `ClassifyWriteFailure` self-defense message:** the
  popup fires only when the classified text is exactly *"Tamper Protection self-defense
  ACTIVE"* for a Defender-master OFF write €” never on the "Defender engine still active"
  branch (that path keeps its truthful BLOCKED chip and no popup).
- **Log:** `[POPUP] TP self-defense detected, opened Windows Security.` (Open) /
  `[POPUP] TP self-defense detected €” user chose Later; Defender toggle stays PENDING.` (Later).
- **DeferredQueue compliant (07_deferred_queue.md):** writes still only on APPLY ALL;
  toggle clicks only queue. No parallel mechanism. WU / HEADSHOT / supercombo-lock /
  revmap paths untouched; no auto-restart or force-close anything.
- Files: `Views/BackgroundCfgTab.xaml.cs` (`TamperActiveDialog` code-only Window,
  `MarkDefenderTpBlock`, `ShowTamperActivePopup`, apply-batch re-seed + per-session flag),
  `version.json` (1.6.1 / build 24).
- Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/.
### [1.6.1] (WU semantics alignment €” wu_os inversion + MissingMeansOn) - 2026-08-25 (BUILD OK, b23)

- **BUG FIX €” `wu_os` (`NoAutoUpdate`) semantics were inverted relative to the toggle.**
  - Toggle ON now = **Windows updates ENABLED**: writes `NoAutoUpdate=0` (also the
    Microsoft factory); toggle OFF = **updates BLOCKED**: writes `NoAutoUpdate=1`.
  - `MissingMeansOn=true` for `wu_os` (absent value = updates ON). Read-back unchanged
    (`ComputeIsOn`: `current == OnValue`), so on-load polarity stays consistent.
- **`MissingMeansOn=true` added to `wu_store`** (absent `AutoDownload` = store auto-download ON).
  `wu_driver` already had it. `wu_latest` / `wu_msprod` keep `false` (factory = extras OFF).
- **`MicrosoftDefault=0` added to `wu_os`** so OriDef restores the true MS factory โ’
  post-OriDef display is truthful: services ON, wu_os ON, wu_driver ON, wu_store ON,
  wu_latest OFF, wu_msprod OFF.
- **Supercombo/revmap consistency preserved:** DeadEnd APPLY writes `NoAutoUpdate=1`,
  Paradise7 APPLY writes `0`/absent; on-load all-ON โ’ Paradise7, all-OFF โ’ DeadEnd.
- Files: `Models/RegistryCatalog.cs`, `docs/headshot_reference.md`, `version.json`
  (1.6.1 / build 23).
- Build 0 errors (clean obj/bin, Release); deployed Portable/ + OUTPUT_READY/Portable/.
### [1.6.1] (OriDef semantics fix €” Microsoft factory defaults) - 2026-08-25 (BUILD OK)

- **BUG FIX €” OriDef previously behaved like SysDef:** it read `snapshot.json` to
  decide delete-vs-write and wrote `DefaultValue`. Now `OriDef` restores **Microsoft
  factory defaults** (clean Windows state) and never touches the snapshot.
- **New `MicrosoftDefault` catalog field** (`RegistryCatalog.RegistryEntry` +
  `CfgItemVm` mapping, `object`, `null` โ’ DELETE semantics):
  - `show_hidden` Hidden = **2**, `show_ext` HideFileExt = **1**, `show_sysfiles`
    ShowSuperHidden = **0** (File Explorer factory)
  - `wu_store` AutoDownload = **4**, `wu_driver` ExcludeWUDriversInQualityUpdate = **0**
  - `sec_defender` DisableAntiSpyware = **0**, `sec_tamper` TamperProtection = **4**
- **New `RestoreOriDefFactoryValue` path (registry items):**
  - `MicrosoftDefault` defined โ’ write it (ACL-aware for security/ACL items) +
    log `[ORIDEF] <id>: Microsoft factory = <value>`
  - no `MicrosoftDefault` โ’ DELETE the registry value +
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

### [1.6.0] (B-5 €” Explorer additions: shortcut arrow + classic context menu) - 2026-08-25 (BUILD OK)

- **New toggle `lnk_arrow_off` €” Shortcut Arrow Removal (File Explorer category):**
  - Registry: `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer`, value
    `IsShortcut` (STRING). **ON** = write empty string `""` (arrow overlay removed);
    **OFF** = DELETE the value (arrow restored). Supported win10+win11.
  - Log: `[EXPLORER] Shortcut arrow: ON/OFF` + per-item `[VERIFY] lnk_arrow_off`.
- **New toggle `ctx_classic` €” Classic Context Menu, Win10-style (Win11 only):**
  - Registry: `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`,
    default value `""`. **ON** = create key + default `""` (classic menu);
    **OFF** = DELETE the whole `{86ca1aa0-...}` CLSID key (modern Win11 menu).
    New `RegistryHelper.DeleteKeyTree` (same style as DeleteValue: idempotent, never throws)
    + `RegistryHelper.KeyExists` for the READ side.
  - Log: `[EXPLORER] Context menu: classic/modern` + per-item `[VERIFY] ctx_classic`.
- **DeferredQueue compliance (07_deferred_queue.md):** both items are catalog entries
  (`RegistryCatalog.All`, category `explorer`) routed via the EXISTING
  `SystemSpecialAction` map โ’ toggle click only queues (— PENDING); writes happen ONLY
  on APPLY ALL through the same pipeline (per-item try/catch; one failure never aborts).
  Safety-net routing also added inside `ApplyToggle` ahead of the DWORD explorer path.
- **Bulk coverage:** SysDef restores from snapshot (null/ABSENT โ’ delete semantics),
  OriDef restores factory (arrow shown / modern menu), Export/Import include both ids
  automatically (generic `_allItems` loops). Snapshot READ: arrow ON โ” IsShortcut exists;
  classic ON โ” InprocServer32 key exists.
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

### [1.5.2] (B-3 P7 €” regression fix: tamper row + master cascade lock + Dev Drive gating) - 2026-08-25 (BUILD OK)

- **R1 €” Security category = EXACTLY the 11 KB rows (incl. Tamper):**
  - `sec_devencrypt` (Device Encryption) moved OUT of `security` into the **EXISTING
    `system` category** per owner decision (Option 3). Id/registry/snapshot key unchanged
    (`PreventDeviceEncryption`), so SysDef/OriDef/Export/Import + `enc_off โ’ sec_devencrypt`
    snapshot compat are untouched. Row stays fully functional under System Settings.
  - `RequiresAclBypass=true` kept on the item so its write keeps flowing through
    `WriteValueWithAclBypass` exactly as before €” **no new write path**.
  - Security display order == catalog order == KB order:
    win_defender, rtp, tamper, devdrive, cloudprot, samplesubmit,
    ss_defender, ss_edge, ss_store, pua, exclusion. Tamper row confirmed present.
- **R2 €” Defender master cascade restored WITH extreme lock (`BackgroundCfgTab.xaml.cs`):**
  - Master (`sec_defender`) queued **OFF** โ’ `CascadeSecuritySubItemsOff()` slides every
    cascade target OFF through the SAME deferred queue AND locks+grays the rows
    (`IsLocked=true` โ’ toggle disabled + opacity 0.3 via XAML DataTrigger €” extreme-mode
    render semantics). Log: `[CASCADE] <id>: defender master OFF -> queued OFF + pending + LOCKED`.
  - Master queued/flipped **ON** โ’ new `UnlockSecuritySubItems()`: unlocks all cascade rows
    and cancels ONLY the OFF-queues this cascade itself created; pre-cascade states are
    restored from `_cascadeSavedStates` ("states preserved"). User-originated OFF queues
    survive (last-click-wins applies to the master click).
  - **On-load:** `RefreshSecurityMasterLockFromRegistry()` bakes the lock BEFORE the first
    render when the loaded registry reports Defender disabled (`sec_defender.IsOn == false`).
    Log: `[LOCK] security sub-toggles locked (Defender disabled detected on load)`.
  - `_cascadeSavedStates` cleared after each APPLY security batch (queues consumed either way).
- **R3 €” Dev Drive Protection is now a WORKING toggle on Windows 11 23H2+:**
  - Build gating in `RenderList`: gray "not supported" ONLY when real OS build < **22631**
    (registry `CurrentBuildNumber`, fallback `Environment.OSVersion`) or target โ  win11.
    The blanket research-based gray (empty `SupportedOS`) is gone €” "research inconclusive"
    is no longer a reason to gray a supported OS.
  - Write path reuses the EXISTING command machinery (same as sec_exclusion):
    `fsutil devdrv query` lists Dev Drive volumes; ON writes
    `fsutil devdrv setFsFilterPolicy <vol> default`, OFF writes `... detachable`.
    Every denied/unsupported write is classified truthfully via `ClassifyWriteFailure`
    and shows the BLOCKED chip €” no fake OK. No volumes found โ’ truthful BLOCKED message.
- **R4 €” APPLY ORDER untouched:** `SecurityOrderFirst { sec_tamper, sec_defender }` +
  `SecuritySubItemIds` unchanged โ’ batch still sequences tamper โ’ win_defender โ’ rtp โ’ rest;
  `[ORDER] security batch sequenced: tamper first (...)` log preserved. Regression-checked:
  uac_off / actctr_off / WU extreme paths not touched by this patch.
- Version bump: 1.5.1 b19 โ’ **1.5.2 b20** (bug fix = patch). Build: clean obj/bin,
  **0 errors** (pre-existing CS0414 warnings only), deployed Portable/ + OUTPUT_READY/Portable/.

### [1.5.1] (B-3 P6 €” Defender master cascade + popup wiring fix + leftover row removal) - 2026-08-24 (BUILD OK)

- **Defender master cascade replaces A1 gray/lock** (`BackgroundCfgTab.xaml.cs`):
  - `ApplyMasterSwitchLock()` / `LockSecuritySubItems()` / `UnlockSecuritySubItems()`
    and the `_securityMasterLock` flag were **deleted**. The Defender master
    (`sec_defender`) queued **OFF** now **cascades** (`CascadeSecuritySubItemsOff()`)
    through the SAME deferred queue €” security toggles SLIDE OFF with a `— PENDING`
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
  the **desired position** (`item.IsOn = turnOn` €” no silent snap-back) with the red
  `BLOCKED` chip + logged reason. Window refocus re-reads every BLOCKED security row,
  snaps it to registry truth, and clears the chip (pending queues still win).
- Version bump: 1.5.0 b18 โ’ **1.5.1 b19**. Build: clean obj/bin, **0 errors / 0 warnings
  (Release)**, deployed Portable/ + OUTPUT_READY/Portable/.

### [1.5.0] (B-3 P5 €” sidebar order, security labels/order, tamper auto-queue + popup warp) - 2026-08-24 (BUILD OK)

- **Sidebar order fixed** (`BackgroundCfgTab.xaml`): 1 ๐“ File Explorer โ’ 2 – System Settings
  โ’ 3 ๐” Windows Update โ’ 4 ๐ก๏ธ Windows Security โ’ 5 โ๏ธ LAZARUS PIT Rescue (bottom;
  button conversion deferred €” only order changed).
- **Windows Security items reordered + exact labels** (`RegistryCatalog.cs`, registry
  ids/values untouched): Windows Defender, Real-time Protection, Tamper Protection,
  Dev Drive Protection, Cloud-Delivered Protection, Automatic Sample Submission,
  SmartScreen | Defender / Edge / Store / PUA, Drive Exclusion, Device Encryption.
  - `sec_smartscreen` (generic Explorer SmartScreenEnabled row) kept in catalog but HIDDEN
    from the display list (`SecurityHiddenIds`) €” superseded by the three specific rows;
    SysDef/OriDef/Export/Import coverage unchanged.
- **Tamper dependency UX v2** (`BackgroundCfgTab.xaml.cs`):
  - Queueing any Defender-family item OFF (master sec_defender, sec_rtp, sec_cloudprot,
    sec_samplesubmit, sec_pua, sec_exclusion, sec_devdrive) while registry reports TP ON
    auto-queues Tamper OFF through the SAME deferred queue + logs `[DEP] Tamper auto-queued OFF (master lock)`.
  - Queueing Tamper OFF directly also triggers the flow. ONE popup per queue episode:
    Title "Tamper Protection", buttons [Open Windows Security]โ’`windowsdefender://Threats`
    (fallback `ms-settings:windowsdefender`) / [Later]. TP already OFF โ’ no popup/no auto-queue.
  - Manual flip of Tamper after auto-queue respected (last click wins, prompt re-armed);
    window Activated re-reads Tamper registry and refreshes UI; APPLY ALL [VERIFY]/BLOCKED
    flow unchanged (truthful if user ignored the manual flip).
- **Bug fix (id drift):** `MasterSwitchIds["security"]` / `SecurityOrderFirst` referenced the
  stale legacy id `win_defender` that no longer exists in the catalog €” the A1 Defender
  master lock was silently dead since P4. Now resolves via `IsSecurityMaster()` against
  `sec_defender`; master lock + runtime-verify branch live again.
- Version bump: 1.4.0 b17 โ’ **1.5.0 b18** (new feature = minor). Build: clean obj/bin,
  **0 errors** (4 pre-existing CS0414 warnings), deployed Portable/ + OUTPUT_READY/Portable/.

### [1.4.0] (B-3 P4 €” merge old "Windows Security" category into "Security") - 2026-08-24 (BUILD OK)

- **Legacy `defender` category DELETED** (pre-B-3 sidebar row + its 4 catalog entries):
  removed ids `defender_off` (DisableAntiSpyware), `tamper_off` (TamperProtection),
  `smartscreen_off` (EnableSmartScreen), `enc_off` (PreventDeviceEncryption) €” the first
  three were duplicates of `sec_defender` / `sec_tamper` / `sec_smartscreen`; no registry
  value is now controlled by more than one toggle.
- **Unique item migrated:** `enc_off` โ’ **`sec_devencrypt`** ("Disable Device Encryption"),
  category `security`. Hive/path/valueName/ON-OFF semantics preserved exactly
  (HKLM\SYSTEM\CurrentControlSet\Control\BitLocker / PreventDeviceEncryption / DWORD,
  CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false €” ON = encryption disabled,
  legacy meaning kept intentionally).
- **Sidebar:** CatDefender RadioButton removed; CatSecurity label renamed
  "๐” Security" โ’ "๐ก๏ธ Windows Security" (familiar name for technicians); header label map updated.
- **Orphan cleanup:** `SecurityOrderFirst` now `{ sec_tamper, win_defender }`;
  `IsDefenderSelfDefenseItem()` dropped dead `tamper_off`/`defender` branches.
- **Coverage verified:** migrated item automatically flows through the security deferred
  queue (Category=="security" batch, ACL-bypass write, [VERIFY], ClassifyWriteFailure),
  SysDef/OriDef bulk restore (generic `_allItems` loops) and Export/Import (id-based).
  Snapshot compat mapping added: `enc_off` โ’ `sec_devencrypt` so OriDef keeps its
  delete-if-absent semantics on existing installs.
- Grep clean: no remaining references to `CatDefender`, `defender_off`, `smartscreen_off`,
  or code-level `tamper_off`/category `"defender"` in src/.
- Build: **0 errors / 0 warnings** (clean obj/bin). Deployed Portable/ +
  OUTPUT_READY/Portable/. Runtime verify on live Win11 pending owner test.

### [1.4.0] (B-3 Phase 3 €” Windows Security full catalog + truthful hardening) - 2026-08-24 (BUILD OK)

- **New security catalog items (RegistryCatalog.cs, category `security`):**
  `sec_rtp`, `sec_devdrive` (gated/grayed €” not registry-controllable, research result),
  `sec_cloudprot` (SpynetReporting), `sec_samplesubmit` (SubmitSamplesConsent),
  `sec_ss_defender` (EnableSmartScreen policy), `sec_ss_edge` (Edge SmartScreenEnabled),
  `sec_ss_store` (AppHost EnableWebContentEvaluation), `sec_pua` (PUAProtection),
  `sec_exclusion` (command-type). Values verified against Microsoft Learn; corrections
  marked **(fixed)** in docs/headshot_reference.md ยง7:
  RTP path corrected to `Policies\...\Real-Time Protection`; MAPS ON=`2` (advanced);
  SubmitSamplesConsent 1=auto-safe / 2=never.
- **APPLY ALL security ordering:** tamper_off โ’ win_defender โ’ rtp โ’ rest
  (`[ORDER] security batch sequenced: tamper first.`); per-item `[VERIFY]` + OK/BLOCKED summaries;
  single failure never aborts the batch. Writes only via existing
  `WriteValueWithAclBypass` + `ClassifyWriteFailure` paths.
- **RTP durability (truthful):** after OFF write wait 3s and re-read; reverted by self-defense
  โ’ BLOCKED "RTP self-defense reverted the change. Requires Tamper Protection OFF first."
  No fake OK, no background watcher.
- **A1 Defender master lock:** `win_defender` OFF queues all security sub-items OFF and locks/grays
  them (extreme-mode render path); ON unlocks preserving sub states; permanent disable detected on
  load renders locked. Sub writes are real; blocked writes show BLOCKED chip.
- **A2 Runtime verification:** after disable write, check MsMpEng process / WinDefend service;
  engine alive โ’ BLOCKED "Defender engine still active (MsMpEng running). Registry disable ignored
  on this build. TP must be OFF; reboot may be required." Log `[VERIFY-RUNTIME] win_defender: process=<alive/dead>`.
- **Exclusion item:** ON = Add-MpPreference per ready Fixed/Removable drive (DriveInfo),
  list saved to `exclusions_added.json`; OFF = Remove-MpPreference ONLY those saved paths,
  file cleared. User-manual exclusions never touched. Failures โ’ ClassifyWriteFailure + BLOCKED chip.
- **Hardening H1€“H4:**
  - H1 OriDef SystemRestore: per-drive enable with individual try/catch; failed drives counted in BLOCKED summary.
  - H2 UAC OriDef log matches written values (`ConsentPromptBehaviorAdmin=5` โ’ "UAC restored to default (enabled)"); never prints "Never notify" when writing defaults.
  - H3 `[DEBUG-TP]` now logs `Reason=elevated+access-denied|tp-registry-active` instead of the raw TPactive field.
  - H4 OriDef/SysDef per-item snapshot-path logs: `[RESTORE] <id>: present in snapshot -> write <v>` / `absent -> DELETE value`.
- **Docs:** docs/headshot_reference.md ยง7 added (full Phase 3 table + corrections + A4 note:
  DisableAntiSpyware deprecated/ignored on modern Win10/11 client; Smart App Control is a separate
  system not controlled by this app €” informational only).
- **Files:** `Models/RegistryCatalog.cs`, `Models/CfgItemVm.cs`, `Views/BackgroundCfgTab.xaml(.cs)`,
  `docs/headshot_reference.md`.
- Build: **0 errors** (6 pre-existing CS0414 warnings). Deployed Portable/ +
  OUTPUT_READY/Portable/. version.json โ’ 1.4.0 / build 17.

### [1.3.0] (B-3 Phase 2 €” Security bulk coverage + OriDef Delete semantics) - 2026-08-23 (BUILD OK)

- **Security bulk coverage (SysDef / Original Default / Export / Import):**
  - Every `security`-category item (`sec_defender` / `sec_tamper` / `sec_smartscreen`) now
    participates in `SysDef_Click`, `OriDef_Click`, `ExportCfg_Click`, `ImportCfg_Click`.
  - All security / WU-service / `RequiresAclBypass` restores route through
    `WriteValueWithAclBypass`; per-item results classified via `ClassifyWriteFailure`.
  - Per-item `[VERIFY] <id>: desired=€, actual=€` log + `OK(n)/BLOCKED(n)` batch summary
    added to SysDef and OriDef restore loops (`[SysDef] restore summary €” €`,
    `[OriDef] restore summary €” €`).
- **OriDef DELETE semantics (uniform across ALL categories):**
  - When the immutable snapshot recorded a value **ABSENT** at first run, OriDef (and SysDef)
    now **DELETE** the registry value (restoring that absence) instead of writing a synthetic
    default โ’ logs `[RESTORE] <id>: absent in snapshot -> DELETE registry value.`
  - When the snapshot recorded the value PRESENT, SysDef writes the snapshot value verbatim and
    OriDef writes the factory Microsoft default (existing behavior). A single blocked / deleted
    item never aborts the batch.
- **Status chip upgrade (PENDING โ’ BLOCKED):**
  - Added `CfgItemVm.IsBlocked` (+ computed `IsPendingVisible` / `IsBlockedVisible`).
  - New distinct **`— BLOCKED`** chip (red) in the generic row template (XAML) and the WU
    SUPERCOMBO rows; the amber PENDING chip hides while an item is BLOCKED so exactly one shows.
  - Transitions: queued-not-applied โ’ PENDING; last apply blocked โ’ BLOCKED (PENDING cleared);
    actual == desired โ’ both cleared. Chips refresh live via `RenderList()` after each APPLY ALL.
- **Post-apply resilience (inherited):** every restore write is try/catch; failures logged via
  `ClassifyWriteFailure`; a single failure/blocked item never aborts the batch.
- **Files:** `Models/CfgItemVm.cs`, `Views/BackgroundCfgTab.xaml`, `Views/BackgroundCfgTab.xaml.cs`,
  `docs/headshot_reference.md`.
- Build: **0 errors** (clean `dotnet build --no-incremental`). Deployed to Portable/ +
  OUTPUT_READY/Portable/ (identical bytes). Runtime verify of chips/delete pending on a live machine.

### [1.3.0] (UX €” close guard for pending changes) - 2026-08-23 (BUILD OK)

- **Feature (UX-1):** closing the window with unapplied deferred-queue items now asks
  before discarding, instead of silently losing the pending queue.
  - Dirty state is derived live from the deferred queue itself (`item.IsPending` over
    `_allItems`), so EVERY queue entry point (row toggle, merged row, WU macro queue via
    `ComputeMacroStates`, import) marks the tab dirty with zero changes to those paths.
    APPLY ALL clears `IsPending` โ’ dirty state clears with it. No pending state is
    persisted to disk.
  - `MainWindow.Closing` โ’ `BackgroundCfgTab.ConfirmClose()`:
    - not dirty โ’ silent close (unchanged behavior);
    - dirty โ’ modal 3-choice dialog, text `You have N pending changes not applied.`:
      - **Apply now** โ’ logs `[CLOSE-GUARD] Apply now`, runs the existing `ApplyAll_Click`
        handler (single write path €” no parallel mechanism), then closes;
      - **Discard** โ’ logs `[CLOSE-GUARD] Discard`, closes without writing anything;
      - **Cancel** (button / Esc / title-bar X) โ’ logs `[CLOSE-GUARD] Cancel`,
        close aborted, pending queue intact.
  - Dialog is a code-only `Window` (`CloseGuardDialog`, same file €” no csproj change).
- **Guardrails:** apply loop / render / lock / revmap untouched; writes still only on
  APPLY ALL; snapshot.json semantics unchanged; regression surface limited to
  `MainWindow.xaml.cs` (Closing subscription) + additive members in
  `Views/BackgroundCfgTab.xaml.cs`.
- **Files:** `MainWindow.xaml.cs`, `Views/BackgroundCfgTab.xaml.cs`, `version.json`
  (1.3.0 / build 16). Build: clean `dotnet build --no-incremental` โ’ 0 errors
  (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/
  (exe 238,080 bytes each, `fc /b` no differences; version.json copied to both).
- **Runtime note:** interactive Cancel/Discard/Apply-now round-trip requires an elevated
  Windows session; verified at build + deploy level here.

### [1.2.8] (BUG FIX €” reverse-mapping debug proof + TP message classification per spec) - 2026-08-22 (BUILD OK)

- **Bug 1 €” reverse mapping: owner log shows all 8 WU false but DeadEnd=False:**
  - Owner proof: `[LOAD] On-load WU states: ... (all false)` followed by
    `[HEADSHOT] deadEnd = False. ... DEext=False, P7ext=False`.
  - Audit: `ReverseMapMacroState()` evaluation itself is correct (allLoaded && all==false โ’
    `_deadEndExtreme=true` + `_macroState.DeadEnd=true`; all true โ’ Paradise7; null/mixed โ’
    both OFF + unlock). The `[HEADSHOT]` line can ONLY originate from `HeadshotToggle_Click`
    (no other caller, no programmatic `PerformClick`), whose `deadEnd`/`turningOn=false`
    branch is what clears `_deadEndExtreme`.
  - Fix (observability, per guardrails €” no logic/render/apply changes):
    - `[DEBUG-REVMAP] All 8 WU = false? Checking... allLoaded=<bool>, allOff=<bool>, allOn=<bool>`
      logged BEFORE the extreme decision.
    - `[DEBUG-REVMAP] Result: Paradise7=<bool>, DeadEnd=<bool>, P7ext=<bool>, DEext=<bool>`
      logged AFTER the decision.
    - `[DEBUG-REVMAP-IN] HeadshotToggle_Click tag=<tag> turningOn=<bool> BEFORE: DE=...,P7=...,DEext=...,P7ext=...`
      logged at handler entry, so the next owner run proves whether the extreme flags were
      already wiped before a click (spurious wipe) or set correctly and cleared by a real click.
- **Bug 2 €” TP blocked message said "run as Administrator" while elevated:**
  - Owner proof: `BLOCKED: Disable Tamper Protection: BLOCKED: ERROR: Access denied €” run as Administrator.`
  - Root cause: `ClassifyWriteFailure` gated the self-defense message on `IsTamperProtectionActive()`;
    when that registry read misreports (value โ  5 while TP still enforcing), elevated Defender/Tamper
    failures fell through to `BLOCKED: <raw error>` €” which itself contains "run as Administrator".
  - Fix per spec flow: NOT elevated โ’ `Requires Administrator`; elevated + `IsDefenderSelfDefenseItem(item)`
    (covers `security` category, `tamper_off`, `ValueName=="TamperProtection"`, `defender` category) โ’
    `BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.`
    €” no longer dependent on reading the TamperProtection value; else โ’ `BLOCKED: <raw>`.
  - Added `[DEBUG-TP] Elevated=<bool>, Item=<id>, Category=<cat>, ...` log on every classified failure
    (includes `TPactive=<bool>` and raw error for the self-defense branch).
- **Guardrails:** WU apply loop, render/lock logic, deferred queue untouched; writes still only on APPLY ALL.
- **Files:** `Views/BackgroundCfgTab.xaml.cs`, `version.json` (1.2.8 / build 15). Build:
  `dotnet build --no-incremental` โ’ 0 errors (4 pre-existing CS0414 warnings). Deployed to
  Portable/ + OUTPUT_READY/Portable/ (identical bytes, `fc /b` clean). Owner retest with the new
  DEBUG logs is the acceptance gate.

### [1.2.7] (BUG FIX €” wu_store OFF mapping consistency + truthful TP blocked message) - 2026-08-20 (BUILD OK)

- **Bug 1 €” wu_store OFF writes a value that verifies as ON:**
  - Symptoms (owner log): DeadEnd OFF wrote `AutoDownload=4`, then verification read `4`
    as ON โ’ `WU changes BLOCKED (1): wu_store: verification mismatch (actual=ON, desired=OFF)`;
    on next boot `[LOAD] WU wu_store: registry=4, IsOn=True`.
  - Root cause: `RegistryCatalog.wu_store` had `DefaultValue=4` while `OnValue=4`. The OFF
    write target (`GetValueToApply`โ’`DefaultValue`) was numerically the same as the ON sentinel,
    so an OFF write was permanently indistinguishable from ON.
  - Fix: `DefaultValue 4 โ’ 2` (matches `WuOffValues["wu_store"]=2` and the OFF macro column).
    OFF now writes `2` โ’ `ComputeIsOn(2)=false` (matches desired=false); ON keeps `OnValue=4` โ’
    `ComputeIsOn(4)=true`. On-load uses the same catalog so states agree after restart.
  - Added explicit per-item verify log after each WU write:
    `[VERIFY] <id>: desired=<true/false>, registry=<value>, actual=<true/false>`.
- **Bug 2 €” Tamper Protection blocked message still said "run as Administrator":**
  - Owner log: `BLOCKED: Disable Tamper Protection: BLOCKED: ERROR: Access denied €” run as Administrator.`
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

### [OR][observability] UX €” selectable PIPELINE LOG + visible build marker - 2026-08-20 (BUILD + PROOF OK)

- **UI €” selectable log:** replaced the non-selectable `TextBlock` in the PIPELINE LOG
  panel with a read-only `TextBox` (`IsReadOnly=True`, TerminalBg dark bg, green
  TerminalFg, Consolas, `TextWrapping=Wrap`, borderless). Dragging now selects text and
  Ctrl+C copies. Kept the existing `Log()` wiring (`LogText.Text +=` + `LogScroll.ScrollToBottom()`).
- **Build marker (window title):** `MainWindow` now reads `build_number` from
  `version.json` at startup โ’ title shows `1 More Click v5.7 (b13)`.
- **Build marker (log):** `BackgroundCfgTab` constructor logs `[BOOT] build <n> @ <build timestamp>`
  as the first pipeline line; helpers `ReadBuildNumber()` / `ReadBuildStamp()` resolve
  `version.json` next to the exe (BaseDirectory, with executed-assembly fallback).
- **Deploy fix:** `1MoreClick.App.csproj` โ’ `PostBuildCopyPortable` now ALSO copies
  `version.json` to Portable/ + OUTPUT_READY/Portable/ (was exe-only before, so the
  marker had nothing to read at runtime €” a deploy gap).
- **Files:** `MainWindow.xaml`, `MainWindow.xaml.cs`,
  `Views/BackgroundCfgTab.xaml`, `Views/BackgroundCfgTab.xaml.cs`,
  `1MoreClick.App.csproj`, `CHANGELOG.md`, `TODO.md`.
  - Build: `dotnet build --no-incremental src/1MoreClick.App/1MoreClick.App.csproj`
    โ’ 0 errors (4 pre-existing CS0414 warnings). Raw output shows both
    "Copied to Portable" + "Copied to OUTPUT_READY" (plus two version.json copy lines).
  - Proof: Portable/, OUTPUT_READY/Portable/, and src\...\net48\net48 exes all
    `08/20/2026 06:23 PM 233,984` €” identical to this build.
  - Runtime verify: static `ReadBuildNumber()=13`, `ReadBuildStamp()=2026-08-20 18:23:03`,
    `[BOOT] build 13 @ ...`. Compiled code-behind (`BackgroundCfgTab.g.cs`) confirmed
    `LogText` bound as `System.Windows.Controls.TextBox`. No version bump (accessory UX,
    no behavior change).

### [1.2.6] (BUG FIX €” APPLY ALL consumes extreme WU queue while locked) - 2026-08-19 (BUILD OK)

- **Bug:** with DeadEnd ON (board locked), APPLY ALL wrote only Explorer + Security €”
  zero Windows Update lines, and the WU `— PENDING` chips stayed after apply.
- **Root cause:** WU items are queued by `ComputeMacroStates()` via `item.IsPending` +
  `_macroDesired`, NOT via `_systemPendingStates`; the apply pipeline only consumed
  `_systemPendingStates` and the re-apply filter (`IsOn && IsCompatible`), so locked
  (IsEnabled=false) WU items €” and every OFF item in DeadEnd €” were never written.
- **Fix (`ApplyAll_Click`):**
  - Added a dedicated WU deferred-queue phase that iterates the 8 pending WU items
    directly (from `item.IsPending` + `_macroDesired`), writing each one exactly like
    normal items regardless of the board lock. Logs one line per WU item:
    `[APPLY] WU <id> -> ON|OFF`, plus `>> WU changes €” OK/BLOCKED` summary.
  - After each write the actual registry value is re-read (`RegistryHelper.ReadValue` +
    `ComputeIsOn`); the PENDING chip is cleared only where `desired == actual`. A blocked
    or verification-mismatch write keeps the PENDING chip so the user can retry after
    unlocking (extreme toggles stay ON after apply €” user turns them OFF to unlock).
  - WU ids excluded from the `_systemPendingStates` filter and the re-apply pass so the
    WU queue is consumed exactly once (no double-write in Paradise7 all-ON).
  - `RenderList()` runs even when the re-apply pass is empty so consumed PENDING chips
    are cleared on screen.
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Version bumped to v1.2.6 (build 13). Build: `dotnet build --no-incremental` โ’ 0 errors
    (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/
    (identical bytes €” `fc /b` no differences).
  - Runtime note: interactive DeadEnd/Paradise7 APPLY ALL round-trip requires an elevated
    Windows session; verified here at build + deploy level only.

### [1.2.5] (BUG FIX €” on-load WU reverse mapping: All-OFF no longer misread as All-ON) - 2026-08-19 (BUILD OK)

- **Bug:** user sets 8 WU toggles to OFF โ’ APPLY ALL โ’ close โ’ reopen: board showed
  Paradise7 (All-ON) locked instead of DeadEnd (All-OFF) locked.
  On-load `ReverseMapMacroState()` read 8 items via plain `bool` (`GetItemIsOn`),
  collapsing "not loaded / item missing" states to `false` before the extreme-mode
  decision €” so a state that was NOT fully loaded could not be distinguished from a
  genuine All-OFF, and an incomplete read could flip polarity.
- **Fix (`ReverseMapMacroState`):**
  - Added required debug log **before** the decision:
    `On-load WU states: wu_service=true/false/null, ..., wu_store=...` for all 8 items.
  - Evaluation now uses nullable states (`bool?`); `null` = item not found / uninitialized.
  - Strictly: ALL 8 `== true` (fully loaded) โ’ `_paradise7Extreme` ON;
    ALL 8 `== false` (fully loaded) โ’ `_deadEndExtreme` ON;
    any `null` / mixed โ’ BOTH extremes OFF, board unlocked.
  - Macro heads (os/driver/store) now derived from the same loaded states
    (null treated as OFF for macro purposes). `_macroDesired` seed unchanged.
  - Runs at the end of `LoadWuState()` €” after all 8 WU registry values are in memory.
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Version bumped to v1.2.5 (build 12). Build: `dotnet build --no-incremental` โ’ 0 errors
    (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/
    (both identical SHA256).
  - Runtime note: interactive round-trip (toggle off โ’ apply โ’ relaunch) requires an
    elevated Windows session; verified here at build + deploy level only.

### [1.2.4] (B-3 hotfix €” TP-aware write path + truthful error reporting) - 2026-08-18 (BUILD OK)

- **B-3 hotfix: Security-category writes always go through the ACL-bypass path:**
  - `ApplyToggle` now routes `item.Category == "security"` (sec_defender / sec_tamper /
    sec_smartscreen) through `WriteValueWithAclBypass` €” no plain `WriteValue` for any
    Defender key. Same coverage added in `SysDef_Click` and `OriDef_Click` restore loops.
  - App manifest already declares `requireAdministrator` (`app.manifest`, wired in csproj);
    portable layout unchanged.
- **Per-item failure handling + truthful classification:**
  - `ApplyToggle` returns `(ok, msg)`; per-item `try/catch` inside the apply loop, so a
    single failure CONTINUES the queue (pending + re-apply batches).
  - Old code showed the generic "Please run as Administrator" dialog on any access-denied /
    unauthorized error €” a FALSE diagnosis when the process is already elevated. Replaced
    with `ClassifyWriteFailure`:
    - Not elevated (runtime check) โ’ "Requires Administrator"
    - Elevated + Security key + Tamper Protection currently active
      (`Features\TamperProtection` == 5 or missing per `MissingMeansOn`) โ’
      "BLOCKED: Tamper Protection self-defense ACTIVE... disable TP via Windows Security UI
      or Safe Mode, then re-apply."
    - Otherwise โ’ "BLOCKED: <raw error>"
- **APPLY ALL summary:** after the pending batch and the re-apply batch, logs an
  `Apply summary €” OK (n): ...` and `BLOCKED (n): ...` line. Queue never aborts on a single
  failed item.
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/.
  - Smoke launch: headless session €” UAC auto-denied, interactive verification not available here.

### [1.2.3] (B-2d v2 hotfix €” extreme lock survives rendering) - 2026-08-18 (BUILD OK)

- **B-2d v2 hotfix: Paradise7 / DeadEnd lock no longer wiped by re-render:**
  - Lock (IsEnabled=false + Opacity=0.3) is now baked into the render path itself:
    `RenderWuUi()` headshot loop + `RenderSupercomboToggles()` €” every render pass
    re-applies the extreme lock, so `RefreshPanels()`/`Render*` can no longer strip it.
  - Extreme toggles (DeadEnd / Paradise7) are ALWAYS enabled + full opacity; the
    non-extreme macro heads (os/driver/store) and all 8 SUPERCOMBO item toggles lock
    when ANY extreme is active.
  - `UpdateHeadshotButtonStates()` now only sets `IsChecked` €” it no longer overrides
    `IsEnabled`/`Opacity`, keeping the render-path lock authoritative.
  - `ReverseMapMacroState()` sets `_deadEndExtreme`/`_paradise7Extreme` BEFORE the first
    render (all 8 OFF โ’ DeadEnd lock, all 8 ON โ’ Paradise7 lock) so on-load state renders
    locked from the very first pass.
  - `ApplyParadise7()` sets the extreme flag before `ComputeMacroStates()` so the extreme
    branch actually runs + re-renders through the lock-aware path.
  - Paradise7 label updated: "One-shot: OS+Driver+Store ON, DeadEnd OFF" โ’
    "Extreme: all 8 ON + lock board".
- Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `version.json`
  - Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/.
  - Smoke launch: headless session €” UAC auto-denied, process not verified interactive.

- **NEW `security` category in BackgroundCfgTab** (placed after โ๏ธ LAZARUS PIT Rescue):
  - 3 new `RegistryCatalog` entries (all HKLM, read via the B-2b OnValue/MissingMeansOn pattern):
    - `sec_defender` €” Windows Defender `...\Windows Defender\DisableAntiSpyware`, DWORD, OnValue=0 (enabled) / DefaultValue=1 (disabled), MissingMeansOn=true
    - `sec_tamper` €” Tamper Protection `...\Windows Defender\Features\TamperProtection`, DWORD, OnValue=5 (enabled) / DefaultValue=0 (disabled), MissingMeansOn=true, **RequiresAclBypass=true**
    - `sec_smartscreen` €” SmartScreen `...\CurrentVersion\Explorer\SmartScreenEnabled`, **STRING**, OnValue="Warn" / DefaultValue="Off", MissingMeansOn=true
  - All three flow through the existing **deferred queue** (toggle = queue only, commit on APPLY ALL) €” no registry write on click.
  - Missing registry = feature ON (enabled) via MissingMeansOn=true.
- **`RequiresAclBypass` flag** added to `RegistryEntry` + `CfgItemVm` (mapped in `All()`):
  - `ApplyToggle` now routes flagged items through `RegistryHelper.WriteValueWithAclBypass`
    (enable SeTakeOwnershipPrivilege โ’ take ownership โ’ grant Admins FullControl โ’ retry) for the
    Windows-locked `sec_tamper` key.
  - Existing branches preserved (WU-services bypass + generic `WriteValue`), so prior behavior unchanged.
- **UI:** new `๐” Security` category RadioButton added after `โ๏ธ LAZARUS PIT Rescue` in
  `BackgroundCfgTab.xaml` + `CatLabels` entry ("Security").
- **No dependency code** between sec_defender / sec_tamper (user responsibility to toggle Tamper OFF first).
- Files: `Models/RegistryCatalog.cs`, `Models/CfgItemVm.cs`, `Views/BackgroundCfgTab.xaml.cs`, `Views/BackgroundCfgTab.xaml`
  - Build: 0 errors (4 pre-existing CS0414 warnings). Deployed to Portable/ + OUTPUT_READY/Portable/. Smoke launch OK.



- **LAZARUS PIT Rescue button** (โจ LAZARUS PIT Rescue category, BackgroundCfgTab):
  - Adds missing `LazarusPitRescueAction` handler €” Warning dialog confirm before running.
  - Runs 4 independent deep-rescue steps (never aborts on partial failure):
    1. **WMI Repair** €” `winmgmt /salvagerepository`, falls back to `/resetrepository` on non-zero exit.
    2. **ACL Reset** €” `icacls /reset /t /c /q` on `C:\Windows\SoftwareDistribution` + `C:\Windows\System32\catroot2`.
    3. **Cache Purge** €” stops `wuauserv`/`UsoSvc`/`cryptSvc`, renames SoftwareDistribution + catroot2 to `.bak`, then restarts services only where the `wu_service` / `wu_uso` toggles are ON.
    4. **Store Re-register** €” PowerShell `Get-AppxPackage -AllUsers *WindowsStore*` โ’ `Add-AppxPackage -DisableDevelopmentMode -Register ...AppXManifest.xml`.
  - All helpers async (`Task.Run` wrapping sync `ProcessHelper`), catch exceptions, return `(ok, error)` €” never throw.
  - Each step logged via existing `Log()` with `[LAZARUS]` tags + final PASS/FAIL summary.
  - โ“ Fixed pre-existing XAML bug: duplicate `CatDefender` RadioButton (removed €” caused CS0102).
  - Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `src/1MoreClick.App/Views/BackgroundCfgTab.xaml`
  - Build: debug OK €” 0 error (4 pre-existing CS0414 warnings). Copied to Portable/ + OUTPUT_READY/Portable/.



### [1.2.0] (SET B-2d €” WU HEADSHOT presets + SUPERCOMBO manual UI) - 2026-08-16 (BUILD OK)

- **HEADSHOT presets (4 macro toggle buttons) added to Windows Update category:**
  - ’€ **DeadEnd** €” Master override: forces all 8 WU items to OFF state values
  - – **OS Update** €” Sets engine ON + OS update items ON (wu_os=0, wu_latest=1, wu_msprod=1)
  - – **Driver Update** €” Sets engine ON + wu_driver=0 (include drivers)
  - ๐’ **Microsoft Store** €” Sets wu_store=4 (AutoDownload for Store)
  - โจ **Paradise7 one-shot** €” Sets OS=1, Driver=1, Store=1, DeadEnd=0 simultaneously
- **Macro mapping (pure function `ComputeMacroStates`):**
  - `engine = (OS || Driver) && !DeadEnd` €” shared engine gate for wu_service/uso/medic
  - DeadEnd ON forces ALL 8 items to OFF values (overrides all other macros)
  - Store + Paradise7 use direct value writes (no registry keys involved)
  - Engine items (wu_service, wu_uso, wu_medic) use OFF=4 (Disabled), ON=3/2/2
- **SUPERCOMBO manual UI:** Reuses existing toggle-row rendering for all 8 WU items
  with `— PENDING` markers €” each toggle queues to deferred queue independently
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

### [1.2.0] (SET B-2c €” WU SERVICES + ACL BYPASS) - 2026-08-16 (BUILD OK €” RUNTIME VERIFY PENDING on Win11)

- **3 Windows Update service toggles added (category "wu"):**
  - `wu_service` €” wuauserv `SYSTEM\CurrentControlSet\Services\wuauserv\Start`, ON=3 (Manual) / OFF=4 (Disabled).
  - `wu_medic` €” WaaSMedicSvc `...\WaaSMedicSvc\Start`, ON=3 / OFF=4.
  - `wu_uso` €” UsoSvc `...\UsoSvc\Start`, ON=2 (Auto) / OFF=4.
  - `ValueName="Start"`, `ValueType="DWORD"`, **`MissingMeansOn=true`** for all three (factory = ON).
- **ROBUST ACL BYPASS (`RegistryHelper.WriteValueWithAclBypass`):** on `UnauthorizedAccessException`
  (WaaSMedicSvc/UsoSvc on Win11) it enables `SeTakeOwnershipPrivilege` via P/Invoke
  (`OpenProcessToken` โ’ `LookupPrivilegeValue` โ’ `AdjustTokenPrivileges`), takes ownership of the
  key (owner = current user), grants **Administrators FullControl** ACE, then retries the write.
  Failure is logged (`[APPLY] ... ACL bypass failed, skipped`) and never crashes the pipeline.
- **Deferred queue:** service writes flow through the existing global queue €” toggle click =
  queue only, registry write happens only on APPLY ALL.
- **No live start/stop:** only the `Start` DWORD is written; log
  `[APPLY] Service <name> set to <value>. Reboot required for effect.`
- **SysDef / OriDef / Import / Export coverage:** SysDef = snapshot values,
  OriDef = factory Start (3/3/2, `item.OnValue`), Import/Export include the 3 new ids.
- **Files:** `RegistryCatalog.cs`, `Core/RegistryHelper.cs`, `Views/BackgroundCfgTab.xaml.cs`,
  `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`.
- Build: **0 warnings / 0 errors** (release net48 + Core). Deployed to Portable/ + OUTPUT_READY/Portable/.
  Stale `Portable/snapshot.json` removed for fresh first-run capture.
- โ ๏ธ **Runtime VERIFY PENDING:** the ACL-bypass write path must be tested on a live Win11 machine
  (elevated). version.json build_number is intentionally NOT bumped until that passes (rule 04/05).

### [1.2.0] (Build 7) - 2026-08-16 (SET B-2b €” WINDOWS UPDATE RENAME + PATH + COMPUTE LOGIC FIX)

- **RENAME + PATH FIX (3 WU items):**
  - `wu_latest`: path changed `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` โ’ `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, `OnValue=1`, `MissingMeansOn=false`.
  - `wu_driver_off` โ’ `wu_driver`: path unchanged `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate`, `OnValue=0`, `MissingMeansOn=true` (missing = ON).
  - `wu_msprod_off` โ’ `wu_msprod`: path changed `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` โ’ `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`, `OnValue=1`, `MissingMeansOn=false`.
  - Swapped CfgValue/DefaultValue for the 3 items so ApplyToggle (ONโ’OnValue) and ComputeIsOn (IsOn โ” currentValue==OnValue) stay consistent.
- **COMPUTE LOGIC FIX (`ComputeIsOn`):**
  - `if (currentValue == null) return item.MissingMeansOn;` + compare against `OnValue` (fallback CfgValue).
  - `GetValueToApply`: ON โ’ `OnValue` (fallback CfgValue); OFF โ’ `DefaultValue`.
- **Model additions:** `CfgItemVm` €” added `OnValue` / `MissingMeansOn` properties + mapped from `RegistryEntry` in `All()`.
- **Backward-compat:** all other `RegistryEntry` items got explicit `OnValue`/`MissingMeansOn` (OnValue=CfgValue, MissingMeansOn=false) so generic read stays equivalent.
- **Snapshot compat:** added `NormalizeWuSnapshotKeys` (old `wu_never`/`wu_store_off`/`wu_driver_off`/`wu_msprod_off` โ’ new keys) for System Default restore of legacy snapshots.
- **snapshot.json:** updated both `Portable/` and `OUTPUT_READY/Portable/` to new WU keys (`wu_os`, `wu_store`, `wu_latest`, `wu_driver`, `wu_msprod`) with current register values.
- **Files:** `RegistryCatalog.cs`, `CfgItemVm.cs`, `BackgroundCfgTab.xaml.cs`, `Portable/snapshot.json`, `OUTPUT_READY/Portable/snapshot.json`, `version.json`.
- Build: 0 warnings, 0 errors (release net48 + Core). Deployed to Portable/ and OUTPUT_READY/Portable/. App launched for smoke test (admin UAC expected).

### [1.2.0] (Build 6) - 2026-08-16 (SET B-1.5 €” BULK BUTTONS, SNAPSHOT SEMANTICS, APPLY-ALL COVERAGE, IMPORT/EXPORT FULL COVERAGE)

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
  - Missing snapshot key โ’ skip + log "[SYSDEF] skip {id}: not in snapshot".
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
  - Removed `.Where(i => !i.IsCmdType)` €” now exports ALL managed items.
  - Added appVersion + timestamp to exported JSON payload.
  - Renamed export file to "1MoreClick_Profile.json".
- Build: 0 warnings, 0 errors. Deployed to Portable/ and OUTPUT_READY/Portable/.

### [Unreleased] €” 2026-08-12 (SET B-1 €” File Explorer Category Execute + Read Logic)

- IMPLEMENT correct EXECUTE + READ logic for every File Explorer item in BackgroundCfgTab
  (category "explorer" €” ids from RegistryCatalog: `show_hidden`, `show_ext`, `show_sysfiles`; no extra ids).
  - READ (on load): dedicated `LoadExplorerState` reads each DWORD and maps IsOn against the applied
    value (CfgValue); missing value = Windows default (Hidden=2, HideFileExt=1, ShowSuperHidden=0) โ’ OFF.
    Fixes the generic `ComputeIsOn` which previously inverted the read for these rows (compared against DefaultValue).
  - EXECUTE (deferred €” toggle click stays queue-only): `ApplyExplorerToggle` writes ONโ’CfgValue /
    OFFโ’DefaultValue (Hidden=1/2, HideFileExt=0/1, ShowSuperHidden=1/0), verifies the write, updates
    snapshot, and logs `[APPLY] explorer {id}: {ValueName}={value}`. Routed from `ApplyToggle` for all
    explorer rows (pending path + re-apply path).
  - EXPLORER REFRESH: after any explorer item commits, `RefreshExplorer` broadcasts WM_SETTINGCHANGE via
    SendMessageTimeout(HWND_BROADCAST, SMTO_ABORTIFHUNG, 5000ms); falls back to restarting explorer.exe
    (`taskkill /f /im explorer.exe` โ’ start explorer.exe) if the broadcast fails. Refresh path is logged.
  - Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`
  - Build: debug OK, 0 warning / 0 error; backend test (registry flip ON/OFF + READ mapping +
    WM_SETTINGCHANGE broadcast) ALL PASS; smoke test (app launches, new load path OK) PASS.
    Copied to Portable/ and OUTPUT_READY/Portable/.

### [Unreleased] €” 2026-08-12 (System Settings Execution Logic €” Post-Queue)

- IMPLEMENT real system-level actions for all System Settings toggles, committed ONLY via
  "APPLY ALL" (Deferred Queue intact €” toggle click stays queue-only, nothing runs on click).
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
  - Sleep Mode (merged `monitor_timeoff`+`sleep_timeoff`): `powercfg -change` €” OFF "Never"
    sets AC+DC monitor & standby to 0; ON restores from snapshot (captured at load via
    `powercfg /getacvalueindex`) or safe defaults (10 min monitor / 30 min sleep).
  - `autoplay_off` (AutoPlay): `DisableAutoplay` DWORD (0=ON/Enabled, 1=OFF/Disabled) +
    optional policy `NoDriveTypeAutoRun=255` on OFF / value deleted on ON.
  - Added `ProcessHelper.RunPowerShell` (inherits the app's elevated token €” no extra UAC prompt).
  - Clear `[APPLY]` logging for every executed command (`[APPLY] SystemRestore: ...`,
    `[APPLY] SleepMode: Set to Never`, etc.).
  - Files: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`, `src/1MoreClick.App/Core/ProcessHelper.cs`
  - Build: debug OK, 0 warning / 0 error; copied to Portable/ and OUTPUT_READY/Portable/.

### [Unreleased] €” 2026-08-12 (Fix: UAC / Security & Maintenance PENDING marker)

- FIX BackgroundCfgTab: `uac_off` (UAC) เนเธฅเธฐ `actctr_off` (Security & Maintenance Notification)
  เนเธกเนเน”– "— PENDING" •” toggle (•–)
  - €•: `ItemToggle_Click` เธกเธต early-return เธชเธณเธซเธฃเธฑเธ 2 เธฃเธฒเธขเธ—•เธเน field €
    (`_hasUacPending`/`_actctrPendingState`) เนเธฅเนเธง return €” เนเธฒเธก `IsPending`/`PendingState`,
    queue, log •, เนเธฅเธฐ `RenderList()` โ’ เธเธถเธเนเธกเนเธกเธต marker
  - เนเธเน: € early-return เธญเธญเธ เนเธซเน uac/actctr เนเธซเธฅเธเนเธฒเธ deferred path €”–
    (set `IsPending`/`PendingState`, € `_systemPendingStates`, log `>> {Label} queued...`,
    € `RenderList()`) เธ• field €เธงเนเนเธซเน `ApplyAll_Click` —
    `ApplyUacToggle`/`ApplyActctrToggle` เน”€€”
  - `ApplyAll_Click`: เธเธฃเธญเธ uac/actctr เธญเธญเธเธเธฒเธ generic `ApplyToggle` loop
    (€เธกเนเนเธซเน apply เธเนเธ €เธเนเธฒเธ method €เธฅเนเธง) เนเธฅเธฐ clear `IsPending` เธเธญเธ 2 –
    เธเนเธฒเธเธเธฅเนเธญเธเธฅเนเธฒเธ pending €” (• `_hasSystemPending` –•€ toggle)
  - XAML — PENDING binding เนเธเน DataTemplate เธฃเน—–เธง •เธเน
  - เนเธเธฅเนเนเธเนเนเธ: `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs`
  - Build + copy เนเธ Portable/ เนเธฅเธฐ OUTPUT_READY/Portable/ เนเธฅเนเธง

### [Unreleased] €” 2026-08-12 (Global Deferred Queue)

- GLOBAL ARCHITECTURE: เธเธฑเธเธเธฑเธ Pending/Deferred Queue เธชเธณเธซเธฃเธฑเธ **— category** เนเธ BackgroundCfgTab
  - `ItemToggle_Click`: — toggle — category (explorer / system / wu / defender)
    € pending state เนเธเธซเธเนเธงเธขเธเธงเธฒเธกเธเธณ + เนเธชเธ”เธ "— PENDING" marker €—เธ
  - **เนเธกเนเธกเธต** € registry / เธฃเธฑเธเธเธณเธชเธฑเนเธ (powercfg/bcdedit) •” toggle •
    (เธเนเธญเธเธซเธเนเธฒเธเธตเน explorer/wu/defender €—— €” •€€ system)
  - "APPLY ALL": iterate เธเธดเธงเธฃเธงเธก pending (OFF เธเนเธญเธ เนเธฅเนเธง ON) เนเธฅเนเธง commit เธเนเธฒเธ
    per-item ApplyToggle routines €”; เธฅเนเธฒเธ marker เธซเธฅเธฑเธ apply
  - Merged rows (System Startup Delay / Sleep Mode) เธขเธฑเธ fan-out — 2 children
  - Code guardrail: write/command —”เธเนเธฒเธ Apply pipeline เธเธฅเธฒเธ
    (ApplyToggle / ApplyUacToggle / ApplyActctrToggle / ApplySecurityMaintenanceToggle)
    €” เธธเนเธก SysDef/OriDef/Import —•เธ bulk restore •€” (เนเธกเนเนเธเน toggle)
  - เนเธเธฅเนเนเธเนเนเธ: BackgroundCfgTab.xaml.cs + rebuild Portable/OUTPUT_READY exe

### [Unreleased] €” 2026-08-12

- SET A €” UI RESTRUCTURE: BackgroundCfgTab System Settings เธ— UI เนเธฅเธฐ UX
  - €เธเนเธฒเธขเธเธณเธเธฑเธ 3 เธฃเธฒเธขเธเธฒเธฃเนเธ RegistryCatalog.cs:
    - `sys_protect`: "System Restore Protection Setting" โ’ "System Restore Protection"
    - `best_appear`: "Performance" โ’ "Adjust for Appearance"
    - `no_autoreboot`: "Startup/Restart" โ’ "Reboot on Failure"
  - €เธฒเธฃเธเธณเธชเธฑเนเธเนเธซเธกเน 3 เธฃเธฒเธขเธเธฒเธฃเนเธเธซเธกเธงเธ” System Settings (IsCmdType=true):
    - `bcd_timeout` €” `bcdedit /timeout 0` / `bcdedit /timeout 30`
    - `monitor_timeoff` €” `powercfg /change monitor-timeout-ac 0` / `10`
    - `sleep_timeoff` €” `powercfg /change sleep-timeout-ac 0` / `10`
  - เธฃเธงเธกเธฃเธฒเธขเธเธฒเธฃเธชเธญเธ€–€” (Merged Row):
    - "System Startup Delay": `no_logevent` + `bcd_timeout`
    - "Sleep Mode": `monitor_timeoff` + `sleep_timeoff`
  - เธเธฃเธฑเธเธเธฃเธธเธเธเนเธฒเธขเธเธณเธเธฑเธ `no_logevent`: "Startup & Recovery Setting" โ’ "Startup & Recovery Setting - Time to display recovery options"
  - €เธ Pending/Delayed Enforcement — toggle เนเธเธเธฅเธธเนเธก System Settings
    - toggle —— โ’ €เธเธดเธง (€ registry)
    - เธเธ” "APPLY ALL" โ’ €— toggle —เธเธเธดเธง (OFF เธเนเธญเธ เนเธฅเนเธง ON)
  - เธเธฃเธฑเธเธเธฃเธธเธ ItemToggle_Click: fan-out merged row เนเธเธขเธฑเธ children, defer system items, € uac/actctr เธเน€”
  - เธเธฃเธฑเธเธเธฃเธธเธ SysDef_Click / OriDef_Click: เธเนเธฒเธก cmd-type items, เธฅเนเธฒเธ pending เธเนเธญเธ restore
  - €”• XAML: € MergeDescription panel + "— PENDING" marker เนเธ DataTemplate
  - € `Microsoft.NETFramework.ReferenceAssemblies` (PrivateAssets=all) เนเธ csproj — App เธเธฑเธ Core
    - €เธซเน build net48 เนเธ”เน€—เธกเธต Visual Studio / .NET Framework targeting pack
  - เนเธเธฅเนเนเธเนเนเธ: RegistryCatalog.cs, CfgItemVm.cs, BackgroundCfgTab.xaml, BackgroundCfgTab.xaml.cs, 1MoreClick.App.csproj, OneMoreClick.Core.csproj

### [Unreleased] €” 2026-08-10

- BackgroundCfgTab: €”€ **Security & Maintenance Notification (`actctr_off`)** เนเธซเนเธญเธขเธนเน”— 2 เธฃเธญเธเธฅเนเธฒเธชเธธเธ”เธเธฒเธ UAC เนเธเธเธฅเธธเนเธก System Settings
  - —: €เธเธเนเธญเธ `System Restore Protection Setting` €€” Tab BackgroundCfgTab โ’ Category System
  - เนเธเธฅเนเนเธเนเนเธ: `src/1MoreClick.App/Models/RegistryCatalog.cs`
  - €•: เธฃเธฑเธเธเธฃเธธเธ”€•เธเธณเธเธญเนเธซเธกเน

### [1.1.0] (Build 5) - 2026-08-10

###  €เธซเธกเน (New Features)

- €เธฒเธฃเธเธงเธเธเธธเธก 11 เธเนเธญเธ "Security & Maintenance" เธเนเธฒเธ Registry ”•
  - เธขเธทเธเธขเธฑเธ path เธเธฃเธดเธเธ”เนเธงเธข Process Monitor
  - เธฃเธนเธเนเธเธ: `HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{GUID}.check.NNN\CheckSetting`
  - —” round-trip เธเนเธฒเธ Control Panel

### ๏ฟฝ๐ ๏ธ €เน—€— (Technical Changes)

- `RegistryHelper.cs`: € `RegistryValueKind.Binary` + helper `HexStringToByteArray`
- `BackgroundCfgTab.xaml.cs`: € `ApplySecurityMaintenanceToggle()` € 11 keys เธเธฃเนเธญเธก blob 262B • checkbox
- `CfgItemVm.cs`: € items เนเธซเธกเน 11 เธฃเธฒเธขเธเธฒเธฃ (`sec_internet`, `sec_firewall`, `sec_uac`, `sec_virus`, `maint_backup`, `maint_auto`, `maint_drive`, `maint_trouble`, `maint_filehistory`, `maint_storage`, `maint_workfolders`)
- Build System: `version.json` โ’ v1.1.0 (Build 4) + Force Clean + Release build €

## v1.8 €” 2026-08-08

- Fix UAC toggle: toggle now waits for APPLY before changing registry (System Settings)

## v1.7 €” 2026-08-03

- Fix UAC toggle (System Settings)

## v1.6 €” 2026-08-01

- Fix BackgroundCfgTab System Settings
- Build: 1MoreClick_v1.6_Portable Debug UAC.zip

## v1.5 €” 2026-08-01

- Build: 1MoreClick_v1.5_Portable Debug UAC.zip

## v1.4 €” 2026-08-01

- Build: 1MoreClick_v1.4_Portable Debug UAC.zip

## v1.3 €” 2026-08-01

- Add Firewall toggle
- Build: 1MoreClick_v1.3_Portable Debug UAC, Firewall.zip

## v0.5 €” 2026-07

- Move to Git, separate OneMoreClick.Core, recover source code

### [UNRELEASED] — L-plan closure (integrate/auto-pilot)

Branch: integrate/auto-pilot; HEAD da05ff64712158f1d43c5cb55432b52025ae7b71. Docs-only sync of L-plan commits — no source code changed in this round.

**L1** `e3009b1a681cf9555d1abdf7c4c2ea3a68c7f471` feat(lib): L1 t2map into source tree, schema v6, rules-as-data, risk-tier enforcement — code on disk, gates/commit deferred to the L-plan session — 15 files, 69607 insertions(+), 38366 deletions(-): `Data/LocalLearned.json` schema v6, `Data/SwitchRules.json`, four `Data/t2_map/*.csv`, `Views/ForegroundTab.xaml.cs`, `OneMoreClick.Core/InstallerDiscovery.cs`, `Services/SwitchLibrary/{AppxBlockMapVerifier,SwitchResolver,SwitchRules,SwitchRulesLoader}.cs`, `tests/unit/SwitchResolverTests.cs`.
Follow-up `086bb9b8592df92c9bdc16a015ad23e8b2fa9042` fix(lib): remove stale SwitchResolver.cs and test output from L1 commit — `src/OneMoreClick.Core/SwitchResolver.cs` removed, 169 deletions. Note: `tests/unit/SwitchResolverTests.csv` never existed in the repo, so nothing was removed for it.

**L2** `5d161526a338858e1edfe0d1780437e101798bcc` feat(lib): L2 hash-keyed learn loop, runtime family detector, atomic write-back — 11 files, 1438 insertions(+), 1 deletion(-): `Services/SwitchLibrary/SwitchHashCache.cs`, `Services/SwitchLibrary/PureBinaryFamilyDetector.cs`, `SwitchResolver.ResolveWithHashAsync` 6-step lookup (hash > curated > learned-name > runtime-detect > rules > write-back Verified=false), atomic `.tmp` write-back, `LocalLearnedEntry.Hash`. Tests: SwitchHashCacheTests, PureBinaryFamilyDetectorTests, LearnedDbWriterTests, D2LookupOrderTests.

**L2 cleanup** `a3a3ba3143289c8ce88169ec6dcd702dd19bf14c` fix(lib): resolve L2 duplicate LocalLearned.json and remove dead InstallerFamilyDetector — 4 files, 13 insertions(+), 1840 deletions(-): authoritative DB is `src/1MoreClick.App/Data/LocalLearned.json`; `ScanFolder_Click` in `ForegroundTab.xaml.cs` now loads all 3 DBs from `Data\`; `src/OneMoreClick.Core/KnowledgeBase/` deleted (3 files: ChocolateySwitchDB.json, LocalLearned.json, SilentSwitchDB.json).
**CORRECTION:** the commit subject says "remove dead InstallerFamilyDetector" but `InstallerFamilyDetector.cs` was RETAINED because it is called at `InstallerDiscovery.cs:318` during folder scan. Subject is inaccurate; history is append-only so it cannot be amended.

**L3** `7d388c3eb9999ec9fc74549ad034284af0a908c6` feat(lib): L3 db management (create/clear/import/export) + 4-button UI — 5 files, 899 insertions(+): `Services/SwitchLibrary/SwitchDbManager.cs` (Create/Clear/Import/Export, JSON+CSV, atomic `.tmp` write-back), `DbToolsPanel` with exactly 4 buttons (Import / Export / Clear / Rebuild Hash Cache), `SwitchDbManagerTests` + `SwitchDbManagerTests.csproj`.
**PROCESS NOTE:** this commit was created while `SwitchResolverTests` and `D2LookupOrderTests` were failing. Gates must be green BEFORE commit; remediated forward by L3-fix.

**L3-fix** `da05ff64712158f1d43c5cb55432b52025ae7b71` fix(lib): resolve test assembly load mismatch; restore all 6 net48 suites green — 3 files, 3 insertions(+): `using OneMoreClick.Core;` added to `tests/unit/SwitchResolverTests.cs`, `tests/unit/D2LookupOrderTests.cs`, `tests/unit/LearnedDbWriterTests.cs` (all three declare no enclosing namespace, so unqualified `SilentSwitchDB`/`LocalLearnedDB`/`LocalLearnedEntry` from `OneMoreClick.Core` could not resolve without it).
Root cause: missing `using` → compile failure (CS0246) → EXEs never rebuilt → stale `tests\unit\bin\Release\net48\OneMoreClick.Core.dll` overwritten by a different build → runtime `TypeLoadException`.
**INVALID PRIOR GATE:** the L2 report claimed `SwitchResolverTests` = 40 tests at `5d16152`; after a true rebuild the suite reports 42. The L2 gate ran a stale EXE and is therefore not valid evidence.

**Hash provenance (corrected):** the hashes `449F89A3…` / `E5CB1B10…` were real measured values pasted by the L3-fix report — NOT placeholders. A rebuild regenerates the assembly, so SHA256 changes even when byte length is unchanged and no source changed. Three distinct build events:
- **Set A — binaries the six suites ran against at `da05ff6`:** `1MoreClick.exe` 449F89A39C5D89AFBF5EF561775468346239A6173AF8E8A682CCE3A59AF7C9C7 (3,028,992 B); `OneMoreClick.Core.dll` E5CB1B10E5B0DB1449E05724DF8B30BD00666C438A202CC986A16DCB7FB34F97 (131,584 B).
- **Set B — produced by the Gap C `--no-incremental` rebuild during the docs round (`f65b3e2`):** `1MoreClick.exe` E93D2208DCE13972C86128D0B2F139ACA3DC6C64120ED343BC1C9114E9EC9476; `OneMoreClick.Core.dll` 66BD4350C57DC29AC365AA81944D4A2CC4546D41F1F1E678E41171B77F19C974. These were NOT the binaries the suites ran against; do not pair Set B with "final verified state at `da05ff6`".
- **Set C — PINNED release candidate from this round:** `1MoreClick.exe` 20FE76A35A9342AC33891CFE2EC71D6F1594300C39AC28A7B960AE5EB047DE73 (3,029,504 B); `OneMoreClick.Core.dll` D89068414355E1C7930903C6FA17B26F301E1FA5FB1BF901F3904166E6CD413B (131,584 B). All six suites were run against exactly this build, and `OneMoreClick.Core.dll` is byte-identical across all five locations (`tests\unit\bin\Release\net48\`, Core `bin\Release`, App `bin\Release`, `Portable\`, `OUTPUT_READY\Portable\`). Any later rebuild invalidates Set C — R12 must re-pin after the final build.

**Stale-EXE gate (expanded):** the L2 report's existing-suite counts came from stale EXEs. Measured after a true rebuild:
| Suite | L2 report at 5d16152 | Measured after true rebuild |
| SwitchResolverTests | 40 | 42 |
| ColumnLayoutTests | 64 | 87 |
| InstallerSafetyTests | 40 | 59 |
| LayoutStoreTests | 63 | 63 (matched) |
3 of the 4 existing-suite counts in the L2 report came from stale EXEs, so the L2 gate result is not valid evidence; the first valid full-suite evidence is the L3-fix rebuild, now superseded by Set C in this round.

**True warning state:** Release `--no-incremental` build = 7 Warning(s) / 0 Error(s) across the 8 Step-3b builds: 6 lines from the App build (3 unique warnings — CS0618 `FormattedText` ctor `ForegroundTab.xaml.cs:2422`; CS0414 `_isCustom` `BackgroundCfgTab.xaml.cs:95`; CS0414 `_hasAppliedHEADSHOT` `BackgroundCfgTab.Apply.Wu.cs:109` — each reported twice, main csproj + WPF temp proj) plus 1 CS0219 `DefaultMinLast` in `ColumnLayoutTests.cs:24`. The earlier `0 Warning(s)` was an incremental no-op build (warnings not re-emitted), not a real warning fix; warnings were NOT fixed.

**Known risk:** all test projects share `tests\unit\bin\Release\net48\`; building one project can overwrite `OneMoreClick.Core.dll` used by the others — always build all six and verify identical `OneMoreClick.Core.dll` SHA256 before running EXEs.

**Deferred:** L4 (verification-run mode) and L5 (UIAuto pwsh) not started; R11 owner smoke + R12 release not run (owner unavailable).
**Gate script:** `scripts/run-test-gates.ps1` (commit `9676eac43892d0f3432fca863d95c682bb712735`) enforces V2 Core.dll hash agreement across the five locations, V3 stale-EXE guard (every test EXE newer than the relevant .cs sources under tests\unit\ and src\OneMoreClick.Core\, excluding \obj\ and \bin\), and V4 running all six net48 suites directly, failing closed on any non-zero exit. It deliberately does NOT build — builds remain an explicit prior step.


**Process lessons learned (this round):**
- Never trust a test EXE whose timestamp is older than the current `OneMoreClick.Core.dll`; incremental builds can skip re-emitting warnings and can leave stale DLLs in the shared output folder.
- Record numeric evidence (test totals, warning counts, file hashes) at gate time — "ALL PASS" without totals is not valid evidence.
- `git show --stat` needs `--no-pager` / output redirect in this terminal (large commits page by default).

### L8-rules-repair (this round): repair unterminated string in SwitchRules.json; add loader regression test — 211e1d1d440aafca15ad43b981a8d29a8092417d
- Defect: src/1MoreClick.App/Data/SwitchRules.json line 34 `MsiEvidenceSwitch` JSON string was unterminated — missing closing `"` after `/qn\`. Newtonsoft.Json could not parse the document, so SwitchRulesLoader.Load returned an empty SwitchRules (parse exceptions are caught and never thrown). At runtime TierRules, FamilySwitches, InstallShieldPolicy and SfxRepackAppKeys were all empty → fail-closed, every bucket blocked, installer execution non-functional.
- Fix: added exactly one closing `"` character to line 34 (right after `/qn\`, before the trailing `,`). Minimal diff: one line, one character added. No key reorder, no reformat, no value change, no whitespace/indentation change. SwitchRules.json hash 6A018E5991B4B0207F461C65B2C78B659F3A84913EFBF5C7059432EF7727D9AB (1,001 B) -> 490952496ECB769CCDACBD189D5AF51A0BD78765218AB4A66294FD14957EE066 (1,002 B); no locked value changed.
- Regression test: added a disk-load block to tests/unit/SwitchResolverTests.cs that reads the ACTUAL Data\SwitchRules.json from disk, calls SwitchRulesLoader.Load, and asserts rules not null; TierRules exactly 8 keys (DANGER, RISK-TOOL, REVIEW, SKIP-SUSPECT, SFX-EXTRACT, APP, COMPONENT, OTHER); FamilySwitches exactly 15 keys (nsis, inno, msi, msp, msu, wix, setupfactory, advinstaller, squirrel, installshield, msix, msixbundle, appx, 7zsfx, winrarsfx); FamilySwitches["msi"] == /qn /norestart; FamilySwitches["installshield"] == null; InstallShieldPolicy not null with SelfRegSwitch=/s, MsiEvidenceSwitch=/s /v"/qn", UnknownSwitch=null; SfxRepackAppKeys empty. SwitchResolverTests 198 -> 209 checks.
- Build + gates: Release rebuild (Core -> App -> six test suites, sequential, one project per command). TEST GATES: PASSED. SwitchResolverTests PASS=209 FAIL=0; ColumnLayoutTests 87; InstallerSafetyTests 59; LayoutStoreTests 63; D2LearnLoopTests 40; SwitchDbManagerTests 43. Encoding gate: 94 clean under src/, 9 clean under tests/unit. Deploy parity: 13 x 2 = 26 checks PASSED.
- Set I pinned (see TODO.md). Set H INVALID; R11 must run on Set I; any later rebuild requires re-pinning. Application is now FUNCTIONAL for installer execution (tier gate, family switches, InstallShield policy all load correctly). NO installer executed; LocalLearned.json bytes unchanged; L4/L5 untouched; R11/R12 not run.


### L6 `10021a9557793251373a17c28aed1cd0301b36f1` feat(ui): move db management buttons to new extras tab; restore 4-button auto_pilot toolbar — 6 files, +182/−111
- New tab `extras` (`Views/ExtrasTab.xaml` + `.cs`, class `ExtrasTab`, AutomationId `TabExt`) positioned immediately AFTER the `auto_pilot` tab (tab #6). Contains a header TextBlock (`extras`), the four moved DB buttons (`DbImportBtn`/`DbExportBtn`/`DbClearBtn`/`DbRebuildHashBtn`, x:Name kept, Style `NeoBtn`, Padding `12,6`, FontSize `11`), labels retitled to owner wording `Import DB` / `Export DB` / `Clear` / `Rebuild Hash`, and one static description TextBlock per button. No other interactive controls; no new log panel.
- Handlers moved verbatim (`DbImport_Click`, `DbExport_Click`, `DbClear_Click`, `DbRebuildHash_Click`) — same dialogs, same `SwitchDbManager` calls, same `SwitchHashCache.Clear()`, same popups. Behaviour unchanged.
- Log-sink decision: branch (2) — `ForegroundTab.Log(string)` writes to `LogText`, a ForegroundTab-owned UI element (foreground log panel), NOT a static/shared logger; the `Log(...)` calls were REMOVED from the moved handlers and outcomes are reported via `ModernPopup.Info/.Error/.Confirm` only. No new log UI element; no cross-tab reference to ForegroundTab internals.
- `MainWindow.xaml`: new `TabExt` RadioButton after `TabFg` (Header `extras`, Tag `5`, `AutomationProperties.AutomationId="TabExt"`). `MainWindow.xaml.cs`: `_tabExt` field + `ShowTab` case `5` + `TabExt.IsChecked = idx == 5` sync. `ForegroundTab.xaml`: `DbToolsPanel` removed. `ForegroundTab.xaml.cs`: four handlers + `DataDbPath` removed. `csproj` untouched (SDK default item inclusion covers the new files).
- Auto_Pilot toolbar restored to exactly its original four buttons: `create_plist`, `export_plist`, `import_plist`, `Scan Folder`.
- Set J pinned: exe `E13CBC39FA8D5E9E6D861ECE3EF4FB974CCBE8F4C3F276BFB59663EFE19D0A723` (3,033,088 B) at `Portable/`, `OUTPUT_READY/Portable/`, `src/1MoreClick.App/bin/Release/net48/net48/`; Core.dll `DCF1DC5ABFEB3B56A246E477EADB89FF30C9F855435071F22744E06357177F823` (135,168 B) identical at all five locations (plus `tests/unit/bin/Release/net48/`). Set I is INVALID; R11 must run on Set J; any later rebuild requires re-pinning. Builder: `C:\Program Files\dotnet\sdk\10.0.401\MSBuild.exe` (MSBuild 18.9.11), `/p:Configuration=Release /t:Restore;Rebuild`; builds sequential, one project per command (Core -> App -> six test csproj).
- TEST GATES: PASSED — SwitchResolverTests 209, ColumnLayoutTests 87, InstallerSafetyTests 59, LayoutStoreTests 63, D2LearnLoopTests 40, SwitchDbManagerTests 43 (all FAIL=0). Encoding gate: 96 clean under `src/` (94 + 2 new), 9 under `tests/unit/`. Deploy parity: 13×2 = 26 checks PASSED. Data JSON + `t2_map` CSV hashes byte-for-byte unchanged vs pre-edit baseline; `SwitchRules.json` stays `490952496ECB769CCDACBD189D5AF51A0BD78765218AB4A66294FD14957EE066` (1,002 B). L4/L5 untouched; R11/R12 not run; NO installer executed; NO mojibake fixed; `ResolveWithHashAsync` still unwired; `LocalLearned.json` bytes unchanged.
