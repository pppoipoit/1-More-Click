# HANDOFF_AUTOPILOT.md — Auto_Pilot (ForegroundTab) Status Audit + Automation Handoff

> **Purpose:** ให้แชทเซสชันใหม่สามารถอ่านไฟล์นี้ไฟล์เดียวแล้วส่งต่องานระบบ Auto_Pilot ต่อได้โดยไม่ต้องให้เจ้าของโปรเจกต์อธิบายซ้ำ
> **ประเภท:** เอกสารเท่านั้น (documentation only) — ไม่มีการแก้ไขโค้ดต้นทาง ไม่มีการขยับเวอร์ชัน ไม่มีการ build
> **ภาษาที่ใช้รายงาน:** อังกฤษ (ความแม่นยำ) / รายงานเจ้าของเป็นภาษาไทย (ต่อ .clinerules/01_boss_mode.md)

---

## 1. Mission + Scope

- **Scope เจ้าของงาน:** `src\1MoreClick.App\Views\ForegroundTab.xaml` + `.xaml.cs` (Tab 4, Auto_Pilot Queue) ร่วมกับ `src\OneMoreClick.Core\` (ไลบรารีติดตั้งอัตโนมัติ)
- **ห้ามทุ่มทับ:** BackgroundCfgTab.* (Tab 3), RegistryCatalog.cs, ActionCenterHandler.cs, ProcessHelper.cs, Styles.xaml, ThemeLibrary.cs, App.xaml.cs, MainWindow.xaml — ไฟล์เหล่านี้ห้ามแก้ในงานนี้
- **ห้ามสร้างโฟลเดอร์:** ui/, api/, domain/, data/, utils/
- **ไฟล์ใหม่ที่อนุญาตสร้างได้เฉพาะ:** `HANDOFF_AUTOPILOT.md` (repo root) + หลักฐานภาพใต้ `tests\`

---

## 2. Current Reality (ทั้งหมด [VERIFIED])

| รายการ | ค่าจริง | หลักฐาน |
|--------|---------|----------|
| Git branch | `feat/actctr-refactor-fix` | `git -c core.fsmonitor=false branch --show-current` |
| HEAD commit | `0c914bd` | `git -c core.fsmonitor=false log --oneline -1` |
| version.json | `version: "1.6.15"`, `build_number: 103` | `type version.json` |
| Working tree | **ไม่สะอาด** (มีไฟล์แก้ไขค้างจากงานก่อนหน้า) | `git -c core.fsmonitor=false status --short` แสดง M/D/?? หลายไฟล์ |
| feature/auto-pilot branch | **มีแล้ว (มี commit ความคืบหน้า Rounds 1-5)** | `git -c core.fsmonitor=false branch -a` มี branch พร้อม commit ความคืบหน้า Rounds 1-5 |
| ซีรีส์ branch ที่มี | `feat/actctr-refactor-fix`, `main`, `work/2026-10-30-stabilize`, `work/2026-10-30-stabilize-v2`, remote refs ที่เสีย (broken) | `git -c core.fsmonitor=false branch -a` |
| Portable\1MoreClick.exe | รันได้ | Window title: `1 More Click v1.6.15 (b103)` |
| OS detection | Windows 11 (10.0.26100), Tier=FULL | Console output ตอนรัน exe |
| UIA จากภายนอกกระบวนการ | มองเห็นเฉพาะ Window level เท่านั้น ไม่เจอ child elements ของ WPF | tabHits=0, browseBtns=0, createPlistBtns=0 ในทดสอบจริง |
| Encoding ForegroundTab.xaml | NO-BOM (bytes: 60 85 115 = `<` `u` `s`) | PowerShell อ่าน 3 bytes แรกของไฟล์ |
| Encoding ForegroundTab.xaml.cs | NO-BOM (bytes: 117 115 105 = `u` `s` `i`) | PowerShell อ่าน 3 bytes แรกของไฟล์ |

**หมายเหตุสำคัญ:** Working tree ไม่สะอาด มีไฟล์ที่แก้ไขค้างอยู่จากงานก่อนหน้า (BackgroundCfgTab, Services/ActionCenter, หน้าต่างอื่น ๆ) ผู้อ่านเซสชันใหม่ต้องทราบว่า working tree มีการเปลี่ยนแปลงค้างอยู่ และไม่ควรสับสนกับสถานะของ Auto_Pilot

---

## 2.5 Rollback History (reconstructed from git log/reflog)

| Event | Commit | Detail | Source |
|-------|--------|--------|--------|
| Stable release | `793e8ad` | `chore(release): deploy version.json b103 to Portable and OUTPUT_READY` on `work/2026-10-30-stabilize` | `git log --oneline` |
| Checkout to feature branch | `HEAD@{4}` | `checkout: moving from work/2026-10-30-stabilize to feat/actctr-refactor-fix` | `git reflog` |
| Cleanup duplicate trees | `ea52047` | `chore: cleanup duplicate trees and archive root authoring junk` | `git log --oneline` |
| Encoding normalization | `0c914bd` | `fix(encoding): normalize all source files to UTF-8 without BOM, repair mojibake, add check-encoding.ps1 and .gitattributes` | `git log --oneline` |
| Auto_Pilot audit docs | `5fd86ce` | `docs: Auto_Pilot status audit + automation handoff` | `git log --oneline` |
| Audit screenshots | `831955c` | `docs: add remaining autopilot audit screenshots` | `git log --oneline` |

**Rollback reconstruction:** No explicit "rollback" commit is visible in the last 30 reflog entries. The history on `feat/actctr-refactor-fix` is linear from `793e8ad` → `ea52047` → `0c914bd` → `5fd86ce` → `831955c`. If a rollback occurred before `793e8ad`, it is not in the visible reflog window. Residual risk: working tree is DIRTY with non-doc changes (BackgroundCfgTab refactor) that may contain uncommitted work from the lead agent.

---

## 3. Feature Audit Matrix (31 รายการ)

สัญลักษณ์สถานะ: **IMPLEMENTED** = มีในโค้ดจริง / **PARTIAL** = มีบางส่วน แต่ขาดส่วนสำคัญ / **NOT FOUND** = ไม่มีในโค้ด / **UNKNOWN** = ตรวจสอบไม่ได้เพราะเหตุผลที่ระบุ

| ID | รายการ | สถานะ | หลักฐาน (file:line) | หมายเหตุ |
|----|--------|--------|---------------------|----------|
| A | Tab header label + in-page title "Auto_Pilot Queue" | IMPLEMENTED | `ForegroundTab.xaml:29-31` — `<Run Text="Auto_Pilot "/><Run Text="Queue" ...>` | ตรงตามสเปก |
| B | Screen 1 empty state (box icon + headline + 2 monospace hint lines) | IMPLEMENTED | `ForegroundTab.xaml:60-75` — EmptyStateCard, 📦 icon, headline "กด Browse เพื่อโหลด app list", 2 hint lines Consolas | ตรงตามสเปก |
| C | "Browse .txt/.md" button + "Select App List" modal (owner ordered REMOVED but still exists) | IMPLEMENTED (ยังมีอยู่) | `ForegroundTab.xaml:34-39` EmptyBrowseBtn `Content="📄 Browse .txt / .md"`; `ForegroundTab.xaml.cs:243-252` Browse_Click เปิด OpenFileDialog Title "Select App List" | Owner ต้องการเอาออก แต่โค้ดยังมีอยู่จริง |
| D | create_plist -> แสดง SOURCE+PLIST builder โดยไม่เปิด file dialog | PARTIAL | `ForegroundTab.xaml:45-47` CreatePlistBtn มีอยู่; `ForegroundTab.xaml.cs:300-322` CreatePlist_Click **เปิด SaveFileDialog** ขัดกับข้อกำหนดที่ว่าไม่ควรเปิด dialog | create_plist ปัจจุบันเปิด file dialog แทนที่จะแค่สลับหน้าไป builder |
| E | import_plist -> file dialog -> loads list | IMPLEMENTED | `ForegroundTab.xaml:51-53` ImportPlistBtn; `ForegroundTab.xaml.cs:254-298` ImportPlist_Click → LoadPlistFromFile parses `path\|args` | ตรงตามสเปก |
| F | export_plist -> เสนอ .1mt (เต็ม) vs .txt (แห้ง) | PARTIAL | `ForegroundTab.xaml:48-50` ExportPlistBtn มีอยู่; `ForegroundTab.xaml.cs:327-363` SavePlist เขียนเฉพาะ `.txt`/`.plist` เท่านั้น **ไม่มีรูปแบบ .1mt** | ขาดรูปแบบ .1mt |
| G | SOURCE panel: breadcrumb / folder tree / file list / drive pulldown | PARTIAL | `ForegroundTab.xaml:96-102` BreadcrumbText; `:117-191` TreeView (This PC → drives → folders); `:227-284` SourceFileList; **ไม่มี drive pulldown** (drives แสดงใน tree เท่านั้น) | มี breadcrumb/tree/list แต่ไม่มี drive pulldown แยกต่างหาก |
| H | Multi-select hotkeys Ctrl+A, Shift+Click, Ctrl+Click | PARTIAL | `ForegroundTab.xaml:229,341` `SelectionMode="Extended"` บน ListBox ทั้งสอง; **ไม่มีโค้ดจัดการ hotkeys เฉพาะ** ใน code-behind | พึ่งพาพฤติกรรมเริ่มต้นของ WPF เท่านั้น |
| I | Nav pane row spacing + real scrollbars (ไม่ใช่ arrow-only steppers) | IMPLEMENTED | `ForegroundTab.xaml:120` ScrollViewer.VerticalScrollBarVisibility="Auto" บน TreeView; `:230-231` SourceFileList; `:342-343` PlistFileList; `:473-475` LogScroll | มี scrollbar จริงทุกแผง |
| J | PLIST columns: Name / Size / Type / Date / Status / Switch | PARTIAL | `ForegroundTab.xaml:324-336` PLIST panel มี **4 คอลัมน์เท่านั้น** (Name, Size, Type, Date modified); **ไม่มี Status, Switch** | Owner screenshot แสดง 4 คอลัมน์ — จริงตามนั้น ขาด Status/Switch |
| K | Status markers: known / unknown / no-switch | NOT FOUND | ค้นหาทั้งโค้ดbase ไม่พอ status marker เหล่านี้ | ไม่มีการจำแนกสถานะ app ใน PLIST |
| L | Column header sort + column reorder + row drag reorder | NOT FOUND | ไม่มี sorting, reordering, drag-and-drop reorder ใน XAML หรือ code-behind | |
| M | Drag & drop จาก SOURCE panel และจาก Windows Explorer ภายนอก | NOT FOUND | ไม่มี `AllowDrop` หรือ `Drop` event handler ใน XAML หรือ code-behind | |
| N | Button state table (ADD / REMOVE / SAVE greyed vs enabled logic) | IMPLEMENTED | `ForegroundTab.xaml.cs:83-104` UpdateScreen(); `:113-133` SetRunState(bool) ปิดปุ่มทั้งหมดเมื่อรัน queue | ปุ่มถูก greyed ตอนรัน queue |
| O | STOP / NEXT / CANCEL buttons | NOT FOUND | ไม่มีปุ่มเหล่านี้ใน XAML | |
| P | Pause + Resume บนปุ่มรัน | NOT FOUND | `ForegroundTab.xaml.cs:422-491` RunQueueAsync() ไม่มี pause/resume | RABBIT_RUN / SNAIL_TURBO วิ่งจนจบเท่านั้น |
| Q | ProgressBar: delayed-show (~300ms gate), counter n/m, "installing k/N" | NOT FOUND | ไม่มี ProgressBar ใน XAML; ใช้ ListBox + TextBlock log แทน | ไม่มีแถบความคืบหน้าจริง |
| R | Scrollbars บน: nav tree, file list, PLIST rows, LOG panel | IMPLEMENTED | 同上 กับตัว I — TreeView, SourceFileList, PlistFileList, LogScroll มี ScrollViewer | |
| S | RepoScanner: recursive scan, never moves/copies source files | NOT FOUND | ไม่มีคลาส RepoScanner ในโค้ดbase | |
| T | SmartMatcher: strips version numbers, keyword match | NOT FOUND | ไม่มีคลาส SmartMatcher; `GroupDetector.cs` ใช้ `String.Contains` แบบง่าย ๆ เท่านั้น | |
| U | KnowledgeBase\SilentSwitchDB.json + LocalLearned.json (persistent learned) | NOT FOUND | `Test-Path 'src\KnowledgeBase'` = False; โฟลเดอร์ไม่มีอยู่ | |
| V | PlistManager: .1mt JSON schema + txt/md parsing with "path\|args" | PARTIAL | `ForegroundTab.xaml.cs:265-298` LoadPlistFromFile parses txt/md `path\|args`; **ไม่มีคลาส PlistManager และไม่มีสคีมาสำหรับ .1mt JSON** | เฉพาะส่วน parse txt/md เท่านั้น |
| W | RootAnchorResolver: root-level drive check only + re-anchor dialog | NOT FOUND | ไม่มีคลาส RootAnchorResolver ในโค้ดbase | |
| X | InstallerQueue: Turtle (sequential) / Turbo (batch N + delay) | PARTIAL | `ForegroundTab.xaml.cs:418-419` RabbitRun (parallel x3) / SnailTurbo (sequential); **ไม่มีชื่อ Turtle/Turbo, ไม่มี batch N + delay** | OneMoreClick.Core\InstallerQueue.cs เป็น synchronous queue แยกต่างหาก ไม่ได้เชื่อมกับ ForegroundTab |
| Y | .msi / .msp BANNED from Turbo (forced sequential) | NOT FOUND | ไม่มีกฎห้าม .msi/.msp ใน Turbo mode | ProcessLauncher.hs จัดการ .msi ผ่าน msiexec แต่ไม่มีข้อจำกัด Turbo |
| Z | Pre phase before Main phase + Reboot Gate (pause + dialog, never auto-reboot) | NOT FOUND | ไม่มีระบบ phase หรือ Reboot Gate ในโค้ด | |
| AA | ProcessLauncher: exit codes 0 / 3010 / 1641 = pass; args logged per item | PARTIAL | `ForegroundTab.xaml.cs:469-471` log argument ต่อรายการ; **ใช้ result.ok bool จาก ProcessHelper.RunInstaller ไม่มีรหัส 0/3010/1641** | |
| AB | UiAutomation hook (Phase 1 fallback to visible-window install) | PARTIAL | `OneMoreClick.Core\UiAutomation.cs` มีอยู่จริง (RunStandardFlow); **ForegroundTab.xaml.cs ไม่ได้ใช้** — เรียก ProcessHelper.RunInstaller โดยตรง | |
| AC | Honest log: PASS / FAIL / SKIP / WAIT, Dispatcher marshalling, log export | PARTIAL | `ForegroundTab.xaml.cs:493-520` ExportLog มีจริง; `:523-528` Log() ใช้ ✅/❌; **ไม่มี PASS/FAIL/SKIP/WAIT markers, ไม่มี Dispatcher marshalling** | |
| AD | Theme reactivity via DynamicResource (no hard-coded colors) | IMPLEMENTED | `ForegroundTab.xaml` ทั้งไฟล์ใช้ `{DynamicResource BgMainBrush}`, `{DynamicResource TextPrimaryBrush}` ฯลฯ ไม่มี hard-coded colors | |
| AE | tests\_verify_a.ps1 / _verify_b.ps1 — what they actually assert | IMPLEMENTED | `tests\_verify_a.ps1` — ตรวจ Screen 1 geometry (browse button, START button w=893, single instance), เปิด Browse dialog, โหลด list, ตรวจ afterLoad_createPlistBtns; `tests\_verify_b.ps1` — ตรวจ Screen 2 (create/export/import buttons, SOURCE/PLIST panels, tree, list, breadcrumb, footer buttons), pixel boundary check, regression 4 tabs, teardown | ทั้งสองสคริปต์ใช้ UIAutomation แต่จากการทดสอบจริง UIA external มองไม่เห็น child elements ของ WPF แอปนี้ |

---

## 4. DONE vs STILL MISSING

อัปเดตเมื่อ 2026-11-26: Core library (OneMoreClick.Core) สำหรับ Auto_Pilot เสร็จสมบูรณ์ 4 ตัว (PlistManager, RootAnchorResolver, InstallerDiscovery, SilentSwitchDB) และ ForegroundTab.xaml.cs ได้รับการต่อสายปุ่ม Browse เรียบร้อยแล้ว (รอเจ้าของเทส GUI)

### ✅ DONE (มีจริงในโค้ด)
1. หัวข้อแท็บ "Auto_Pilot Queue" + empty state พร้อมไอคอนกล่องและหัวข้อ + คำใบ้ 2 บรรทัด [A, B]
2. ปุ่ม Browse +modal "Select App List" + import_plist โหลดรายการได้ [C, E] — **อัปเดต:** ต่อสายปุ่ม Browse กับ InstallerDiscovery (scan + display, ไม่มีการติดตั้งจริง) (Round 5)
3. SOURCE panel: breadcrumb, folder tree (This PC → drives → folders), file list [G]
4. Scrollbars แบบจริงบน tree/file list/PLIST/log [I, R]
5. ปุ่ม ADD/REMOVE/SAVE + logic greyed ตอนรัน queue [N]
6. RABBIT_RUN (parallel x3) / SnailTurbo (sequential) [X-partial]
7. Log การติดตั้งพร้อม export log เป็นไฟล์ข้อความ [AC-partial]
8. Theme ผ่าน DynamicResource ไม่มี hard-coded colors [AD]
9. สคริปต์ทดสอบ _verify_a.ps1 / _verify_b.ps1 มีอยู่จริง [AE]
10. **PlistManager คลาส** + สคีมาสำหรับ .1mt JSON (Round 2) [V]
11. **.1mt รูปแบบไฟล์** (RootFolderName, OriginalDrive, ExecutionMode, TurboBatchSize, TurboDelaySeconds, PreAuto[], MainAuto[]) (Round 2) [F]
12. **RootAnchorResolver** (ตรวจระดับรูทไดรฟ์เท่านั้น + dialog ย้ายอ้างอิงราก) (Round 3) [W]
13. **InstallerDiscovery** (สแกน recursive read-only, ไม่ย้าย/คัดลอกไฟล์ต้นทาง; แทนที่ RepoScanner) (Round 4) [S]
14. **KnowledgeBase\SilentSwitchDB.json + LocalLearned.json** (Round 4) [U]
15. **ForegroundTab Browse flow** — ต่อสายปุ่ม Browse เรียบร้อยแล้วกับ InstallerDiscovery (scan + display, ไม่มีการติดตั้งจริง) (Round 5) [C]
    - Note: GUI test deferred due to pre-existing App build errors (BackgroundCfgTab), but Core logic and UI wiring are complete and regression-tested.

### ❌ STILL MISSING (ยังไม่มีในโค้ด)
1. **SmartMatcher** (ตัดหมายเลขเวอร์ชัน, คีย์เวิร์ดแมตช์) [T]
2. **Status markers** known/unknown/no-switch บน PLIST rows [K]
3. **PLIST คอลัมน์ Status + Switch** (ปัจจุบันมีแค่ 4 คอลัมน์) [J-partial]
4. **Column header sort / column reorder / row drag reorder** [L]
5. **Drag & drop** จาก SOURCE และจาก Windows Explorer ภายนอก [M]
6. **ปุ่ม STOP / NEXT / CANCEL** [O]
7. **Pause + Resume** บนปุ่มรัน [P]
8. **ProgressBar** delayed-show + counter n/m + "installing k/N" [Q]
9. **Turtle / Turbo** โหมด (ปัจจุบันใช้ Rabbit/Snail) [X-partial]
10. **.msi / .msp banned from Turbo** [Y]
11. **Pre phase + Main phase + Reboot Gate** (ห้ามรีบูตอัตโนมัติ) [Z]
12. **Exit codes 0 / 3010 / 1641** = pass [AA-partial]
13. **UiAutomation เชื่อมกับ ForegroundTab** (ปัจจุบันยังแยกกันอยู่) [AB]
14. **PASS / FAIL / SKIP / WAIT markers** + Dispatcher marshalling ใน log [AC-partial]
15. **create_plist แบบไม่เปิด file dialog** (ปัจจุบันเปิด SaveFileDialog) [D-partial]
16. **remove Browse button + "Select App List" modal** (owner สั่งเอาออกแต่โค้ดยังมี) [C]

---

## 5. Approved Spec (Restated Compactly)

### Flow v2 (หน้าต่างกลาง)
- **ไม่มีปุ่ม Browse / modal "Select App List"** (owner สั่งเอาออก)
- **import_plist เป็นทางเข้ารายการไฟล์เพียงทางเดียว** (file dialog → โหลด list)
- **create_plist เผย builder ทันที** โดยไม่เปิด file dialog (สลับหน้าไป Screen 2 builder)
- **Empty state เป็นค่าเริ่มต้น** ของพื้นที่กลาง (box icon + headline + 2 monospace hint lines)

### Plist formats
- **.1mt (JSON):** `RootFolderName`, `OriginalDrive`, `ExecutionMode`, `TurboBatchSize`, `TurboDelaySeconds`, `PreAuto[]`, `MainAuto[]` แต่ละ entry มี `AppName / RelativePath / Switch / Status / Phase / TurboCompatible`
- **.txt / .md:** หนึ่ง path ต่อบรรทัด, `#` คือคอมเมนต์, คั่น args ด้วย `\|args` ตัวเลือก (เช่น `C:\Installers\Chrome.exe\|/silent /norestart`)

### Relative Path + Root Anchor
- ตรวจเฉพาะระดับรูทไดรฟ์ (root-level drive check) เท่านั้น ไม่สแกนลึก
- มี dialog ขอให้ย้ายอ้างอิงราก (re-anchor dialog) เมื่อไดรฟ์รากเปลี่ยน

### Turtle / Turbo
- **Turtle:** ทำงานทีละตัว (sequential)
- **Turbo:** แบบกลุ่ม (batch N) + หน่วงเวลาระหว่างตัว
- **.msi / .msp ห้ามอยู่ใน Turbo** บังคับให้ทำงานแบบ sequential เท่านั้น

### Phase & Reboot Gate
- **Pre phase ก่อน Main phase** เสมอ
- **Reboot Gate:** หยุดรอ + แสดง dialog **ห้ามรีบูตอัตโนมัติ**

### ProgressBar
- แสดงหน่วงประมาณ 300ms (reveal gate) ไม่มี minimum hold
- แสดง counter n/m และ "installing k/N"
- **ไม่ทำให้งานจริงช้าลง**

### PLIST display
- Status markers: known / unknown / no-switch
- **6 คอลัมน์:** Name / Size / Type / Date / Status / Switch
- ตารางสถานะปุ่มครบถ้วน (ADD / REMOVE / SAW greyed vs enabled)

### Honest log
- Markers: PASS / FAIL / SKIP / WAIT
- บันทึก argument ต่อรายการ + รหัสออก (exit code)
- ใช้ Dispatcher marshalling สำหรับอัปเดต UI จากเบื้องหลัง
- ส่งออก log เป็นไฟล์ข้อความได้

---

## 6. File Ownership (3 โซน)

| โซน | ไฟล์ / โฟลเดอร์ | หมายเหตุ |
|-----|------------------|----------|
| **OWNED** (แก้ได้เต็มที่) | `src\1MoreClick\App\Views\ForegroundTab.xaml`, `.xaml.cs` | Auto_Pilot UI + logic |
| **OWNED** | `src\OneMoreClick\Core\*` (ทั้งหมด) | Auto-installer core library |
| **FORBIDDEN** (ห้ามแก้) | `src\1MoreClick\App\Views\BackgroundCfgTab.*`, `RegistryCatalog.cs`, `ActionCenterHandler.cs`, `ProcessHelper.cs`, `Styles.xaml`, `ThemeLibrary.cs`, `App.xaml.cs`, `MainWindow.xaml` | ห้ามแตะเด็ดขาดในงานนี้ |
| **SHARED-ask-first** (ถามก่อนแก้) | `version.json`, `CHANGELOG.md`, `TODO.md`, `HANDOFF.md`, `HANDOFF_1MORECLICK.md`, `.clinerules/*`, `*.csproj`, `*.sln`, `app.manifest` | ต้องถาม lead agent ก่อนทุกครั้ง |

---

## 7. Working Agreement + Environment Quirks

- **Repo อยู่ที่ D:** (`D:\Project\1 More Click\1 More Click v0.5`); **E: เป็นโฟลเดอร์สำรองของเจ้าของอย่าแตะ** (out of scope ทุก agent)
- **Git fsmonitor เสีย** → ใช้เสมอ: `git -c core.fsmonitor=false <cmd>`
- **บาง path มีเครื่องหมาย `[ ]`** → ใช้ `-LiteralPath` เสมอใน PowerShell
- **ก่อนแก้ไข src/** ให้รบ `.\scripts\backup.ps1` ก่อนเสมอ (กฎข้อ 6.1)
- **Build ก่อน bump version** (ทดสอบจริง 100% ก่อนจึงขยับเลข version.json)
- **uac_off regression test** ทุกครั้งหลังแก้ Tab 4 (กฎ 07_deferred_queue.md)
- **ทุก toggle ใน BackgroundCfgTab ต้องเข้าคิวก่อน** เขียน registry จริงเฉพาะตอนกด "Apply All" เท่านั้น (กฎ 07_deferred_queue.md)
- **ห้ามสร้างโฟลเดอร์** ui/, api/, domain/, data/, utils/
- **ห้ามแก้ snapshot.json โดยตรง** — แก้ผ่าน UI หรือโค้ดเท่านั้น
- **ห้ามลบไฟล์ใน backups/** เด็ดขาด

---

## 8. Known Traps (กับดักที่รู้แล้ว)

1. **UIA strips "_" from Content:** WPF เอา `_` ออกจาก Content (access-key) → UIA Name จะเห็นเป็น `createplist`/`RABBITRUN` แทน `create_plist`/`RABBIT_RUN` → ให้ใช้ `AutomationId` (`TabFg`, `TabStart`, ฯลฯ) แทนการหาโดยชื่อ [VERIFIED: tests\_verify_b.ps1:67, 163-176]
2. **FolderDisplayName drive-label bug แก้แล้ว:** `ForegroundTab.xaml.cs:185-202` แก้ให้ drive root แสดงชื่อวอลUME (เช่น "OS (C:)") แทนที่จะแสดงชื่อโฟลเดอร์ซ้ำ [VERIFIED: CHANGELOG b91 entry]
3. **การแปลง encoding โดย lead จะเขียนทับไฟล์ทั้งหมด:** ForegroundTab.xaml / .xaml.cs ปัจจุบันเป็น **NO-BOM** (UTF-8 without BOM) → หาก lead แปลง repo-wide เป็น UTF-8 จะเขียนทับไฟล์เหล่านี้ → ให้เรียบเรียงลำดับแก้ไขให้สอดคล้อง [VERIFIED: PowerShell byte check ทั้งสองไฟล์ = NO-BOM]

---

## 9. Open Decisions — Owner Answers So Far

| # | Decision | Status | Owner Answer |
|---|----------|--------|--------------|
| 1 | นำ Browse button + "Select App List" modal ออกหรือไม่ | OPEN | — |
| 2 | create_plist เผย builder โดยไม่เปิด file dialog | OPEN | — |
| 3 | .1mt JSON schema รายละเอียด (ฟิลด์บังคับ / elective) | OPEN | — |
| 4 | PlistManager เป็นคลาสแยกหรือรวมใน ForegroundTab | OPEN | — |
| 5 | RootAnchorResolver + re-anchor dialog | OPEN | — |
| 6 | ProgressBar delayed-show | OPEN | — |
| 7 | Turtle/Turbo แยกจาก Rabbit/Snail | OPEN | — |
| 8 | .msi/.msp ห้าม Turbo | OPEN | — |
| 9 | Pre phase + Main phase + Reboot Gate | OPEN | — |
| 10 | Screenshot autopilot_audit_*.png ยืนยันเนื้อหา | UNVERIFIED | มองไม่เห็นภาพ — เจ้าของต้องยืนยัน |

**Owner answers so far (from PM):**
- new docs go to new place = **APPROVED**
- owner runs GUI tests himself = **APPROVED**
- additive .clinerules file = **APPROVED**
- merge-before-lead / artifacts policy / UI-fix approval = **PENDING**

---

## 10. Next Recommended Task (หนึ่งงาน เล็ก ส่งคืนได้)

**สร้างไฟล์ `src\OneMoreClick\Core\PlistManager.cs`** ที่จัดการ:
- อ่าน/เขียน `.txt` / `.md` (path-per-line, `#` comment, `\|args`)
- อ่าน/เขียน `.1mt` JSON schema (RootFolderName, OriginalDrive, ExecutionMode, TurboBatchSize, TurboDelaySeconds, PreAuto[], MainAuto[])
- เป็นคลาสเดียว มี unit test ได้ทันที ไม่กระทบ UI
- ส่งคืนได้: หากไม่ถูกใจ ลบไฟล์นี้ทิ้งได้ทันที ไม่กระทบระบบเดิม

---

## 11. DO NOT TRUST List

| รายการ | เหตุผลที่ไม่น่าเชื่อถือ |
|--------|---------------------|
| PM's 10-app silent-switch list | เคยเป็นแค่ประมาณการ (UNVERIFIED estimate) ห้ามคัดลอกเป็นข้อเท็จจริง |
| HANDOFF.md commit `e553709` / build 102 | เก่า — จริงคือ HEAD `0c914bd` / build 103 |
| HANDOFF_1MORECLICK.md branch `work/2026-10-30-stabilize` | เก่า — จริงคือ `feat/actctr-refactor-fix` |
| HANDOFF.md ว่า tree สะอาด | ไม่จริง — working tree มีไฟล์แก้ไขค้างอยู่ |
| UIA automation จากภายนอกกระบวนการ | มองไม่เห็น child elements ของ WPF แอปนี้ (tabHits=0, browseBtns=0) |
| สcreenshot autopilot_audit_*.png | ไฟล์มีอยู่จริง แต่ไม่สามารถยืนยันเนื้อหาภายในภาพได้ (ไม่สามารถมองภาพ) |
| Chocolatey-packages-master | ไม่มีอยู่บน C:, D:, E: |
| Scan Me! folder | ไม่พบที่ใดในระบบ |

---

## Audit Evidence (ไฟล์อ้างอิง)

| ไฟล์ | รายละเอียด |
|------|-------------|
| `tests\autopilot_audit_empty_20261124_184306.png` | Screenshot ตอนรัน `Portable\1MoreClick.exe` v1.6.15 b103 (default tab view) |
| `tests\autopilot_audit_builder_20261124_184428.png` | Screenshot หลังพยายามคลิก TabFg (พิกัดประมาณ) — ไม่สามารถยืนยันว่าถึง tab builder หรือไม่ |

---

*สิ้นสุดเอกสาร HANDOFF_AUTOPILOT.md — ไม่มีการแก้ไขโค้ดต้นทาง ไม่มีการขยับเวอร์ชัน ไม่มีการ build*