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

> **Semantic note:** this is a *tweak-disable* utility. For most rows, "toggle ON" writes the **tweak** value (block/no-auto value), not a friendly "enable". Example: `wu_os` ON writes `NoAutoUpdate=1` (OS auto-update **blocked**).

---

## 1. Master table - 8 WU items (SUPERCOMBO manual toggles)

These exact 8 rows are what the **SUPERCOMBO manual toggles** edit, what **Paradise7** forces to ON, and what **DeadEnd** forces to OFF.

| Preset (item) | Registry Path | Value Name | Type | ON | OFF | Default | ACL-Bypass |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `wu_service` | `HKLM\SYSTEM\CurrentControlSet\Services\wuauserv` | `Start` | DWORD | `3` | `4` | `4` | **Yes** — SYSTEM `Services\*` key |
| `wu_uso` | `HKLM\SYSTEM\CurrentControlSet\Services\UsoSvc` | `Start` | DWORD | `2` | `4` | `4` | **Yes** — SYSTEM `Services\*` key |
| `wu_medic` | `HKLM\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc` | `Start` | DWORD | `3` | `4` | `4` | **Yes** — SYSTEM `Services\*` key |
| `wu_os` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` | `NoAutoUpdate` | DWORD | `1` | `0` | `0` | no |
| `wu_latest` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `IsContinuousInnovationOptedIn` | DWORD | `1` | `0` | `0` | no |
| `wu_msprod` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `AllowMUUpdateService` | DWORD | `1` | `0` | `0` | no |
| `wu_driver` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | `ExcludeWUDriversInQualityUpdate` | DWORD | `0` | `1` | `1` | no |
| `wu_store` | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore` | `AutoDownload` | DWORD | `4` | `2` | `2` | no |

> **(fixed)** ACL-bypass column added. The three `Services\*` rows (`wu_service`,
> `wu_uso`, `wu_medic`) are ACL-locked on win10/win11 → routed through
> `RegistryHelper.WriteValueWithAclBypass` (`IsWuServiceItem`). The other 5 write plain.
> `ON` = `item.OnValue`; `OFF` = `item.DefaultValue` (`GetValueToApply`).

> - `ON` = value written when that item's toggle is ON.
> - `OFF` = value written when the toggle is OFF (Windows factory default).
> - `Default` = factory/initial value (the OFF write target).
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
| `wu_os` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` | `NoAutoUpdate` | `1` |
| `wu_latest` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `IsContinuousInnovationOptedIn` | `1` |
| `wu_driver` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | `ExcludeWUDriversInQualityUpdate` | `0` |
| `wu_msprod` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `AllowMUUpdateService` | `1` |
| `wu_store` | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore` | `AutoDownload` | `4` |
---

## 4. DeadEnd - all 8 **OFF** (complete paths + values)

> DeadEnd writes the Windows factory `DefaultValue` for every item. `wu_os` OFF -> `NoAutoUpdate=0` (AutoUpdate re-enabled / normal).

| Item | Registry Path | Value Name | DWORD |
| --- | --- | --- | --- |
| `wu_service` | `HKLM\SYSTEM\CurrentControlSet\Services\wuauserv` | `Start` | `4` |
| `wu_uso` | `HKLM\SYSTEM\CurrentControlSet\Services\UsoSvc` | `Start` | `4` |
| `wu_medic` | `HKLM\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc` | `Start` | `4` |
| `wu_os` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` | `NoAutoUpdate` | `0` |
| `wu_latest` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `IsContinuousInnovationOptedIn` | `0` |
| `wu_driver` | `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | `ExcludeWUDriversInQualityUpdate` | `1` |
| `wu_msprod` | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` | `AllowMUUpdateService` | `0` |
| `wu_store` | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore` | `AutoDownload` | `2` |
---

## 5. SUPERCOMBO manual toggles

Identical rows to section 1 — meaning is exactly the master-table 8 items.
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

### Items blocked by Tamper Protection
`IsDefenderSelfDefenseItem(item)` covers `security` category || `tamper_off` || `ValueName=="TamperProtection"` || `defender` category. These deny writes even for admin while TP is on; the app shows:
> `BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.`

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
