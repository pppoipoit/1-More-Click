# HANDOFF.md — 1MoreClick

> **Purpose:** Self-contained project handoff for new chat sessions with zero context.
> **Last Updated:** 2026-11-24
> **Current Commit:** `831955c` (feat/actctr-refactor-fix)
> **Tree State:** DIRTY — non-doc changes present (BackgroundCfgTab refactor by lead agent). Do NOT switch/stash/revert.

---

## 1. PROJECT ID

| Field               | Value                                                            |
| ------------------- | ---------------------------------------------------------------- |
| **Name**            | 1 More Click                                                     |
| **Version**         | v1.6.15                                                           |
| **Build Number**    | 103                                                               |
| **Repo Path**       | `d:\Project\1 More Click\1 More Click v0.5`                      |
| **Remote**          | `https://github.com/pppoipoit/1-More-Click.git`                  |
| **EXE (Working)**   | `Portable\1MoreClick.exe`                                        |
| **EXE (Release)**   | `OUTPUT_READY\Portable\1MoreClick.exe`                           |
| **UAC Note**        | `app.manifest` = `requireAdministrator` — UAC prompt on launch   |
| **Target Framework**| .NET Framework 4.8 (WPF)                                         |
| **JSON Library**    | Newtonsoft.Json 13.0.3                                           |

---

## 1.5 TOOLCHAIN (VS 2026)

| Field               | Value                                                            |
| ------------------- | ---------------------------------------------------------------- |
| **Visual Studio**   | `C:\Program Files\Microsoft Visual Studio\18\Enterprise`         |
| **VC Tools MSVC**   | `14.44.35207` and `14.50.35717`                                  |
| **link.exe (x86)**  | `C:\Program Files\Microsoft Visual Studio\18\Enterprise\VC\Tools\MSVC\14.44.35207\bin\Hostx86\x86\link.exe` |
| **MSBuild**         | Under VS 2026 Enterprise installation path                       |
| **Target Arch**     | x86 (I386, PE machine 0x014C)                                    |

## 2. CONCEPT

**1 More Click** is a Windows desktop utility app for technicians/repair shops. It combines frequently-used Windows tools into one tabbed interface with one-click toggles for system registry tweaks.

- **Owner:** Non-coder (PM). Tests visually per build via screenshots.
- **Workflow:** PM writes atomic prompts → AI implements → Build → Owner tests → Screenshot feedback → Next task.
- **Profiles:** Not yet implemented (future concept).
- **5 Tabs:** Startup (theme/entry), Utilities (system tools), Locations (file/folder opener), Background CFG (registry tweaks), Foreground (auto-installer).

---

## 3. RULES OF WORK

### 3.1 One Atomic Task Per Prompt
- Each prompt = one small, testable change.
- STOP after commit. Report format: files changed / commit hash / verify result.

### 3.2 Backup Before Edits
- Run `.\scripts\backup.ps1` before editing any file in `src\`.
- Backup naming: `backups\vYYYYMMDD_HHMM\src_snapshot.zip`
- If code breaks → restore from `backups\` immediately.

### 3.3 Force-Clean Release Build
- Before every build: delete `obj\`, `bin\`, `build\`, `dist\`, `__pycache__\`.
- **No incremental builds.** Clean state always.
- Build command: `MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release`
- **0 errors required** before bumping version.

### 3.4 Version Bumping (TEST BEFORE BUMP)
- `version.json` fields: `version` (semver), `build_number` (integer).
- **Build Number:** +1 every successful build.
- **Patch (+1 tail):** bug fix / minor tweak.
- **Minor (+1 middle):** new feature.
- **Major (+1 head):** system restructure.
- **Bump ×3 locations:** root `version.json` + `Portable\version.json` + `OUTPUT_READY\Portable\version.json`.
- **NEVER bump until build passes 100%.**

### 3.5 Commit Message Format
```
<type>: <short description>

Files: <file1>, <file2>
Reason: <why>
Test: <build result + owner verify status>
```

### 3.6 Post-Patch Steps (every time)

### 3.7 Branch & Dirty-Tree Rule (added 2026-11-24)
- If working tree is **clean**: create/switch to `feature/auto-pilot`, commit docs there.
- If working tree is **dirty with non-doc changes** (current state: BackgroundCfgTab refactor by lead agent):
  - **DO NOT** switch/stash/revert/checkout away dirty changes.
  - Make a **docs-only commit on the CURRENT branch** (currently `feat/actctr-refactor-fix`).
  - Record in doc + report that the commit must be **cherry-picked to `feature/auto-pilot`** later.
- Commit message format per Section 3.5; Test line MUST read: "docs-only sync; no code change; no build; no version bump"

---

## 4. ARCHITECTURE

### 4.1 Theme System

#### ThemeLibrary Token Keys + Values Per State

**SET1 (Light/Dark/System + 4 Accents):**

| Token               | Light Value    | Dark Value     | Notes                    |
| ------------------- | -------------- | -------------- | ------------------------ |
| `BgMainBrush`       | `#E2E8F0`      | `#0F172A`      | Page background          |
| `BgAltBrush`        | `#D5DCE8`      | `#1E293B`      | Alternate surface        |
| `BgSurfaceBrush`    | `#EEF2F7`      | `#1A2744`      | Card/panel surface       |
| `TextPrimaryBrush`  | `#1E293B`      | `#E2E8F0`      | Main text                |
| `TextSecondaryBrush`| `#475569`      | `#94A3B8`      | Secondary text           |
| `TextMutedBrush`    | `#94A3B8`      | `#64748B`      | Muted text               |
| `BorderBrush`       | `#CCFFFFFF`    | `#0FFFFFFF`    | Borders                  |
| `TerminalBgBrush`   | `#0F172A`      | `#020917`      | Terminal background      |
| `TerminalFgBrush`   | `#4ADE80`      | `#4ADE80`      | Terminal foreground      |
| `AccentBrush`       | *(per accent)* | *(per accent)* | See accent table below   |
| `AccentGlowBrush`   | `40`+accent    | `40`+accent    | Glow effect              |

**Accent Colors (SET1):**

| Index | Name   | AccentBrush |
| ------| ------ | ----------- |
| 0     | Teal   | `#FF0D9488` |
| 1     | Blue   | *(from TealTheme.xaml)* |
| 2     | Red    | *(from TealTheme.xaml)* |
| 3     | Purple | *(from TealTheme.xaml)* |

**SET2 (4 Moods × 4 Tones):**

| Mood   | LightBg   | Base       | Tone0      | Tone1      | Tone2      | Tone3      | isDark rule           |
| ------ | --------- | ---------- | ---------- | ---------- | ---------- | ---------- | --------------------- |
| smooth | `#F7F3EC`| `#F2EBDD` | `#98D8C8` | `#FFB5A7` | `#C9B2FF` | `#F7DC6F` | follows system        |
| neon   | `#F2F2F5`| `#363636` | `#39FF14` | `#00FFFF` | `#FF1493` | `#FF6D00` | **always dark**       |
| earth  | `#F3EAD9`| `#C9C5BD` | `#8B7355` | `#D4A574` | `#F5EBE0` | `#E6B89C` | follows system        |
| ocean  | `#EAF4F4`| `#7FA3B8` | `#006080` | `#FF6B6B` | `#F4D4A8` | `#2C3E50` | follows system        |

- DarkBg (all moods): `#363636`
- DarkTextPrimary: `#898989`
- OnAccent: hard-coded per mood/tone (no formula)

#### On-Accent Contrast Rule (exact)
```
smooth: #0F766E #9F1239 #5B21B6 #78350F
neon:   #363636 #363636 #FFFFFF #363636
earth:  #FFFFFF #363636 #363636 #363636
ocean:  #FFFFFF #363636 #363636 #FFFFFF
```

#### Registry Persistence
- Path: `HKCU\Software\1MoreClick\Theme`
- Fields: `activeSet` ("set1"/"set2"), `mode` ("light"/"dark"/"system"), `accentIndex` (DWORD 0-3), `mood` (string), `toneIndex` (DWORD 0-3)

#### Palette Writer Functions
- `ApplySet1Palette()` — writes SET1 brushes from `ThemeLibrary.GetSet1Palette(accentIndex, isDark)`
- `ApplySet2Palette()` — writes SET2 brushes from `ThemeLibrary.GetPalette(mood, toneIndex, isDark)`
- `WriteBrush(key, hex)` — helper to write `SolidColorBrush` to app resources

**Brushes each writes:**
- SET1: `BgMainBrush`, `BgBarBrush`, `BgLogBrush`, `TextPrimaryBrush`, `TextMutedBrush`, `OnAccentBrush`, `AccentBrush`
- SET2: same as SET1

#### DWM Title Bar
- `MainWindow.UpdateTitleBarChrome()` — calls `DwmSetWindowAttribute` with:
  - `DWMWA_CAPTION_COLOR` (35) = AccentBrush
  - `DWMWA_BORDER_COLOR` (34) = AccentBrush
  - `DWMWA_TEXT_COLOR` (36) = OnAccentBrush
- Called on every palette change (live, no restart).


---

### 4.2 StartupTab

#### Fixed-Container Overlay Trick (372/-36/-48)
- Container height: **372px** (was 324)
- Bottom margin: **-48px** (reserves space so content below doesn't shift)
- Card top margin: **-36px** (pulls card up to overlap with banner area)
- This prevents clipping of expanded panel content (arrow, tone row).

#### Mood&Tone Pulldown CURRENT Geometry

| Element           | Position        | Size    | Notes                    |
| ----------------- | --------------- | ------- | ------------------------ |
| Container         | tab (36, 388)   | 324×372 | ClipToBounds=False       |
| Card (collapsed)  | top             | 90×320  | NeoCard style            |
| Panel (expanded)  | below card      | 276 wide| Padding 12               |
| Row 1 (mood)      | panel top       | 160 tall| artwork + 4 mood swatches|
| Row 2 (accent)    | row1 - 18       | 40 tall | 4 accent swatches        |
| Row 3 (header)    | row2 - 18       | 20 tall | "TONE" label             |
| Row 4 (tone)      | row3 - 18       | 40 tall | 4 tone swatches          |
| Arrow             | row4 + 10       | 28×18   | 180° rotation (points up)|

**Spacing:** header→row1 = 24 (pad12 + row1 top margin 12); rows gap 18/18/18; row4→arrow 10; arrow→bottom 8; side pad 12.

#### Terminal Block CURRENT Offsets

| Element | Position | Size  | Font         | Notes              |
| ------- | -------- | ----- | ------------ | ------------------ |
| Container | tab (36,388) | 400×110 | —         | ClipToBounds=False |
| Chip    | (16,34)  | 275×40| —            | radius 8, TextMutedBrush Opacity=0.15 |
| Line A  | (26,6)   | —     | Pixelify Sans 18px | TextMutedBrush |
| Dot     | (46,46)  | 10×10 | —            | AccentBrush (live) |
| Line B  | (64,43)  | —     | Pixelify Sans 17px | TextPrimaryBrush |
| Line C  | (46,80)  | —     | Pixelify Sans 18px | TextMutedBrush |

#### Banner PNG Mapping Convention
- **SET1 (accent):** `accent_0{index+1}_{dark|light}.png` (8 files)
  - `accent_01_dark.png`, `accent_01_light.png`, `accent_02_dark.png`, etc.
  - `isDark` resolved from `ThemeManager.IsDark`
- **SET2 (mood+tone):** `{mood}_0{tone+1}.png` (16 files, no suffix)
  - `smooth_01.png`, `smooth_02.png`, `neon_01.png`, `earth_03.png`, etc.
- **Fallback:** `accent_01_{dark|light}.png` if file not found (no crash, report missing names)
- **UpdateBannerArt()** called from 7 theme state change points.

#### Logo Image
- `Resources/Images/logo.png` — Height 90, Stretch Uniform, with DropShadowEffect.

#### START Margins
- `JustRunIt` button: Width 168, Height 168, Margin `0,58,0,16`
- Gap from panel bottom to START top: **17px** (≥16 spec)

---

### 4.3 Embedded Fonts

| Font File                              | Family Name              | Used Where              |
| -------------------------------------- | ------------------------ | ----------------------- |
| `SignPainter HouseScript Regular.ttf`  | SignPainter HouseScript  | (legacy, not current)   |
| `BndyYlwHS.ttf`                        | Bundy Yellow HollowShadowed | (embedded, not used) |
| `BndyYlwSolid.ttf`                     | Bundy Yellow             | (legacy banner)         |
| `Janetta Silloam.ttf`                  | Janetta Silloam          | (legacy banner)         |
| `PixelifySans-Regular.ttf`             | **Pixelify Sans**        | Terminal block (current)|


---

## 5. FILE MAP

### Key Source Files

| Path                                      | Purpose                          |
| ----------------------------------------- | -------------------------------- |
| `src\1MoreClick.App\Views\StartupTab.xaml`| Theme + entry point UI           |
| `src\1MoreClick.App\Views\StartupTab.xaml.cs` | Theme logic, banner, fonts   |
| `src\1MoreClick.App\Views\BackgroundCfgTab.xaml` | Registry tweaks UI        |
| `src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs` | DeferredQueue, apply logic, dialogs |
| `src\1MoreClick.App\Views\UtilitiesTab.xaml.cs` | System tools launcher      |
| `src\1MoreClick.App\Views\LocationsTab.xaml.cs` | File/folder opener         |
| `src\1MoreClick.App\Views\ForegroundTab.xaml.cs` | Auto-installer queue       |
| `src\1MoreClick.App\MainWindow.xaml`      | Main window + tab bar           |
| `src\1MoreClick.App\MainWindow.xaml.cs`   | Tab switching, DWM chrome       |
| `src\1MoreClick.App\App.xaml`             | Resource dictionaries            |
| `src\1MoreClick.App\App.xaml.cs`          | Startup, crash handler          |
| `src\1MoreClick.App\Theme\ThemeLibrary.cs`| Color data (single source of truth) |
| `src\1MoreClick.App\Resources\Styles.xaml`| Control styles (NeoCard, NeoBtn, etc.) |
| `src\1MoreClick.App\Resources\LightMode.xaml` | Light theme brushes        |
| `src\1MoreClick.App\Resources\DarkMode.xaml`  | Dark theme brushes         |
| `src\1MoreClick.App\Resources\TealTheme.xaml` | Accent brushes (default)   |
| `src\1MoreClick.App\Core\ProcessHelper.cs` | Process/run helper             |
| `src\1MoreClick.App\Core\ElevationHelper.cs` | Admin check                  |
| `src\1MoreClick.App\Models\UtilityItem.cs` | System tools data              |
| `src\1MoreClick.App\Models\LocationItem.cs` | Folder locations data        |
| `src\OneMoreClick.Core\InstallerQueue.cs` | Auto-installer orchestration   |
| `src\1MoreClick.App\Services\`            | Action Center services (in progress by lead agent — do NOT touch) |

### Asset Folders

| Path                                    | Contents                        |
| --------------------------------------- | ------------------------------- |
| `src\1MoreClick.App\Resources\Images\`  | logo.png, banner PNGs (24)      |
| `src\1MoreClick.App\Resources\MoodIcons\` | smooth.png, NEON.png, earth.png, ocean.png |
| `src\1MoreClick.App\Resources\Fonts\`   | 5 embedded font files           |
| `src\1MoreClick.App\Resources\Images\banner\` | 24 banner artwork PNGs    |


---

## 6. STATE

### 6.1 Completed Tasks (with version/build)

| Task   | Description                                    | Build | Status |
| ------ | ---------------------------------------------- | ----- | ------ |
| T6g    | Banner artwork per theme (owner PNGs)          | b78   | ✅ Build OK, owner verify pending |
| T6f    | Terminal fonts +2                              | b76   | ✅ Build OK |
| T6e    | Nudge terminal Line B up                       | b75   | ✅ Build OK |
| T6d    | Terminal block polish per owner mock           | b74   | ✅ Build OK, owner verified |
| T6c    | Hero fake-chip code block per owner mock       | b72   | ✅ Build OK, owner verify pending |
| T5k    | Arrow restored + theme box spacing rebalanced  | b71   | ✅ Build OK, owner verify pending |
| T5j    | Unified theme box + bottom arrow + symmetric rows | b70 | ✅ Build OK, owner verify pending |
| T6     | Banner with real fonts (Bundy Yellow + Janetta)| b69   | ✅ Build OK |
| T4     | Theme persistence (registry)                   | b58   | ✅ Build OK |
| T3b5   | Tone swatch opacity rule                       | b56   | ✅ Build OK |
| T3b2   | Tone click clears row-2 accent highlight       | b53   | ✅ Build OK |
| Popups | All popups → Tsundere Thai + Modern style      | b27   | ✅ Build OK |
| DOC-SYNC | Documentation state sync (HANDOFF.md, HANDOFF_AUTOPILOT.md, TODO.md, CHANGELOG.md) | b103 | ✅ Docs only, no build |

### 6.2 PENDING Queue

#### Action Center Refactor (lead agent) — IN PROGRESS
- **Status:** ⏳ In progress — working tree is DIRTY with non-doc changes
- **Scope:** Split oversized Action Center files into `Services/ActionCenter/` (OS routing, policy store, per-check blob store, state reader, shell notifier, queue integration)
- **Dirty files:** `BackgroundCfgTab.Apply.Security.cs`, `BackgroundCfgTab.Apply.System.cs`, `BackgroundCfgTab.xaml.cs`, `scripts/check-encoding.ps1`, `Portable/1MoreClick.exe`, `OUTPUT_READY/Portable/1MoreClick.exe`
- **Rule:** Do NOT switch/stash/revert/checkout away these changes. Docs-only commit on current branch (`feat/actctr-refactor-fix`) must be cherry-picked to `feature/auto-pilot` later.

#### Auto_Pilot (ForegroundTab) — ABOUT TO START UI
- **Status:** ⏳ Restart point = about to start UI work
- **Matrix:** 9 IMPLEMENTED / 10 PARTIAL / 12 NOT FOUND (of 31 rows) — see HANDOFF_AUTOPILOT.md
- **create_plist missing on empty screen:** APPROVED fix, NOT implemented (separate task)
- **Encoding conversion:** PENDING (lead) — ForegroundTab.xaml/.xaml.cs currently NO-BOM

#### T6g Banner Artwork — Current Status
- **Build:** ✅ OK (0 errors / 4 pre-existing CS0414 warnings)
- **Owner verify:** ⏳ Pending — banner must switch per accent/mood/tone/light/dark/system
- **24 PNG files** deployed to `Resources/Images/banner/`

#### T8 MDI Icons Per Tab
- **Status:** ⏳ Not started
- **Spec:** Each tab should have a distinct MDI icon in the tab bar.
- **Current:** Tab bar uses emoji (🚀, 🔧, 📂, ⚙️, 👻).

#### LAZARUS PIT Danger-Zone Redesign
- **Status:** ⏳ Approved (Direction A)
- **Approved Direction A:**
  - Bottom sidebar danger button
  - Confirm dialog before execution
  - Snapshot before restore

---

## 7. OWNER PREFERENCES

### 7.1 Language
- **Thai** for all communication (terse, direct).
- UI text: Thai tsundere tone (all popups, dialogs, status messages).

### 7.2 Feedback Style
- **Screenshot-driven:** Owner sends screenshots with explicit pixel nudges.
- **Hates layout shift:** Any movement of existing elements = rejection.
- **Hates yes-man:** Do not agree to changes without analysis.
- **Likes symmetric spacing:** Gaps should be equal (14, 14, 14 not 14, 18, 14).

### 7.3 PM Tone
- **Tsundere:** PM writes in a tsundere style (Thai). Maintain this in all UI text.

### 7.4 Testing
- Owner tests **visually** per build via `Portable\1MoreClick.exe`.
- Owner sends screenshot feedback with explicit pixel adjustments.
- AI must NOT report "pass" without actual runtime verification.

---

## 8. HOW TO RESUME

### 8.1 First Commands
```powershell
# Navigate to repo
cd "D:\Project\1 More Click\1 More Click v0.5"

# Check git status — ALWAYS use -c core.fsmonitor=false (fsmonitor is broken)
git -c core.fsmonitor=false status --short

# Read current version
type version.json
# Current branch: feat/actctr-refactor-fix (HEAD: 831955c)
# Tree is DIRTY with non-doc changes (BackgroundCfgTab refactor by lead agent)
# DO NOT switch/stash/revert/checkout away dirty changes
# Make docs-only commits on current branch; cherry-pick to feature/auto-pilot later

# Read latest CHANGELOG entry
Get-Content CHANGELOG.md -Head 50
```

### 8.2 Build Verify Steps
```powershell
# 1. Force-clean (rule 03)
Remove-Item -Recurse -Force src\1MoreClick.App\obj
Remove-Item -Recurse -Force src\1MoreClick.App\bin

# 2. Build Release
MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release

# 3. Run and verify
Start-Process "Portable\1MoreClick.exe"

# 4. If pass → copy to OUTPUT_READY

## Build Environment Verification (2026-11-12)
- **dotnet SDK:** 8.0.422 (also 5.0.408, 6.0.424, 7.0.410, 9.0.315, 10.0.401, 11.0.100-rc.3)
- **MSBuild:** C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe (exists)
- **node:** v26.13.0 | **npx:** 11.20.0 | **git:** 2.55.0.windows.1
- **Proof:** `dotnet build src/1MoreClick.App/1MoreClick.App.csproj -c Release` → 0 errors / 4 pre-existing CS0414 warnings. Both `Portable\1MoreClick.exe` and `OUTPUT_READY\Portable\1MoreClick.exe` rebuilt at 19:03:08.
- **Note:** `where.exe msbuild` not found on PATH, but `dotnet build` works correctly for net48 WPF target.

## MCP Availability (2026-11-12)
Config: `C:\Users\Admin\AppData\Roaming\Code\User\globalStorage\saoudrizwan.claude-dev\settings\cline_mcp_settings.json`
Backup: `cline_mcp_settings.json.bak-25691112_1919` (same folder, pre-change snapshot)

| Server | Package | Version | Configured | Connected | Test Result |
|--------|---------|---------|-----------|-----------|-------------|
| bindings | — (streamableHttp) | — | ✅ | ❌ | 401 Unauthorized (needs token) |
| githubcopilot | — (streamableHttp) | — | ✅ | ❌ | 401 Unauthorized (needs token) |
| sequentialthinking | @modelcontextprotocol/server-sequential-thinking | 2.1.1 | ✅ | ✅ | initialize + tools/list + tools/call(sequentialthinking) all OK |
| context7 | @upstash/context7-mcp | 4.7.0 | ✅ | ✅ | initialize + tools/list OK; resolve-library-id query "wpf" requires libraryName param (server live) |
| powershell | @imrrd/powershell-mcp | 0.9.1 | ✅ | ✅ | initialize + tools/list OK; run_powershell Get-Date → exit_code 0 |
| github | @modelcontextprotocol/server-github | 2025.4.8 | ✅ | ❌ | disabled=true — owner PAT required (`GITHUB_PERSONAL_ACCESS_TOKEN`), not supplied |

Existing servers (bindings, githubcopilot) preserved untouched. GitHub server added disabled until owner supplies a PAT.

## 9. BUG PATCH STATUS

| ID  | Issue | Tab | Status |
| --- | ----- | --- | ------ |
| 1a  | uac_off toggle | BackgroundCfgTab | ✅ Passed |
| 1b  | Newtonsoft.Json.dll dependency | All tabs | ✅ Passed |
| 1c  | actctr_off (Security & Maintenance Notification) | BackgroundCfgTab | 🔴 Fixing — see `08_notification_toggle_spec.md` |
| 2   | Windows Update category items | BackgroundCfgTab | 🔴 Pending |

---

## 10. REFERENCE FILES (Read Before Every Task)

| File | Purpose |
| ---- | ------- |
| `.clinerules\00_project_map.md` | Paths, build commands, bug status |
| `.clinerules\01_boss_mode.md` | AI must do everything, Thai language |
| `.clinerules\02_safe_backup.md` | Backup rules |
| `.clinerules\03_force_clean.md` | Clean build rules |
| `.clinerules\04_version_control.md` | Version bump rules |
| `.clinerules\05_strict_testing.md` | Testing rules |
| `.clinerules\06_impact_privilege.md` | Registry/system impact rules |
| `.clinerules\07_deferred_queue.md` | Queue/apply mechanism (Tab 4) |
| `.clinerules\08_notification_toggle_spec.md` | actctr_off spec |
| `CHANGELOG.md` | Version history |
| `TODO.md` | Pending tasks |
| `docs\architecture.md` | Architecture overview |

---

*End of HANDOFF.md — resume work immediately with Section 8.*

Copy-Item "Portable\1MoreClick.exe" "OUTPUT_READY\Portable\" -Force
Copy-Item "version.json" "OUTPUT_READY\Portable\" -Force
```

### 8.3 Backups Location
- `backups\` — all snapshots
- Naming: `backups\vYYYYMMDD_HHMM\src_snapshot.zip`
- Scripts are path-agnostic (resolve repo root from `$PSScriptRoot` — works on any drive letter after OS reinstall)
- `.\scripts\backup.ps1` — creates snapshot (src\, .clinerules\, scripts\, docs\, version.json, CHANGELOG.md, TODO.md, HANDOFF.md, *.csproj, *.sln, app.manifest). Excludes obj\, bin\, .git\, backups\, OUTPUT_READY\, Portable\ binaries.
- `.\scripts\restore_backup.ps1` — preview mode (default): extracts to temp folder, confirms working tree unchanged. `-Force` overwrites working tree (creates safety backup first).
- **Never delete backups.**
- **A failed backup blocks all edits.**

### 8.4 version.json Reading
```json
{
    "version": "1.6.7",
    "build_number": 78
}
```
- `version`: Semantic version (displayed in title bar)
- `build_number`: Integer, +1 per successful build

### 8.5 Key Rules to Remember
1. **Backup before every edit** (`.\scripts\backup.ps1`)
2. **Force-clean before every build** (delete obj/bin)
3. **0 errors before bumping version**
4. **Bump version ×3** (root + Portable + OUTPUT_READY)
5. **Never touch snapshot.json directly**
6. **DeferredQueue for all Background CFG toggles** (apply on "Apply All" only)
7. **Regression-test uac_off** after any Tab 4 change
8. **STOP after commit** — report files/commit/verify

  - Pipeline log of restore actions
- **DangerBrush tokens:** Need to be defined (not yet in ThemeLibrary).
- **Current state:** Lazarus Pit rescue exists as a RadioButton in BackgroundCfgTab sidebar (Tag="rescue"), but uses standard PillBtn style.

### Naming Conventions

- **PNG banner:** `accent_0{index+1}_{dark|light}.png` (SET1), `{mood}_0{tone+1}.png` (SET2)
- **Backup:** `backups\vYYYYMMDD_HHMM\src_snapshot.zip`
- **Version bump:** ×3 locations (root + Portable + OUTPUT_READY/Portable)
- **Commit:** `type: description` with Files/Reason/Test body

- Fonts embedded as `<Resource>` in csproj.
- Runtime reference: `/1MoreClick;component/Resources/Fonts/#Pixelify Sans`

---

### 4.4 Shadow-Halved Rule
- When a container has `ClipToBounds=False` and content overflows, the `DropShadowEffect` blur radius must be **halved** for the shadow to render correctly on the visible portion.
- Applied to: MoodToneUnionShadow, NeoCard effects.
- NeoCard effect params: `BlurRadius=10, ShadowDepth=3, Opacity=0.3`

1. Build + run `Portable\1MoreClick.exe` to test.
2. If pass → copy to `OUTPUT_READY\Portable\`.
3. Update `CHANGELOG.md` — new entry on top.
4. Update `TODO.md` — tick completed tasks.
5. Commit with Git.

### 3.7 Never Touch (Out of Scope)
- Do NOT create `ui/`, `api/`, `domain/`, `data/`, `utils/` folders (not a web app).
- Do NOT edit `snapshot.json` directly (only via UI or code).
- Do NOT delete files in `backups\`.
- Do NOT edit `OneMoreClick.Core` without build testing.
- Do NOT leave uncommitted working tree across sessions.

### 3.8 Runtime Verify Checklist (leave for owner)
After every build, owner must verify:
- [ ] App launches with UAC prompt
- [ ] All 5 tabs open without error
- [ ] Theme switching (light/dark/system + 4 accents + 4 moods × 4 tones)
- [ ] Banner artwork switches per theme state
- [ ] Terminal block renders correctly
- [ ] START button visible and clickable
- [ ] Background CFG toggles queue (not apply immediately)
- [ ] Apply All writes registry
- [ ] Popups render with correct theme colors
