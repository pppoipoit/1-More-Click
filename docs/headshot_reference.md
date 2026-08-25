# HEADSHOT / SUPERCOMBO - Registry Reference Table

> Generated from source of truth:
> - `src/1MoreClick.App/Models/RegistryCatalog.cs`
> - `src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs` (macro mapping: `ComputeMacroStates`, `GetValueToApply`, `ReverseMapMacroState`)
>
> 1More Click v0.5 · BackgroundCfgTab (Tab 3) · **Windows Update** category / HEADSHOT presets / SUPERCOMBO manual toggles
---

## 0. Value semantics

All 8 WU items are **DWORD** type (32-bit). The written value is governed by `GetValueToApply(item, turnOn)`:

| State | Value written |
| ----- | ------------- |
| **ON** | `item.OnValue ?? item.CfgValue` |
| **OFF** | `item.DefaultValue` |

The ON/OFF state is read back with `ComputeIsOn`: `current == OnValue` means ON; when the registry value is **missing**, `MissingMeansOn` decides.

> **Semantic note:** for each row, "toggle ON" writes the *feature-enabled* value (`item.OnValue`); "toggle OFF" writes `item.DefaultValue`. **(fixed) `wu_os` semantics inverted:** ON writes `NoAutoUpdate=0` (OS auto-update **enabled**, also the Microsoft factory) and OFF writes `NoAutoUpdate=1` (**blocked**). Rows with `MissingMeansOn=true` (`wu_service`, `wu_uso`, `wu_medic`, `wu_os`, `wu_driver`, `wu_store`) read as **ON** when the registry value is absent.

---

## 1. Master table - 8 WU items (SUPERCOMBO manual toggles)

These exact 8 rows are what the **SUPERCOMBO manual toggles** edit, what **Paradise7** forces to ON, and what **DeadEnd** forces to OFF.

| Preset (item) | Registry Path | Value Name | Type | ON | OFF | Default | ACL-Bypass | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `wu_service` | `HKLM\SYSTEM\CurrentControlSet\Services\wuauserv` | `Start` | DWORD | `3` | `4` | `4` | **Yes** — SYSTEM `Services\*` key |
| `wu_uso` | `HKLM\SYSTEM\CurrentControlSet\Services\UsoSvc` | `Start` | DWORD | `2` | `4` | `4` | **Yes** — SYSTEM `Services\*` key |
| `wu_medic` | `HKLM\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc` | `Start` | DWORD | `3` | `4` | `4` | **Yes** — SYSTEM `Services\*` key |
| `wu_os` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` | `NoAutoUpdate` | DWORD | `0` | `1` | `1` | no | **(fixed)** |
| `wu_latest` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `IsContinuousInnovationOptedIn` | DWORD | `1` | `0` | `0` | no |
| `wu_msprod` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `AllowMUUpdateService` | DWORD | `1` | `0` | `0` | no |
| `wu_driver` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | `ExcludeWUDriversInQualityUpdate` | DWORD | `0` | `1` | `1` | no |
| `wu_store` | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore` | `AutoDownload` | DWORD | `4` | `2` | `2` | no |

> **(fixed)** ACL-bypass column added. The three `Services\*` rows (`wu_service`,
> `wu_uso`, `wu_medic`) are ACL-locked on win10/win11 → routed through
> `RegistryHelper.WriteValueWithAclBypass` (`IsWuServiceItem`). The other 5 write plain.
> `ON` = `item.OnValue`; `OFF` = `item.DefaultValue` (`GetValueToApply`).

> - `ON` = value written when that item's toggle is ON.
> - `OFF` = value written when the toggle is OFF (`item.DefaultValue`; for `wu_os` this is `NoAutoUpdate=1` = updates blocked, **not** the Microsoft factory).
> - `Default` = the `DefaultValue` column (the OFF write target).
> - **(fixed)** `wu_os` ON/OFF swapped + `MissingMeansOn=true`: ON = `NoAutoUpdate=0`/absent (updates enabled), OFF = `NoAutoUpdate=1` (blocked).
---

## 2. HEADSHOT preset buttons -> which items they drive

Engine rule: `engine = (OS || Driver) && !DeadEnd`

| HEADSHOT card | Tag | Items it drives in normal mode |
| --- | --- | --- |
| DeadEnd | `deadEnd` | forces **all 8 to OFF** (master override) |
| OS Update | `os` | `wu_os`, `wu_latest`, `wu_msprod` + engine items (`wu_service`, `wu_uso`, `wu_medic`) |
| Driver Update | `driver` | `wu_driver` + engine items (`wu_service`, `wu_uso`, `wu_medic`) |
| Microsoft Store | `store` | `wu_store` |
| Paradise7 | `paradise7` | **all 8 to ON** + locks board |

Normal-mode desired states (`ComputeMacroStates`):

| Item | desired | derived-from |
| --- | --- | --- |
| `wu_service`, `wu_uso`, `wu_medic` | `engine` | `(OS || Driver) && !DeadEnd` |
| `wu_os`, `wu_latest`, `wu_msprod` | `MACRO.OS` | the "OS Update" head |
| `wu_driver` | `MACRO.Driver` | the "Driver Update" head |
| `wu_store` | `MACRO.Store` | the "Store" head |

> DeadEnd ON forces all 8 to false **after** the mapping - i.e. DeadEnd overrides OS/Driver/Store heads.
---

## 3. Paradise7 - all 8 **ON** (complete paths + values)

| Item | Registry Path | Value Name | DWORD |
| --- | --- | --- | --- |
| `wu_service` | `HKLM\SYSTEM\CurrentControlSet\Services\wuauserv` | `Start` | `3` |
| `wu_uso` | `HKLM\SYSTEM\CurrentControlSet\Services\UsoSvc` | `Start` | `2` |
| `wu_medic` | `HKLM\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc` | `Start` | `3` |
| `wu_os` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` | `NoAutoUpdate` | `0` |
| `wu_latest` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `IsContinuousInnovationOptedIn` | `1` |
| `wu_driver` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | `ExcludeWUDriversInQualityUpdate` | `0` |
| `wu_msprod` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `AllowMUUpdateService` | `1` |
| `wu_store` | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore` | `AutoDownload` | `4` |
---

## 4. DeadEnd - all 8 **OFF** (complete paths + values)

> DeadEnd writes `item.DefaultValue` for every item. `wu_os` OFF -> `NoAutoUpdate=1` (OS auto-update **blocked**).

| Item | Registry Path | Value Name | DWORD |
| --- | --- | --- | --- |
| `wu_service` | `HKLM\SYSTEM\CurrentControlSet\Services\wuauserv` | `Start` | `4` |
| `wu_uso` | `HKLM\SYSTEM\CurrentControlSet\Services\UsoSvc` | `Start` | `4` |
| `wu_medic` | `HKLM\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc` | `Start` | `4` |
| `wu_os` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` | `NoAutoUpdate` | `1` |
| `wu_latest` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `IsContinuousInnovationOptedIn` | `0` |
| `wu_driver` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | `ExcludeWUDriversInQualityUpdate` | `1` |
| `wu_msprod` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `AllowMUUpdateService` | `0` |
| `wu_store` | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore` | `AutoDownload` | `2` |
---

## 5. SUPERCOMBO manual toggles

Identical rows to section 1 — meaning is exactly the master-table 8 items.
**(fixed)** `wu_os` ON=`0`, OFF=`1`, `wu_store`/`wu_driver`/`wu_os` absent = ON (`MissingMeansOn=true`).
**Deferred apply:** toggles only queue an in-memory pending change; the actual
registry write happens only when **Apply All** is pressed (`ApplyAll_Click`).
Hand-flipping any SUPERCOMBO toggle triggers `ReverseMapMacroState()` so the HEADSHOT cards show a live "Custom" state.
---

## 6. Summary - exclusivity / ACL bypass / Tamper Protection

### Mutually exclusive
- **`_paradise7Extreme` vs `_deadEndExtreme`** - the two "extreme" modes are **mutually exclusive**. When EITHER is active, the non-extreme heads (`os`/`driver`/`store`) lock (grayed out, `IsChecked` forced `false`).
- **DeadEnd** is a master override: it forces all 8 items OFF regardless of OS/Driver/Store (overrides the normal macro ON).
- **OS / Driver / Store** are *not* exclusive - they combine additively. `engine=(OS || Driver)` fans the service/medic/uso trio ON; toggling Driver then Store keeps Driver items ON while adding Store.

### Items requiring ACL bypass (take-ownership -> grant Admins FullControl -> retry)
`WriteValueWithAclBypass` is used when `IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security"`:

| Item | reason |
| --- | --- |
| `wu_service`, `wu_uso`, `wu_medic` | SYSTEM service keys (`...\Services\*`) are **ACL-locked** on win10/win11 |
| `sec_tamper` | `RequiresAclBypass=true` (HKLM Defender `Features\TamperProtection`) |
| `sec_defender`, `sec_smartscreen` | whole `security` category routes through the bypass |
| `sec_devencrypt` | B-3 P7: now `system` category but keeps `RequiresAclBypass=true` — same ACL-bypass write path as before the move |

### Items blocked by Tamper Protection
`IsDefenderSelfDefenseItem(item)` covers `security` category || `tamper_off` || `ValueName=="TamperProtection"` || `defender` category. These deny writes even for admin while TP is on; the app shows:
> `BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.`

---

## 7. B-3 Phase 3 — Windows Security full catalog (security category)

> Added in **v1.4.0 build 17**. Convention identical to the rest of the app:
> **ON = feature enabled** (`OnValue`), **OFF = feature disabled** (`DefaultValue`).
> All writes route through `WriteValueWithAclBypass` (whole `security` category) +
> per-item try/catch + `[VERIFY]` re-read. APPLY ALL order:
> `[ORDER] security batch sequenced: tamper first` → tamper_off → win_defender → rtp → rest.

| # | Item | Registry Path | Value | Type | ON | OFF | Missing |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `win_defender` (master) | `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender` | `DisableAntiSpyware` | DWORD | `1`* | `0` | = ON |
| 2 | `sec_rtp` | `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection` | `DisableRealtimeMonitoring` | DWORD | `0` | `1` | = ON |
| 3 | `sec_tamper` | `HKLM\...\Windows Defender\Features` | `TamperProtection` | DWORD | existing | existing | — |
| 4 | `sec_devdrive` | `fsutil devdrv setFsFilterPolicy <vol> default \| detachable` | command-type | WORKING toggle on build >= 22631 (ON = default/AV attached) | OFF = detachable/performance mode; grayed ONLY below build 22631 | — |
| 5 | `sec_cloudprot` | `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\SpyNet` | `SpynetReporting` | DWORD | `2` | `0` | = ON |
| 6 | `sec_samplesubmit` | `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\SpyNet` | `SubmitSamplesConsent` | DWORD | `1` | `2` | = ON |
| 7 | `ss_defender` / `sec_ss_defender` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\System` | `EnableSmartScreen` | DWORD | `1` | `0` | = ON |
| 8 | `sec_ss_edge` | `HKLM\SOFTWARE\Policies\Microsoft\Edge` | `SmartScreenEnabled` | REG_SZ | `"1"` | `"0"` | = ON |
| 9 | `sec_ss_store` | `HKLM\...\CurrentVersion\AppHost` | `EnableWebContentEvaluation` | DWORD | `1` | `0` | = ON |
| 10 | `sec_pua` | `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender` | `PUAProtection` | DWORD | `1` | `0` | = ON |
| 11 | `sec_exclusion` | command-type | Add/Remove-MpPreference per drive | — | add ready Fixed/Removable drives | remove ONLY our saved list | — |

### Corrections vs original task spec — **(fixed)** against Microsoft Learn
- **RTP path:** `DisableRealtimeMonitoring` lives under
  `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection`
  (the spec's non-policies path was wrong). OFF additionally runs
  `Set-MpPreference -DisableRealtimeMonitoring $true`; durability check waits 3s and re-reads —
  if reverted by self-defense → BLOCKED "RTP self-defense reverted the change. Requires Tamper Protection OFF first."
- **MAPS:** `SpynetReporting`: `0`=off, `1`=basic MAPS, `2`=advanced MAPS. Spec said ON=`1`;
  corrected to ON=`2` (full cloud-delivered protection).
- **Sample submission:** `SubmitSamplesConsent`: `1`=send safe samples automatically (MS default),
  `2`=never send. Spec's "1=on 2=off" confirmed correct with those meanings.

### Dev Drive gating — B-3 P7 R3 (working toggle)
Dev Drive Protection is a **WORKING toggle** on Windows 11 23H2+ (**OS build ≥ 22631**,
real build read from `HKLM\...\CurrentVersion\CurrentBuildNumber`). The OS control
surface is `fsutil devdrv` (documented; no supported registry toggle exists):
- ON  → `fsutil devdrv setFsFilterPolicy <vol> default` (AV filters attached)
- OFF → `fsutil devdrv setFsFilterPolicy <vol> detachable` (performance mode)
Writes reuse the existing command path (same as `sec_exclusion`); any denied or
unsupported write is classified truthfully via `ClassifyWriteFailure` and shows the
BLOCKED chip — no fake OK, no silent gray. Below build 22631 the row renders
grayed "not supported on this OS".

### Device Encryption — moved to System Settings (B-3 P7 R1)
`sec_devencrypt` now lives in the **System Settings category** so Windows Security
renders exactly the **11 KB rows** above. Id/key/snapshot unchanged
(`PreventDeviceEncryption`, ON = encryption disabled), SysDef/OriDef/Export/Import
coverage unchanged, write still routed through `RequiresAclBypass=true`.

### Defender master lock (A1) + runtime verification (A2)
- `win_defender` OFF queues all security sub-items OFF and locks/grays them (extreme-mode render path);
  ON unlocks with sub states preserved; permanent disable detected on load renders locked.
- After a disable write, engine liveness is checked (process `MsMpEng`, service `WinDefend`).
  Engine still running → BLOCKED: *"Defender engine still active (MsMpEng running). Registry disable ignored on this build. TP must be OFF; reboot may be required."*
  Log line: `[VERIFY-RUNTIME] win_defender: process=<alive/dead>`.

> **Informational (A4):** Microsoft documents that the `DisableAntiSpyware` policy is
> **deprecated and ignored on modern Win10/11 client builds** (Defender may flip itself back
> into passive or active mode). A successful registry write therefore does NOT guarantee the
> engine stopped — hence the runtime verification above. Additionally, **Smart App Control**
> (Win11 22H2+) is a separate security system not controlled by this app; it must be managed
> in the Windows Security UI. This app makes no changes to it.

| Item | Category | ON | OFF | ACL-Bypass | Blocked-while-TP |
| --- | --- | --- | --- | --- | --- |
| `defender_off` | defender | `1` | `0` | no | yes |
| `tamper_off` | defender | `4` | `0` | no | yes |
| `smartscreen_off` | defender | `0` | `1` | no | yes |
| `enc_off` | defender | `1` | `0` | no | yes |
| `sec_defender` | security | `0` | `1` | **Yes** (cat=security) | yes |
| `sec_tamper` | security | `5` | `0` | **Yes** (RequiresAclBypass) | yes |
| `sec_smartscreen` | security | `Warn` (STRING) | `Off` (STRING) | **Yes** (cat=security) | yes |

> **(fixed)** ACL-bypass column added + ON/OFF per catalog. The **`defender`** category rows
> (`defender_off` / `tamper_off` / `smartscreen_off` / `enc_off`) are Tamper-**blocked but
> NOT ACL-bypass routed** — only the **`security`** category (`sec_defender` / `sec_tamper` /
> `sec_smartscreen`) **and** `RequiresAclBypass` (= `sec_tamper`) plus `IsWuServiceItem` items
> go through `WriteValueWithAclBypass`. `IsDefenderSelfDefenseItem(sec_tamper)` = any
> `security` category || `tamper_off` || `ValueName=="TamperProtection"` || `defender` category.

> The WU 8 items (`wu_*`) are **not** Tamper-blocked (they are system/Service policy keys).
> Only the Defender / Security category rows are Tamper-blocked.

---
_Source: RegistryCatalog.cs + BackgroundCfgTab.xaml.cs - generated 2026-08-23_
