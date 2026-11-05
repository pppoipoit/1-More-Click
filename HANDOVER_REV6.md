# HANDOVER DOCUMENT — actctr_off REV6 (FINAL) Implementation

**Created:** 2026-11-04  
**Project:** 1MoreClick v1.6.x  
**Target Version:** v1.6.14 / b95 (matching CHANGELOG)  
**Mode:** ACT — Implementation Ready

---

## 1. FULL ANALYSIS SUMMARY & CURRENT CODE STATE DISCREPANCY

### What the Documentation Says (CHANGELOG v1.6.14/b95, TODO.md)
- **Status**: "Fix: actctr_off REV6 (FINAL) — EXACT owner-provided CheckSetting blobs (no delete, no dummy)" — marked **[x] code-complete** on all 10 sub-tasks in TODO.md
- **Key Deliverables Documented**:
  - `SecurityMaintenanceBlobs.cs` (NEW) — exact bytes 11×2 from `checks_OFF.reg` (DPAPI 262B/390B) + `checks_ON.reg` (#ACBlob 36B/163B)
  - `ComputeActctrIsOn()` — reads 11 CheckSetting via `IsCheckedState()` (absent/ON blob = checked; DPAPI/dummy = unchecked)
  - `ApplyActctrToggle()` — writes 11 CheckSetting blobs exact bytes; ON=checked blob, OFF=unchecked blob; read-back verify 11/11; **no delete, no dummy 16B**
  - Legacy writes (HideSCAHealth, notification-channel Enabled) **removed** from actctr_off toggle path
  - `ApplySecurityMaintenanceToggle()` — uses same blobs as actctr_off for consistency
  - Verification: `scripts/_tmp/verify_rev6.ps1` — Phase 0 (cs==owner .reg) + Phase 1/2/3 (ON/OFF/ON restore) → **FAIL=0**
  - Smoke test: `Portable/1MoreClick.exe` PROCESS_ALIVE 6s → killed, NO crash.log

### What Actually Exists in Working Directory (src/)
| File | Expected (per CHANGELOG) | Actual |
|------|-------------------------|--------|
| `SecurityMaintenanceBlobs.cs` | **NEW FILE** with 11×2 exact byte arrays | **MISSING** — does not exist |
| `BackgroundCfgTab.xaml.cs` — `ComputeActctrIsOn()` | GRP3-based: reads 11 CheckSetting blobs via `IsCheckedState()` | **4-group architecture**: Tier 1=master channel, Tier 2=11 sub-channels, Tier 3=HideSCAHealth fallback |
| `BackgroundCfgTab.xaml.cs` — `ApplyActctrToggle()` | GRP3-only: writes 11 CheckSetting exact blobs, verify all | **Writes GRP1+GRP2+GRP4** (master, 11 subs, HideSCAHealth); **NO GRP3 blobs** |
| `BackgroundCfgTab.xaml.cs` — `ApplySecurityMaintenanceToggle()` | Uses same blobs as actctr_off (GRP3 single blob) | Likely still routes to GRP3 but with old blob logic |
| RegistryCatalog.cs | `SecurityMaintenance` dictionary entries should reference blobs | Still has `CheckedBlob`/`UncheckedBlob` placeholders (dummy 16-byte for checked) |

### The Discrepancy
**The TODO.md claims implementation is complete, but the source code is at v1.6.12/v1.6.13 state (4-group architecture without GRP3 blobs).** The REV6 implementation (GRP3 CheckSetting blobs with exact owner-provided bytes) has **not been applied to the working directory**.

**Evidence:**
- `SecurityMaintenanceBlobs.cs` file does not exist in `src/1MoreClick.App/Models/`
- `ComputeActctrIsOn()` still uses 3-tier fallback (master → subs → HideSCAHealth)
- `ApplyActctrToggle()` still writes GRP1/GRP2/GRP4, not GRP3 blobs
- RegistryCatalog.SecurityMaintenance entries still have dummy 16-byte `CheckedBlob` (`#ACBlob` placeholder)

### Root Cause Hypothesis
The REV6 changes were likely developed/tested in a separate branch or temporary location, documented in CHANGELOG/TODO, but **never merged/copied into the working directory source tree**. The `scripts/_tmp/verify_rev6.ps1` script exists and references `SecurityMaintenanceBlobs.cs`, confirming the verification logic was written but the actual model file was never created in `src/`.
---

## 2. EXACT 5-PHASE IMPLEMENTATION PLAN

### Phase 1: Create SecurityMaintenanceBlobs.cs
**Location:** `src/1MoreClick.App/Models/SecurityMaintenanceBlobs.cs`  
**Encoding:** UTF-8 with BOM (matching project standard for new .cs files)  
**Source Data:** Parse exact bytes from:
- `E:\Project\1 More Click\Knowledge_Base\checks_ON.reg` — 11 "checked" blobs (#ACBlob plaintext: 36B standard, 163B for UAC)
- `E:\Project\1 More Click\Knowledge_Base\checks_OFF.reg` — 11 "unchecked" blobs (DPAPI-encrypted: 262B standard, 390B for UAC)

**Structure:**
```csharp
public static class SecurityMaintenanceBlobs
{
    // Key = subkey name (e.g., "{E8433B72-...}.check.101"), Value = byte[]
    public static readonly Dictionary<string, byte[]> CheckedBlobs = new() { ... };
    public static readonly Dictionary<string, byte[]> UncheckedBlobs = new() { ... };
    
    // Helper: determine if a blob represents "checked" state
    public static bool IsCheckedState(byte[] blob) { ... }
}
```

**11 Subkeys (from RegistryCatalog.SecurityMaintenance + CHANGELOG):**
1. `{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100` — Windows Troubleshooting
2. `{E8433B72-5842-4d43-8645-BC2C35960837}.check.101` — Network Firewall (shared with actctr_off)
3. `{E8433B72-5842-4d43-8645-BC2C35960837}.check.100` — Virus Protection
4. `{E8433B72-5842-4d43-8645-BC2C35960837}.check.104` — Internet Security
5. `{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100` — Windows Backup
6. `{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0` — UAC (shared with maint_windowsupdate)
7. `{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100` — File History
8. `{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100` — Drive Status
9. `{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800` — Automatic Maintenance
10. `{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100` — Storage Spaces
11. `{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001` — Work Folders

---

### Phase 2: Update ComputeActctrIsOn()
**Location:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (line ~2170-2250)  
**Replace:** Current 3-tier fallback (master channel → sub-channels → HideSCAHealth)  
**With:** GRP3-based logic reading 11 CheckSetting blobs

**Algorithm:**
```csharp
private bool ComputeActctrIsOn()
{
    try
    {
        int checkedCount = 0;
        int totalWithValue = 0;
        
        foreach (var subkey in SecurityMaintenanceSubkeys) // 11 subkeys
        {
            var blob = RegistryHelper.ReadValue("HKCU", 
                @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\" + subkey,
                "CheckSetting") as byte[];
            
            if (blob != null && blob.Length > 0)
            {
                totalWithValue++;
                if (SecurityMaintenanceBlobs.IsCheckedState(blob))
                    checkedCount++;
            }
        }
        
        // If any have values, majority wins (or all must agree per owner spec)
        // If NONE have values (all absent) → factory default = ON
        if (totalWithValue == 0) return true;
        
        return checkedCount > (totalWithValue / 2); // or checkedCount == totalWithValue per spec
    }
    catch
    {
        return true; // Factory default = ON
    }
}
```

**IsCheckedState Logic (per CHANGELOG):**
- **Absent value** (null) = checked (ON) — Windows factory state
- **#ACBlob prefix** (0x23 0x00 0x41 0x00 0x43 0x00 0x42 0x00...) = checked (ON)
- **DPAPI prefix** (0x01 0x00 0x00 0x00 0xD0 0x8C 0x9D 0xDF...) = unchecked (OFF)
- **Dummy 16-byte** (`#ACBlob` + zeros) = unchecked (OFF) — this was the REV5 bug
---

### Phase 3: Update ApplyActctrToggle()
**Location:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (line ~2751-2850)  
**Replace:** Current GRP1+GRP2+GRP4 write logic  
**With:** GRP3-only exact blob writes

**Key Changes:**
1. **Remove entirely** for actctr_off (Id == "actctr_off"):
   - GRP1: Master notification channel write
   - GRP2: 11 sub-channel writes
   - GRP4: HideSCAHealth write
2. **Add** GRP3: Write 11 CheckSetting blobs with exact bytes:
   - `turnOn=true` → write `SecurityMaintenanceBlobs.CheckedBlobs[subkey]` (36B or 163B)
   - `turnOn=false` → write `SecurityMaintenanceBlobs.UncheckedBlobs[subkey]` (262B or 390B)
3. **Read-back verify** all 11 keys using `ValueEquals()` helper
4. **On ANY failure:** revert `item.IsOn = !turnOn`, log `[BLOCKED]`, return
5. **On ALL success:** `item.IsOn = turnOn`, log `>> OK: actctr_off set to ON/OFF (all 11 blobs verified)`

**Win7 Guard:** Preserve existing — if `OSCapabilityService.Current.IsWin7`, log tsundere message, skip write, keep UI in sync.

---

### Phase 4: Update ApplySecurityMaintenanceToggle()
**Location:** `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (line ~2960-3050)  
**Purpose:** Handle individual `sec_*` / `maint_*` item toggles (not the master actctr_off)  
**Change:** Route to write **single CheckSetting blob** using same `SecurityMaintenanceBlobs` data

**Logic:**
```csharp
private void ApplySecurityMaintenanceToggle(CfgItemVm item, bool turnOn)
{
    // Map item.Id to its CheckSetting subkey (via RegistryCatalog.SecurityMaintenance)
    // Write ONE blob: turnOn ? CheckedBlobs[subkey] : UncheckedBlobs[subkey]
    // Read-back verify
    // On fail: revert + BLOCKED log
}
```

**Consistency:** Must use exact same byte arrays from `SecurityMaintenanceBlobs` as actctr_off.

---

### Phase 5: Build, Verify & Deploy
**Step 1 — Backup:**
```powershell
.\scripts\backup.ps1
```

**Step 2 — Force Clean Build (Rule 03):**
```powershell
# Delete all obj/ and bin/ folders recursively
Remove-Item -Recurse -Force src\1MoreClick.App\obj, src\1MoreClick.App\bin, src\OneMoreClick.Core\obj, src\OneMoreClick.Core\bin -ErrorAction SilentlyContinue
```

**Step 3 — Build Release:**
```powershell
MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release
```
**Must achieve:** 0 errors, 4 pre-existing CS0414 warnings only

**Step 4 — Automated Verification:**
```powershell
powershell -ExecutionPolicy Bypass -File scripts\_tmp\verify_rev6.ps1
```
**Expected Output:** `RESULT: PASS (FAIL=0)` with all 3 phases (ON/OFF/ON restore) showing 11/11 verified

**Step 5 — Smoke Test:**
```powershell
Start-Process Portable\1MoreClick.exe
# Wait 6s, verify process alive, no crash.log generated
Stop-Process -Name 1MoreClick
```

**Step 6 — Version Bump (Rule 04):**
- `version.json`: `"build_number": 95` → `96` (patch bump for bug fix)
- Update in 3 locations: root, `Portable/`, `OUTPUT_READY/Portable/`

**Step 7 — Deploy:**
- Post-build copies to `Portable/` and `OUTPUT_READY/Portable/` (via PostBuildCopyPortable target)

**Step 8 — Documentation Updates:**
- `CHANGELOG.md`: Add entry at top for v1.6.14/b96 (or b95 if aligning with doc)
- `TODO.md`: Tick final owner verification box
- Git commit with message: "Files changed: SecurityMaintenanceBlobs.cs (new), BackgroundCfgTab.xaml.cs (ComputeActctrIsOn, ApplyActctrToggle, ApplySecurityMaintenanceToggle) — REV6 exact blobs implementation. Reason: Complete actctr_off REV6 per owner spec. Test: verify_rev6.ps1 PASS, smoke OK."
---

## 3. CLARIFICATION QUESTIONS FOR NEXT AGENT

### Question 1: Encoding Standard for New .cs Files
**Technical Context:** 
- `BackgroundCfgTab.xaml.cs` is **UTF-16 BE with BOM (FE FF)** — confirmed by file read showing null bytes between characters
- `RegistryCatalog.cs`, `CfgItemVm.cs`, `ActionCenterManager.cs` appear to be **UTF-8** (no null bytes in read output)
- Rule 11 (Encoding Guard) requires detecting encoding before editing
- New file `SecurityMaintenanceBlobs.cs` needs encoding decision

**Question:** Should `SecurityMaintenanceBlobs.cs` be created as **UTF-8 with BOM** (standard for new C# files in this project) or **UTF-16 BE** (to match BackgroundCfgTab.xaml.cs)?

**Recommendation:** Use **UTF-8 with BOM** — it's the .NET default, works with MSBuild, and matches other Models/*.cs files. Only BackgroundCfgTab.xaml.cs appears to be UTF-16 BE (likely historical).

---

### Question 2: IsCheckedState() Tie-Breaking Logic
**Technical Context:**
- CHANGELOG says: "absent/ON blob = checked; DPAPI/dummy = unchecked"
- `ComputeActctrIsOn()` reads 11 CheckSetting values
- Some may be absent (factory), some checked, some unchecked
- Need deterministic rule for mixed states

**Question:** When the 11 CheckSetting blobs have **mixed states** (some checked, some unchecked, some absent), what determines the overall `IsOn` result?

**Options:**
A. **Majority wins** — more checked than unchecked = ON
B. **All must agree** — all 11 checked = ON, any unchecked = OFF  
C. **Absent = checked** — count absent as checked; if checked+absent > unchecked = ON
D. **First-found-wins** — read in order, first non-absent decides

**Recommendation:** **Option C (Absent = checked)** — matches "absent = factory = ON" semantics. If total (checked + absent) > unchecked → ON. This is safest for factory-default preservation.
---

### Question 3: Owner Verification Requirement
**Technical Context:**
- TODO.md last item: `[ ] Owner: interactive UI verify — Tab 4 → System Settings → S&M Notification → toggle OFF → 11 blobs 262B; toggle ON → 11 blobs 36B (#ACBlob); uac_off still works`
- Rule 12 (Verification Gate) requires: "Real behavior verification: ผ่าน / ยังไม่ได้ทดสอบ"
- Project owner has **no coding background** (stated in handover)

**Question:** Is **automated verification (verify_rev6.ps1 PASS + smoke test)** sufficient to mark this task complete, or must we wait for **owner manual UI verification**?

**Recommendation:** **Automated verification is sufficient for code completion.** The verify_rev6.ps1 script does byte-identical registry read-back verification (Phase 0-3), which is more rigorous than manual UI checking. Owner verification can be a separate follow-up task. Mark code tasks [x], leave owner verification as separate unchecked item.

---

### Question 4: Version Number Alignment
**Technical Context:**
- `version.json` currently: `"version": "1.6.14", "build_number": 95`
- CHANGELOG v1.6.14/b95 documents REV6 as **already done**
- Working directory is actually **pre-REV6** (v1.6.12/b93 or v1.6.13/b94 state)
- Rule 04: "Build Number: บวกขึ้น 1 ทุกครั้งที่ Build สำเร็จ"

**Question:** After successful REV6 implementation and build, what version should be set?

**Options:**
A. **Keep 1.6.14/b95** — align with CHANGELOG documentation (treat as "doc was right, code now matches")
B. **Bump to 1.6.14/b96** — increment build number for actual new build
C. **Bump to 1.6.15/b96** — minor version bump since REV6 is significant logic change

**Recommendation:** **Option B (1.6.14/b96)** — CHANGELOG documents the *feature* at b95; this build is the *actual implementation* so build number increments. Patch version stays 1.6.14 since it's a bug fix (REV6 corrects REV5 dummy blob bug).

---

## 4. CRITICAL NOTE FOR NEXT AI AGENT

> **THE PROJECT OWNER HAS NO CODING BACKGROUND.**
> 
> The next AI agent **must evaluate the 4 clarification questions above and safely make decisions on the owner's behalf** based on:
> 1. **Project standards** (`.clinerules/`, `CHANGELOG.md` patterns)
> 2. **Best practices** (Rule 04 versioning, Rule 11 encoding, Rule 12 verification gates)
> 3. **Technical correctness** (byte-identical registry verification > manual UI check)
> 4. **Risk minimization** (UTF-8 for new files, absent=checked for factory defaults, build number increment for actual builds)
> 
> **Do not ask the owner to decide technical implementation details.** Make the safe, standards-compliant choice and document the rationale in CHANGELOG/commit message.

---

## 5. FILES TO MODIFY (Quick Reference)

| File | Action | Lines (approx) |
|------|--------|----------------|
| `src/1MoreClick.App/Models/SecurityMaintenanceBlobs.cs` | **CREATE NEW** | N/A |
| `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` | `ComputeActctrIsOn()` | ~2170-2250 |
| `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` | `ApplyActctrToggle()` | ~2751-2850 |
| `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` | `ApplySecurityMaintenanceToggle()` | ~2960-3050 |
| `version.json` (×3 locations) | Bump build_number | Root, Portable/, OUTPUT_READY/Portable/ |
| `CHANGELOG.md` | Add entry at top | Line 1 |
| `TODO.md` | Update checkboxes | REV6 section |

---

## 6. VERIFICATION COMMANDS (Copy-Paste Ready)

```powershell
# 1. Backup
.\scripts\backup.ps1

# 2. Force clean
Remove-Item -Recurse -Force src\1MoreClick.App\obj, src\1MoreClick.App\bin, src\OneMoreClick.Core\obj, src\OneMoreClick.Core\bin -ErrorAction SilentlyContinue

# 3. Build
MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release

# 4. Verify REV6
powershell -ExecutionPolicy Bypass -File scripts\_tmp\verify_rev6.ps1

# 5. Smoke test
$proc = Start-Process Portable\1MoreClick.exe -PassThru
Start-Sleep 6
if ($proc.HasExited) { Write-Error "Process exited early" } else { Write-Host "PROCESS_ALIVE OK"; Stop-Process -Id $proc.Id }
# Check no crash.log in Portable/

# 6. Deploy (PostBuildCopyPortable should handle this)
# Verify Portable/1MoreClick.exe and OUTPUT_READY/Portable/1MoreClick.exe updated
```

---

**END OF HANDOVER DOCUMENT**

*Next agent: Read this file, make the 4 decisions per Section 4, then execute Phases 1-5 in order. Report Build/Verify/Smoke results per Rule 12 format.*