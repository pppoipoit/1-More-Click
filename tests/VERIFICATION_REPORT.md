# Security & Maintenance Registry Key Verification Report

## Summary

**Date**: 2026-08-09  
**Task**: Verify registry keys for Security & Maintenance checkboxes  
**Status**: Round-trip write/read verified - **UI reflection verification PENDING**

---

## Step 1: Automated Round-Trip Verification ✅

All 12 registry keys (1 main + 11 sub-keys) successfully passed write/read round-trip testing.

### Main Key
| Checkbox Item | Registry Path | Value Name | Write/Read Verified |
|---|---|---|---|
| Security & Maintenance (main) | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance` | `Enabled` | ✅ YES |

### Sub-Keys (11 items)
| Checkbox Item | Registry Path | Value Name | Write/Read Verified |
|---|---|---|---|
| Internet Security | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Internet Security` | `Enabled` | ✅ YES |
| Network Firewall | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Network Firewall` | `Enabled` | ✅ YES |
| User Account Control | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\User Account Control` | `Enabled` | ✅ YES |
| Virus Protection | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Virus Protection` | `Enabled` | ✅ YES |
| Windows Backup | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Windows Backup` | `Enabled` | ✅ YES |
| Automatic Maintenance | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Automatic Maintenance` | `Enabled` | ✅ YES |
| Drive Status | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Drive Status` | `Enabled` | ✅ YES |
| Windows Troubleshooting | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Windows Troubleshooting` | `Enabled` | ✅ YES |
| File History | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\File History` | `Enabled` | ✅ YES |
| Storage Spaces | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Storage Spaces` | `Enabled` | ✅ YES |
| Work Folders | `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance\Work Folders` | `Enabled` | ✅ YES |

**Result**: All keys accept DWORD values (0 or 1) and read back correctly.

---

## Step 2: Manual UI Reflection Verification ❌ PENDING

**CRITICAL**: The automated test only confirms that registry writes work. It does **NOT** confirm that the Control Panel UI actually reflects these changes.

### Required Manual Verification Steps

For **EACH** of the 11 checkbox items, you must perform this full verification:

#### For "Network Firewall" (Example):

1. **Prepare baseline**
   - Open Control Panel → Security and Maintenance
   - Note: Is "Network firewall" currently CHECKED or UNCHECKED?
   - Close the dialog completely

2. **Capture with Process Monitor**
   - Open Process Monitor (procmon.exe)
   - Filter: `Operation = RegSetValue`
   - Open Control Panel → Change Security and Maintenance settings
   - **Manually UNCHECK "Network firewall"**
   - Click OK
   - **Record ALL RegSetValue events** that fired (there may be multiple)
   - Close the dialog

3. **Restore original state**
   - Reopen "Change Security and Maintenance settings"
   - Re-CHECK "Network firewall" to restore original state
   - Close the dialog completely

4. **Test candidate key**
   - Using regedit or PowerShell, write `Enabled = 0` (unchecked) to ONLY this one candidate key:
     ```
     HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security\Network Firewall
     ```
   - Close regedit/PowerShell

5. **Verify UI reflection**
   - Reopen "Change Security and Maintenance settings"
   - **Question**: Does "Network firewall" show as UNCHECKED now?
     - **YES** → This is the REAL controlling key ✅
     - **NO** → This was a decoy/side-effect write, discard it ❌

6. **Restore and repeat**
   - Re-check "Network firewall" to restore
   - Close dialog
   - Repeat for next item

### Verification Checklist Template

Copy this table and fill in the "UI Verified" column after manual testing:

| Checkbox Item | Registry Path | Value Name | Write/Read OK | UI Verified? | Controlling Key? |
|---|---|---|---|---|---|
| Internet security settings | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Network firewall | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| User Account Control | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Virus protection | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Windows Backup | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Automatic Maintenance | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Drive status | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Windows Troubleshooting | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| File History | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Storage Spaces | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |
| Work Folders | (see full path above) | Enabled | ✅ | [ ] YES / [ ] NO | [ ] YES / [ ] NO |

---

## Step 3: Alternative Candidate Paths to Test

If none of the 11 sub-keys show UI reflection, you should also test these alternative locations:

### Alternative Path 1: Direct Security/Maintenance Keys
```
HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Security
HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Maintenance
```
- Test writing `Enabled = 0` directly to the parent Security or Maintenance key (not sub-items)

### Alternative Path 2: Toast Activator Store
```
HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\ActivatorStore
```

### Alternative Path 3: Action Center Settings
```
HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\QuickActions
```

---

## Current Implementation Status

The current code in `BackgroundCfgTab.xaml.cs` (lines 392-449) writes to:
- 1 main key: `Enabled`
- 11 sub-keys: each with `Enabled`

**This implementation is UNVERIFIED** until manual UI reflection testing is complete.

---

## Next Actions Required

1. **IMMEDIATE**: Perform manual UI verification for all 11 items using the checklist above
2. **Document**: Record which keys actually control the checkboxes (NOT just write/read)
3. **Update**: Once verified, update `BackgroundCfgTab.xaml.cs` to only write to confirmed controlling keys
4. **Test**: Re-run `verify_security_maintenance_keys.ps1` after changes

---

## Process Monitor Filter Setup

To capture the correct events:
1. Open Process Monitor
2. Filter → Filter...
3. Filter Name: `RegSetValue`
4. Filter Action: `Include`
5. Click OK
6. Reproduce the checkbox toggle in Control Panel
7. Export the events

**Expected**: When unchecking "Network firewall", you should see RegSetValue events. Document every one.

---

## Important Notes

- **Decoy writes**: Some registry keys may be written as side-effects but don't actually control the UI. Only keys that reflect back to the checkbox state are real.
- **Multiple writes**: Control Panel may write to multiple keys in sequence. You must test ALL of them individually.
- **Value semantics**: Confirm whether `0` = disabled/unchecked or `1` = disabled/unchecked (may vary by key).

---

*Report generated: 2026-08-09*  
*Verification script: `tests/verify_security_maintenance_keys.ps1`*