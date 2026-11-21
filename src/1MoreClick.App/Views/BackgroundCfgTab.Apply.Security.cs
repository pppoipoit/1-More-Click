using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Models;
using SecurityMaintenanceBlobs = OneMoreClick.Models.SecurityMaintenanceBlobs;

namespace OneMoreClick.Views
{
    public partial class BackgroundCfgTab : UserControl
    {
        private static bool IsSecurityMaster(CfgItemVm item)
            => item != null && item.Id == SecurityMasterId;

        // B-3 P5 Task 2: hidden from the Windows Security display list (superseded by
        // the three specific SmartScreen rows). Still covered by SysDef/OriDef/Export/Import.
        private static readonly HashSet<string> SecurityHiddenIds = new()
        {
            "sec_smartscreen"
        };

        // B-3 P6 Task 3: exact dependency-popup set. Queueing any of these OFF while
        // TP reads ON auto-queues Tamper OFF + shows the guiding popup (once per
        // action). sec_defender (spec "win_defender") joins via IsSecurityMaster().
        private static readonly HashSet<string> TamperDependentIds = new()
        {
            "sec_rtp", "sec_cloudprot", "sec_samplesubmit",
            "sec_pua", "sec_devdrive"
        };

        // B-3 P6 Task 2: master-cascade targets. When the Defender master
        // (sec_defender) is queued OFF these are auto-queued OFF through the SAME
        // deferred queue (toggles SLIDE OFF + โ— PENDING โ€” never gray/locked).
        // Drive Exclusion (sec_exclusion) and Device Encryption (sec_devencrypt)
        // are intentionally NOT cascaded. Queueing the master ON cascades NOTHING
        // (additive principle).
        private static readonly string[] SecurityCascadeOffIds =
        {
            "sec_tamper", "sec_rtp", "sec_cloudprot", "sec_samplesubmit",
            "sec_ss_defender", "sec_ss_edge", "sec_ss_store", "sec_pua"
        };

        // One popup per ACTION (B-3 P6): re-armed at the start of every toggle click,
        // so each triggering action gets its own guiding prompt; a single click
        // (including its whole cascade) still shows at most ONE popup.
        private bool _tamperDepPopupShown = false;
        // B-4: Defender OFF blocked by TP self-defense โ’ guided auto-open popup,
        // shown at most once per APPLY ALL session.
        private bool _tpSelfDefenseBlocked = false;
        private bool _tpSessionPopupShown = false;
        // B36: enabling Tamper Protection (sec_tamper ON) is never scriptable - show the
        // guided "go enable in Windows Security" popup at most once per APPLY/OriDef session.
        private bool _tpEnableSessionPopupShown = false;

        // Merged row definitions: parent id -> (label, children ids, description)
        private static readonly Dictionary<string, (string Label, string[] ChildrenIds, string Description)> MergedRowDefs = new()
        {
            ["system_startup_delay"] = (
                "System Startup Delay",
                new[] { "no_logevent", "bcd_timeout" },
                "Controls: Time to display recovery options (CrashControl\\LogEvent) + Time to display list of operating systems (BCD timeout)"),
            ["sleep_mode"] = (
                "Sleep Mode",
                new[] { "monitor_timeoff", "sleep_timeoff" },
                "Controls: Display monitor timeout + System sleep timeout (powercfg)")
        };

        // Pending states for deferred enforcement (system items other than uac/actctr)
        private readonly Dictionary<string, bool> _systemPendingStates = new();
        private bool _hasSystemPending = false;

        // B-3 P7 R2: A1 extreme-lock RESTORED on top of the P6 master-cascade.
        // Master OFF still slides every cascade target OFF through the SAME deferred
        // queue AND additionally locks+grays those rows (IsLocked=true โ’ toggle
        // disabled + opacity 0.3 โ€” extreme-mode render semantics). Master ON unlocks;
        // pre-cascade states are remembered in _cascadeSavedStates and restored when
        // the cascade-originated OFF-queues are cancelled. On-load, a detected
        // DISABLED Defender (registry read) renders the sub-toggles locked.
        private bool _securityMasterLock = false;
        private readonly Dictionary<string, bool> _cascadeSavedStates = new();

        // B-3 P7 R3: Dev Drive Protection requires Windows 11 23H2+ (OS build >= 22631).
        // Below this build the row renders grayed "not supported on this OS".
        private const int DevDriveMinBuild = 22631;
        private int _osBuild = 0;

        /// <summary>Real OS build number (registry CurrentBuildNumber, fallback
        /// Environment.OSVersion) โ€” used for the Dev Drive gating decision.</summary>
        private int OsBuild
        {
            get
            {
                if (_osBuild == 0) _osBuild = DetectOsBuild();
                return _osBuild;
            }
        }

        private static bool IsUacItem(CfgItemVm item)
            => item?.Id == "uac_off";

        private static bool ValueEquals(object value, int expected)
        {
            if (value == null) return false;
            try { return Convert.ToInt32(value) == expected; }
            catch { return value.ToString() == expected.ToString(); }
        }

        private static int SnapshotInt(Dictionary<string, object> snapshot, string key, int fallback)
        {
            if (snapshot == null || !snapshot.TryGetValue(key, out var value) || value == null)
                return fallback;

            try { return Convert.ToInt32(value); }
            catch { return fallback; }
        }

        private static bool ComputeUacIsOn(object enableLua, object consentPrompt, object secureDesktop)
        {
            if (ValueEquals(enableLua, 1)) return true;
            return ValueEquals(consentPrompt, 5) && ValueEquals(secureDesktop, 1);
        }

                private bool ComputeActctrIsOn()
        {
            try
            {
                var os = OSCapabilityService.Current;

                // โ”€โ”€ Win7: HideSCAHealth (HKCU Policies\Explorer) โ”€โ”€
                // 1 = notifications disabled (OFF), 0 = enabled (ON), missing = factory = ON
                if (os.IsWin7)
                {
                    var hideRaw = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
                    bool win7IsOn = hideRaw == null || !ValueEquals(hideRaw, 1);
                    Log($"[LOAD] actctr_off (Win7): {ActctrValueName}={hideRaw ?? "null"} -> IsOn={win7IsOn}");
                    return win7IsOn;
                }

                // โ”€โ”€ Win10/11: read CheckSetting blobs via SecurityMaintenanceBlobs โ”€โ”€
                // ON if ANY CheckSetting is #ACBlob (checked); OFF if ALL are DPAPI (unchecked)
                bool anyChecked = false;
                var subkeyIds = SecurityMaintenanceBlobs.GetAllSubkeyIds().ToList();

                foreach (var id in subkeyIds)
                {
                    string keyPath = SecurityMaintenanceBlobs.GetRegistryKeyPath(id);
                    if (string.IsNullOrEmpty(keyPath)) continue;

                    var raw = RegistryHelper.ReadValue("HKCU", keyPath, "CheckSetting") as byte[];
                    bool isChecked = SecurityMaintenanceBlobs.IsCheckedState(raw);
                    Log($"[LOAD] actctr_off: {id} CheckSetting present={raw != null} length={raw?.Length ?? 0} IsChecked={isChecked}");

                    if (isChecked) anyChecked = true;
                }

                // Also factor in toast master + Defender as secondary signals
                bool masterOn = true;
                bool defenderOn = true;

                if (!os.IsWin11OrNewer)
                {
                    var disableNC = RegistryHelper.ReadValue("HKCU", ActctrPolicyExplorerKey, "DisableNotificationCenter");
                    if (disableNC != null && ValueEquals(disableNC, 1)) masterOn = false;
                }

                var toastRaw = RegistryHelper.ReadValue("HKCU", ActctrNotifBaseKey, ActctrNotifValueName);
                if (toastRaw != null && ValueEquals(toastRaw, 0)) masterOn = false;

                var defRaw = RegistryHelper.ReadValue("HKLM", ActctrDefenderNotifKey, ActctrDefenderNotifValue);
                if (defRaw != null && ValueEquals(defRaw, 1)) defenderOn = false;

                bool isOn = anyChecked && masterOn && defenderOn;
                Log($"[LOAD] actctr_off ({(os.IsWin11OrNewer ? "Win11" : "Win10")}): anyChecked={anyChecked} master={masterOn} defender={defenderOn} -> IsOn={isOn}");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($"[LOAD] actctr_off: ERROR reading registry: {ex.Message}");
                return true; // Factory default = ON
            }
        }
        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            item.IsOn = ComputeActctrIsOn(); // OS-aware: Win7 โ’ HideSCAHealth, Win10/11 โ’ global policy + toast + Defender
            snapshotSeed[item.Id] = item.IsOn ? 1 : 0;
            Log($"[LOAD] {item.Id}: IsOn={item.IsOn}");
        }

        private void LoadUacState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
        {
            var enableLua = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableLUA");
            var consentPrompt = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "ConsentPromptBehaviorAdmin");
            var secureDesktop = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "PromptOnSecureDesktop");
            var installerDetection = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableInstallerDetection");

            item.IsOn = ComputeUacIsOn(enableLua, consentPrompt, secureDesktop);
            snapshotSeed[item.Id] = enableLua;
            snapshotSeed["uac_consent_prompt_behavior_admin"] = consentPrompt;
            snapshotSeed["uac_prompt_on_secure_desktop"] = secureDesktop;
            snapshotSeed["uac_enable_installer_detection"] = installerDetection;

            Log($"[LOAD] {item.Id}: EnableLUA={enableLua ?? "null"}, ConsentPromptBehaviorAdmin={consentPrompt ?? "null"}, PromptOnSecureDesktop={secureDesktop ?? "null"}, IsOn={item.IsOn}");
        }

        private static bool IsActctrItem(CfgItemVm item)
            => item?.Id == "actctr_off";

        private static bool IsSystemItem(CfgItemVm item)
            => item?.Category == "system" && !IsUacItem(item) && !IsActctrItem(item);

        private static bool IsDefenderCommand(CfgItemVm item)
        {
            if (item?.Command == null) return false;
            return item.Command.Contains("Set-MpPreference") ||
                   item.Command.Contains("Add-MpPreference") ||
                   item.Command.Contains("Remove-MpPreference");
        }

        // โ”€โ”€ B-3 P5 Task 3: Tamper dependency UX v2 โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        // Windows requires a HUMAN to disable Tamper Protection. When any
        // Defender-family item is queued OFF while TP reads ON, auto-queue Tamper OFF
        // (deferred queue only โ€” no registry write here) and show ONE guiding popup.
        private void HandleTamperDependency(CfgItemVm changed, bool turningOn)
        {
            var tamper = _allItems?.FirstOrDefault(i => i.Id == "sec_tamper");
            if (tamper == null) return;

            if (changed.Id == tamper.Id)
            {
                // Case B: Tamper queued OFF directly (popup per spec).
                if (turningOn)
                {
                    // Manual flip back ON = last click wins โ€” respect it and re-arm the prompt.
                    _tamperDepPopupShown = false;
                    Log("[DEP] Tamper pending state overridden by manual flip (last click wins).");
                    return;
                }
                // Registry already says TP OFF โ’ no popup, writes proceed normally.
                if (!IsTamperProtectionActive()) return;
            }
            else
            {
                // Case A: Defender-family item queued OFF while Tamper reads ON.
                if (turningOn) return;
                if (!IsSecurityMaster(changed) && !TamperDependentIds.Contains(changed.Id)) return;
                if (!IsTamperProtectionActive())
                {
                    Log($"[DEP] {changed.Id}: Tamper registry state = OFF โ€” no auto-queue needed.");
                    return;
                }

                bool tamperQueuedOff = tamper.IsPending && !tamper.PendingState;
                if (!tamperQueuedOff)
                {
                    tamper.IsPending = true;
                    tamper.PendingState = false;
                    tamper.IsOn = false;
                    tamper.IsBlocked = false;
                    _systemPendingStates[tamper.Id] = false;
                    _hasSystemPending = true;
                    Log("[DEP] Tamper auto-queued OFF (master lock)");
                }
            }

            // ONE popup per queue episode.
            if (!_tamperDepPopupShown)
            {
                _tamperDepPopupShown = true;
                ShowTamperDependencyPopup();
            }
        }

        private void ShowTamperDependencyPopup()
        {
            var dlg = new TamperBlockDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                // v1.6.4 b29: windowsdefender://threat still opened the MAIN
                // "Virus & threat protection" page. Owner needs the SETTINGS page
                // (where "Manage settings" lives) -> windowsdefender://threatsettings,
                // then ms-settings:windowsdefender, last resort windowsdefender:// root.
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings") { UseShellExecute = true });
                    Log("[POPUP] Opened Virus & threat protection settings page");
                    Log(">> [DEP] Switch Tamper Protection off, then press APPLY ALL.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log(">> [DEP] Opened Windows Defender Settings (fallback) โ€” switch Tamper Protection off, then press APPLY ALL.");
                    }
                    catch
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("windowsdefender://") { UseShellExecute = true });
                            Log(">> [DEP] Opened Windows Security root (last resort) โ€” navigate manually.");
                        }
                        catch (Exception ex)
                        {
                            Log($">> [DEP] Could not open Windows Security: {ex.Message}");
                        }
                    }
                }
            }
            else
            {
                Log("[DEP] Postponed โ€” Tamper stays queued OFF until APPLY ALL.");
            }
        }

        /// <summary>B-4: records (once per APPLY ALL) that the Defender master (sec_defender)
        /// OFF write was blocked by the Tamper Protection self-defense message. The guided
        /// "Tamper Protection Active" popup + PENDING-retry is shown after the batch settles.</summary>
        private void MarkDefenderTpBlock(CfgItemVm item, bool turnOn, string classified, string rawError = null)
        {
            if (_tpSelfDefenseBlocked) return;
            if (turnOn) return;
            if (item == null) return;
            // v1.6.2 trigger fix: cover the whole Defender family (master switch +
            // dependents). ANY TP self-defense OFF block re-arms the guided popup,
            // so the trigger can no longer miss dependent-row failures.
            if (!IsSecurityMaster(item) && !TamperDependentIds.Contains(item.Id)) return;

            // v1.6.2-b26 trigger hardening: fire on ANY Defender OFF block reason,
            // not just the TP-registry-active message:
            //   * "Tamper Protection self-defense ACTIVE"  -> classified contains "Tamper"
            //   * "Defender engine still active" (MsMpEng) -> classified contains "engine still active"
            //   * "TP must be OFF" variants                -> classified contains "TP must be OFF"
            //   * ACL bypass failure                       -> rawError mentions "unauthorized"
            bool tpBlock = classified != null && (
                classified.Contains("Tamper") ||
                classified.Contains("engine still active") ||
                classified.Contains("TP must be OFF"));
            bool aclDenied = !string.IsNullOrEmpty(rawError) &&
                rawError.IndexOf("unauthorized", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!tpBlock && !aclDenied) return;

            _tpSelfDefenseBlocked = true;
        }

        /// <summary>B36 CASE B: sec_tamper ON is never writable - once per APPLY session
        /// show the "go enable in Windows Security" popup. Open goes straight to
        /// windowsdefender://threatsettings (the page where "Manage settings" lives),
        /// fallback ms-settings:windowsdefender, last resort windowsdefender:// root.</summary>
        private void ShowTamperEnablePopup()
        {
            if (_tpEnableSessionPopupShown) return;
            _tpEnableSessionPopupShown = true;

            var dlg = new TamperEnableDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings") { UseShellExecute = true });
                    Log("[POPUP] TP enable blocked - guided user to Windows Security.");
                    Log("[POPUP] Opened Windows Security threatsettings page.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log("[POPUP] TP enable blocked - guided user to Windows Security (fallback page).");
                    }
                    catch (Exception ex)
                    {
                        Log($"[POPUP] TP enable blocked - could not open Windows Security: {ex.Message}");
                    }
                }
            }
            else
            {
                Log("[POPUP] TP enable blocked - guided user to Windows Security. User chose to postpone.");
            }
        }

        /// <summary>B36: shared post-guide handling for a blocked sec_tamper enable or a
        /// blocked OriDef factory restore - snap the toggle to the registry truth (OFF in
        /// this scenario) and dequeue so no later APPLY ALL / OriDef retries it.</summary>
        private void FlagTamperEnableBlocked(CfgItemVm item)
        {
            ShowTamperEnablePopup(); // B36 CASE B: popup once-per-session before cleanup
            bool truth = IsTamperProtectionActive();
            string stateTxt = truth ? "ON" : "OFF";
            item.IsOn = truth;               // truthful registry position
            item.IsPending = false;
            _systemPendingStates.Remove(item.Id);
            Log($"[TP-ENABLE] {item.Id} enable blocked - toggle truthful {stateTxt}, dequeued, no retry.");
        }

        /// <summary>B-4: modal popup when Defender OFF is blocked by Tamper Protection.
        /// "Open Windows Security" โ’ windowsdefender://threatsettings FIRST (the
        /// "Virus &amp; threat protection settings" page), then ms-settings:windowsdefender,
        /// last resort windowsdefender:// root; "Later" keeps the toggle
        /// PENDING (handled by the caller after this returns).</summary>
        private void ShowTamperActivePopup()
        {
            var dlg = new TamperBlockDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                // v1.6.4 b29: threatsettings opens the "Virus & threat protection
                // settings" page DIRECTLY (owner screenshot target), so Tamper
                // Protection "Manage settings" is one click away.
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings") { UseShellExecute = true });
                    Log("[POPUP] Opened Virus & threat protection settings page");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender") { UseShellExecute = true });
                        Log("[POPUP] Opened Windows Defender Settings (fallback) โ€” navigate to Virus & threat protection.");
                    }
                    catch
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("windowsdefender://") { UseShellExecute = true });
                            Log("[POPUP] Opened Windows Security root (last resort) โ€” navigate manually.");
                        }
                        catch (Exception ex)
                        {
                            Log($"[POPUP] Could not open Windows Security: {ex.Message}");
                        }
                    }
                }
            }
            else
            {
                Log("[POPUP] TP self-defense detected โ€” user chose Later; Defender toggle stays PENDING.");
            }
        }

        /// <summary>B-3 P5/P6: window regained focus โ€” re-read the Tamper registry
        /// value and refresh the UI. Pending queues always win over the re-read.
        /// B-3 P6 Task 4: also re-reads every security row still showing a BLOCKED
        /// chip after APPLY and snaps it to registry truth, clearing chip/pending โ€”
        /// so APPLY keeps the desired position honestly until focus returns.</summary>
        private void ShowTamperProtectionDialog(string featureName)
        {
            var dlg = new TamperBlockDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();

            if (dlg.OpenSecurityRequested)
            {
                // v1.6.4 b29: same 3-tier chain as [DEP]/[POPUP] paths.
                try
                {
                    Process.Start(new ProcessStartInfo("windowsdefender://threatsettings")
                    {
                        UseShellExecute = true
                    });
                    Log(">> [POPUP] Opened Virus & threat protection settings page");
                    Log(">> Please turn off Tamper Protection, then try again.");
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:windowsdefender")
                        {
                            UseShellExecute = true
                        });
                        Log(">> Opened Windows Defender Settings (fallback) โ€” please turn off Tamper Protection, then try again.");
                    }
                    catch
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("windowsdefender://")
                            {
                                UseShellExecute = true
                            });
                            Log(">> Opened Windows Security root (last resort) โ€” navigate manually.");
                        }
                        catch (Exception ex)
                        {
                            Log($">> Could not open Windows Security: {ex.Message}");
                        }
                    }
                }
            }
        }

        private (bool ok, string msg) ApplyToggle(CfgItemVm item, bool turnOn)
        {
            try
            {
                // โ”€โ”€โ”€ Real OS Gate (Rule 09) โ”€โ”€โ”€
                // If the current OS doesn't support this item, drop the write and log tsundere.
                // The real OS wins over the user's target OS selection (_os).
                if (!OSCapabilityService.Current.Supports(item.SupportedOS))
                {
                    string realOs = OSCapabilityService.Current.IsWin7 ? "win7"
                        : OSCapabilityService.Current.IsWin11OrNewer ? "win11" : "win10";
                    Log($"[{realOs}] {item.Id} เธเธฒเธเธฐ! เนเธกเนเธฃเธญเธเธฃเธฑเธเธเธ {OSCapabilityService.Current.OsName} (เธ•เนเธญเธเธเธฒเธฃ: {string.Join(",", item.SupportedOS ?? new string[0])})");
                    item.IsOn = !turnOn; // revert UI state
                    return (false, $"OS not supported: {item.Id} requires {string.Join(",", item.SupportedOS ?? new string[0])}, running on {realOs}");
                }

                // File Explorer rows use a dedicated EXECUTE path (correct DWORD write,
                // per-item [APPLY] log, and WM_SETTINGCHANGE refresh after commit).
                // B-5 safety net: shortcut arrow / classic context menu normally never
                // reach here (SystemSpecialAction routing intercepts first), but if they
                // do, route them to their delete-semantics applies instead of the DWORD path.
                if (IsShortcutArrowItem(item))
                {
                    ApplyShortcutArrow(turnOn);
                    return (true, $"{item.Label}: applied");
                }
                if (IsClassicContextItem(item))
                {
                    ApplyClassicContextMenu(turnOn);
                    return (true, $"{item.Label}: applied");
                }
                if (IsExplorerItem(item))
                {
                    ApplyExplorerToggle(item, turnOn);
                    return (true, $"{item.Label}: applied");
                }

                Log($"{(turnOn ? "[ON] " : "[OFF]")} {item.Label}");

                if (item.IsCmdType)
                {
                    var cmd = turnOn ? item.Command : item.ReverseCmd;
                    if (string.IsNullOrEmpty(cmd))
                    {
                        Log("  (no reverse command defined โ€” skipped)");
                        item.IsOn = !turnOn;
                        return (false, $"{item.Label}: no reverse command");
                    }
                    var (ok, msg) = ProcessHelper.RunCommand(cmd);
                    Log((ok ? ">> " : ">> ") + msg);

                    if (!ok && IsDefenderCommand(item))
                    {
                        ShowTamperProtectionDialog(item.Label);
                        item.IsOn = !turnOn;
                        return (false, ClassifyWriteFailure(item, msg));
                    }

                    item.IsOn = ok ? turnOn : !turnOn;
                    return ok ? (true, $"{item.Label}: {msg}")
                              : (false, ClassifyWriteFailure(item, msg));
                }
                else if (item.ValueType == "BINARY" && item.Key != null && item.Key.Contains("Security and Maintenance"))
                {
                    ApplySecurityMaintenanceToggle(item, turnOn);
                    return (true, $"{item.Label}: applied");
                }
                else
                {
                    var valueToWrite = GetValueToApply(item, turnOn);

                    // โ”€โ”€โ”€ Win7RegistryAdapter integration (Rule 09, Phase 3) โ”€โ”€โ”€
                    // On Win7, remap path/value for items with Win7 equivalents (uac_off, wu_os).
                    // Win7RegistryAdapter is pure mapping - caller must check IsWin7 first.
                    string effHive = item.Hive;
                    string effKey = item.Key;
                    string effValueName = item.ValueName;
                    object effValue = valueToWrite;

                    if (OSCapabilityService.Current.IsWin7
                        && Win7RegistryAdapter.TryGetWin7Equivalent(item.Id, out string w7Key, out string w7Val))
                    {
                        effKey = w7Key;
                        effValueName = w7Val;
                        // Special value remap for wu_os: AUOptions uses 4=ON (auto), 1=OFF
                        if (string.Equals(item.Id, "wu_os", StringComparison.OrdinalIgnoreCase))
                        {
                            // Win10/11: NoAutoUpdate (0=ON, 1=OFF) โ’ Win7: AUOptions (4=ON, 1=OFF)
                            if (valueToWrite is int v || int.TryParse(valueToWrite?.ToString(), out v))
                            {
                                effValue = (v == 0) ? 4 : 1; // 0=ONโ’4, 1=OFFโ’1
                            }
                            Log($"[Win7] {item.Id} remap: {item.Key}\\{item.ValueName}={valueToWrite} โ’ {effKey}\\{effValueName}={effValue} (AUOptions 4=ON/1=OFF)");
                        }
                        else
                        {
                            Log($"[Win7] {item.Id} remap: {item.Key}\\{item.ValueName} โ’ {effKey}\\{effValueName} (same value)");
                        }
                    }

                    bool ok;
                    string msg;
                    if (IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security")
                    {
                        // WU service keys (wu_service / wu_medic / wu_uso) + ALL
                        // Security-category keys (sec_defender/sec_tamper/sec_smartscreen)
                        // are ACL-locked on Win11 โ€” write via take-ownership + FullControl
                        // bypass, then retry. Never a plain WriteValue for Defender keys.
                        (ok, msg) = RegistryHelper.WriteValueWithAclBypass(
                            effHive, effKey, effValueName, effValue, item.ValueType);
                        Log($"[APPLY] {item.Label} set to {effValue} (ACL bypass).");
                    }
                    else
                    {
                        (ok, msg) = RegistryHelper.WriteValue(
                            effHive, effKey, effValueName, effValue, item.ValueType);
                    }

                    if (ok)
                    {
                        var verify = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                        if (verify?.ToString() != valueToWrite?.ToString())
                        {
                            ok = false;
                            msg = $"WARNING: Write reported success but registry still shows '{verify}' instead of '{valueToWrite}'.";
                        }
                    }

                    item.IsOn = ok ? turnOn : !turnOn;

                    if (!ok)
                    {
                        var classified = ClassifyWriteFailure(item, msg);
                        Log($"BLOCKED: {item.Label}: {classified}");
                        return (false, classified);
                    }

                    Log($">> {msg}");
                    return (true, $"{item.Label}: {msg}");
                }
            }
            catch (Exception ex)
            {
                var classified = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classified}");
                return (false, classified);
            }
        }

        // โ”€โ”€ B-3 hotfix: truthful failure classification โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        // The old code showed "run as administrator" whenever an access-denied/unauthorized
        // write occurred. That is a FALSE diagnosis when the process is already elevated:
        // the real cause is Defender Tamper Protection / TrustedInstaller ACL on the key.
        private string ClassifyWriteFailure(CfgItemVm item, string rawMsg)
        {
            bool elevated = IsRunningAsAdministrator();
            bool selfDefenseItem = IsDefenderSelfDefenseItem(item);

            // 1) Not elevated at runtime โ’ the honest reason is missing admin rights.
            if (!elevated)
            {
                var needsAdmin = "Requires Administrator";
                Log($"[DEBUG-TP] Elevated={elevated}, Item={item?.Id}, Category={item?.Category}, Result={needsAdmin}");
                return needsAdmin;
            }

            // 2) Elevated + Security/Tamper/Defender key โ’ the cause is Defender
            //    self-defense, which denies even admin writes. Per spec flow this does
            //    NOT depend on reading the TamperProtection registry value โ€” that read
            //    itself can fail/misreport while TP is still enforcing.
            if (selfDefenseItem)
            {
                var tpBlocked = "BLOCKED: Tamper Protection self-defense ACTIVE. Disable it once via Windows Security UI or Safe Mode, then re-apply.";
                // H3 hardening: report WHY tamper self-defense is active instead of a raw
                // boolean โ€” elevated + access-denied means TP policy enforcement, otherwise
                // the registry policy itself is still active.
                Log($"[DEBUG-TP] Elevated={elevated}, Item={item?.Id}, Category={item?.Category}, Raw=\"{rawMsg}\", " +
                    $"Reason={(elevated ? "tp-registry-active" : "elevated+access-denied")}");
                return tpBlocked;
            }

            // 3) Anything else โ’ surface the raw error truthfully.
            var fallback = "BLOCKED: " + rawMsg;
            Log($"[DEBUG-TP] Elevated={elevated}, Item={item?.Id}, Category={item?.Category}, Result={fallback}");
            return fallback;
        }

        // True for any item that writes a Defender / Tamper Protection self-defended key.
        // B-3 P4: the legacy `defender` category is gone โ€” the `security` category check
        // covers all Defender/Tamper rows (sec_defender/sec_tamper/...). The ValueName
        // guard stays as a generic safety net for any TamperProtection write.
        private static bool IsDefenderSelfDefenseItem(CfgItemVm item)
        {
            if (item == null) return false;
            if (item.Category == "security") return true;
            if (item.ValueName == "TamperProtection") return true;
            return false;
        }

        private static bool IsTamperProtectionActive()
        {
            var raw = RegistryHelper.ReadValue("HKLM", @"SOFTWARE\Microsoft\Windows Defender\Features", "TamperProtection");
            // Per catalog: sec_tamper OnValue=5 (enabled) / DefaultValue=0 (disabled), MissingMeansOn=true.
            if (raw == null) return true;  // missing โ’ enabled (MissingMeansOn)
            return raw.ToString() == "5";  // 5 = Tamper Protection enabled
        }

        // โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        // ApplySecurityMaintenanceToggle โ€” per-check CheckSetting blob write
        // Called from the generic ApplyToggle path for individual sec_*/maint_* items.
        // Writes GRP3-only (single binary blob) with backup + read-back verification.
        // โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        private void ApplySecurityMaintenanceToggle(CfgItemVm item, bool turnOn)
        {
            if (!SecurityMaintenanceBlobs.GetAllSubkeyIds().Contains(item.Id))
            {
                Log($"[ACTCTR] {item.Id}: not a SecurityMaintenance blob item");
                item.IsOn = !turnOn;
                return;
            }

            if (ActctrGrayedIds.Contains(item.Id))
            {
                Log($"SKIP: {item.Id} is grayed in Security & Maintenance dialog");
                item.IsOn = !turnOn;
                return;
            }

            string subKeyPath = SecurityMaintenanceBlobs.GetRegistryKeyPath(item.Id);
            if (string.IsNullOrEmpty(subKeyPath))
            {
                Log($"FAILED: {item.Id}: empty Key in catalog");
                item.IsOn = !turnOn;
                return;
            }

            try { Directory.CreateDirectory(ActctrBackupDir); } catch { }

            var backup = LoadActctrBackup();
            if (!backup.ContainsKey(subKeyPath))
            {
                var original = RegistryHelper.ReadValue("HKCU", subKeyPath, "CheckSetting") as byte[];
                if (original != null)
                {
                    backup[subKeyPath] = Convert.ToBase64String(original);
                    SaveActctrBackup(backup);
            Log($"[ACTCTR-D3] Backup file: {ActctrBackupFile}, entries: {backup.Count}");
                    Log($"[ACTCTR-BACKUP] Saved original CheckSetting for {subKeyPath} ({original.Length} bytes)");
                }
            }

            byte[] blob = turnOn ? SecurityMaintenanceBlobs.GetCheckedBlob(item.Id) : SecurityMaintenanceBlobs.GetUncheckedBlob(item.Id);

            var (ok, msg) = RegistryHelper.WriteValue("HKCU", subKeyPath, "CheckSetting", blob, "BINARY", broadcast: false);
            if (!ok)
            {
                Log($"FAILED: {item.Id}: {msg}");
                item.IsOn = !turnOn;
                return;
            }

            var verify = RegistryHelper.ReadValue("HKCU", subKeyPath, "CheckSetting");
            var writtenBytes = verify as byte[];
            bool verified = writtenBytes != null && writtenBytes.SequenceEqual(blob);

            if (verified)
            {
                Log($">> OK: {item.Id} = {(turnOn ? "ON (checked)" : "OFF (unchecked)")}");
                item.IsOn = turnOn;
            }
            else
            {
                Log($"VERIFY FAILED: {item.Id}: registry={BitConverter.ToString(writtenBytes ?? Array.Empty<byte>())}, expected={BitConverter.ToString(blob)}");
                item.IsOn = !turnOn;
            }
        }

        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            var os = OSCapabilityService.Current;
            var failures = new List<string>();
            var messages = new List<string>();
            bool domainJoined = IsDomainJoined();
            bool gpoManaged = IsGpoManagedPolicy();
            bool e1Blocked = domainJoined || gpoManaged;
            if (e1Blocked) Log($"[ACTCTR-E1] Domain={domainJoined} GPO={gpoManaged}");
            if (os.IsWin7)
            {
                int desiredHide = turnOn ? 0 : 1;
                ApplyActctrPolicyDword("HKCU", ActctrPolicyKey, ActctrValueName, desiredHide,
                    $"HideSCAHealth={desiredHide}", failures, messages, checkGpoRevert: e1Blocked);
            }
            else
            {
                if (!os.IsWin11OrNewer)
                {
                    int desiredNC = turnOn ? 0 : 1;
                    ApplyActctrPolicyDword("HKCU", ActctrPolicyExplorerKey, "DisableNotificationCenter", desiredNC,
                        $"DisableNotificationCenter={desiredNC}", failures, messages, checkGpoRevert: e1Blocked);
                }
                int desiredToast = turnOn ? 1 : 0;
                ApplyActctrPolicyDword("HKCU", ActctrNotifBaseKey, ActctrNotifValueName, desiredToast,
                    $"SecurityAndMaintenance\\Enabled={desiredToast}", failures, messages, checkGpoRevert: e1Blocked);
                foreach (var kvp in ActctrSubChannelKeys)
                {
                    string subKey = ActctrNotifBaseKey + @"\" + kvp.Value;
                    ApplyActctrPolicyDword("HKCU", subKey, ActctrNotifValueName, desiredToast,
                        $"{kvp.Value}\\Enabled={desiredToast}", failures, messages, checkGpoRevert: e1Blocked);
                }
                int desiredDef = turnOn ? 0 : 1;
                ApplyActctrPolicyDword("HKLM", ActctrDefenderNotifKey, ActctrDefenderNotifValue, desiredDef,
                    $"Defender\\DisableNotifications={desiredDef}", failures, messages, checkGpoRevert: e1Blocked);
                if (os.IsWin11OrNewer)
                {
                    var existingNC = RegistryHelper.ReadValue("HKCU", ActctrPolicyExplorerKey, "DisableNotificationCenter");
                    if (existingNC != null && ValueEquals(existingNC, 1))
                    {
                        try { RegistryHelper.DeleteValue("HKCU", ActctrPolicyExplorerKey, "DisableNotificationCenter");
                            Log("[ACTCTR] Win11: deleted stale DisableNotificationCenter=1");
                            messages.Add("Win11: เน€เธเธ…เน€เธยเน€เธยเน€เธยเน€เธเธ’ DisableNotificationCenter เน€เธโฌเน€เธโ€เน€เธเธ”เน€เธเธ (เน€เธยเน€เธยเน€เธเธเน€เธยเน€เธยเน€เธเธ‘เน€เธย Quick Settings)");
                        }
                        catch (Exception ex) { failures.Add("Win11 DisableNotificationCenter cleanup: " + ex.Message); }
                    }
                    else { Log("[ACTCTR] Win11: skipped DisableNotificationCenter (Quick Settings guard)"); }
                }
            }
                // FIX 4: Clean up junk keys created by duplicated path bug (D1)
                // Remove bogus nested branch: ...\SecurityAndMaintenance\SecurityAndMaintenance\ and its children
                try
                {
                    string junkParent = ActctrNotifBaseKey + @"\" + "Windows.SystemToast.SecurityAndMaintenance";
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView))
                    using (var junkKey = baseKey.OpenSubKey(junkParent, writable: true))
                    {
                        if (junkKey != null)
                        {
                            var childNames = junkKey.GetSubKeyNames();
                            foreach (var childName in childNames)
                            {
                                try { junkKey.DeleteSubKeyTree(childName); Log($"[ACTCTR-D4] Deleted junk subkey: {childName}"); }
                                catch (Exception ex) { Log($"[ACTCTR-D4] Failed to delete junk subkey {childName}: {ex.Message}"); }
                            }
                            try { RegistryHelper.DeleteValue("HKCU", junkParent, "Enabled"); Log($"[ACTCTR-D4] Deleted junk key value: {junkParent}\\Enabled"); }
                            catch { }
                            try { baseKey.DeleteSubKeyTree(junkParent); Log($"[ACTCTR-D4] Deleted junk parent key: {junkParent}"); }
                            catch (Exception ex) { Log($"[ACTCTR-D4] Failed to delete junk parent key: {ex.Message}"); }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log($"[ACTCTR-D4] Junk cleanup error: {ex.Message}");
                }
            string checksRoot = os.IsWin7 ? ActctrWin7ChecksRoot : ActctrWin10ChecksRoot;
            try { Directory.CreateDirectory(ActctrBackupDir); } catch { }
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView))
            using (var rootKey = baseKey.CreateSubKey(checksRoot)) { }
            var backup = LoadActctrBackup();
            var existingSubkeys = EnumerateActctrCheckSubkeys(checksRoot);
            Log($"[ACTCTR-D3] Checks root: {checksRoot}, existing subkeys: {existingSubkeys.Count}");
            foreach (var sk in existingSubkeys) Log($"[ACTCTR-D3] Existing subkey: {Path.GetFileName(sk)}");
            foreach (var id in SecurityMaintenanceBlobs.GetAllSubkeyIds())
            {
                string catalogSubKey = SecurityMaintenanceBlobs.GetRegistryKeyPath(id);
                if (string.IsNullOrEmpty(catalogSubKey)) continue;
                if (!existingSubkeys.Contains(catalogSubKey, StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        using (var bk = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView))
                        using (var rk = bk.CreateSubKey(checksRoot))
                        using (var nk = rk.CreateSubKey(Path.GetFileName(catalogSubKey))) { }
                        existingSubkeys.Add(catalogSubKey);
                        Log($"[ACTCTR-D3] Created missing subkey: {catalogSubKey}");
                    }
                    catch { }
                }
            }
            foreach (string subKey in existingSubkeys)
            {
                if (!backup.ContainsKey(subKey))
                {
                    var original = RegistryHelper.ReadValue("HKCU", subKey, "CheckSetting") as byte[];
                    if (original != null)
                    {
                        backup[subKey] = Convert.ToBase64String(original);
                        Log($"[ACTCTR-D3] Backed up {Path.GetFileName(subKey)} ({original.Length} bytes)");
                    }
                    else
                    {
                        Log($"[ACTCTR-D3] No existing CheckSetting for {Path.GetFileName(subKey)} (factory default)");
                    }
                }
            }
            SaveActctrBackup(backup);
            Log($"[ACTCTR-D3] Backup file: {ActctrBackupFile}, entries: {backup.Count}");
            foreach (string subKey in existingSubkeys)
            {
                try
                {
                    string subKeyName = Path.GetFileName(subKey);
                    if (turnOn)
                    {
                        byte[] blob = SecurityMaintenanceBlobs.GetCheckedBlob(subKeyName);
                        if (blob.Length == 0)
                        {
                            Log($"[ACTCTR-D3] SKIP {subKeyName} (no blob in store)");
                            continue;
                        }
                        var (wOk, wMsg) = RegistryHelper.WriteValue("HKCU", subKey, "CheckSetting", blob, "BINARY", broadcast: false);
                        if (!wOk) { failures.Add($"Write {subKeyName}: {wMsg}"); Log($"[ACTCTR-D3] FAIL Write {subKeyName}: {wMsg}"); continue; }
                        var verify = RegistryHelper.ReadValue("HKCU", subKey, "CheckSetting") as byte[];
                        if (verify == null || !verify.SequenceEqual(blob))
                        {
                            failures.Add($"Write verify {subKeyName}: mismatch");
                            Log($"[ACTCTR-D3] FAIL Write verify {subKeyName}: byte mismatch");
                        }
                        else
                        {
                            Log($"[ACTCTR-D3] OK Write {subKeyName} ({blob.Length} bytes, verified)");
                        }
                    }
                    else
                    {
                        byte[] blob = SecurityMaintenanceBlobs.GetUncheckedBlob(subKeyName);
                        if (blob.Length == 0)
                        {
                            Log($"[ACTCTR-D3] SKIP {subKeyName} (no blob in store)");
                            continue;
                        }
                        var (wOk, wMsg) = RegistryHelper.WriteValue("HKCU", subKey, "CheckSetting", blob, "BINARY", broadcast: false);
                        if (!wOk) { failures.Add($"Write {subKeyName}: {wMsg}"); Log($"[ACTCTR-D3] FAIL Write {subKeyName}: {wMsg}"); continue; }
                        var verify = RegistryHelper.ReadValue("HKCU", subKey, "CheckSetting") as byte[];
                        if (verify == null || !verify.SequenceEqual(blob))
                        {
                            failures.Add($"Write verify {subKeyName}: mismatch");
                            Log($"[ACTCTR-D3] FAIL Write verify {subKeyName}: byte mismatch");
                        }
                        else
                        {
                            Log($"[ACTCTR-D3] OK Write {subKeyName} ({blob.Length} bytes, verified)");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log($"[ACTCTR-E6] CheckSetting {Path.GetFileName(subKey)} error: {ex.Message}");
                    failures.Add($"CheckSetting {Path.GetFileName(subKey)}: {ex.Message}");
                }
            }
            bool authoritativeIsOn = ComputeActctrIsOn();
            if (authoritativeIsOn == turnOn)
            {
                item.IsOn = turnOn;
                item.IsBlocked = false;
                Log($">> OK: actctr_off set to {(turnOn ? "ON" : "OFF")} (read-back agrees)");
            }
            else
            {
                item.IsOn = !turnOn;
                item.IsBlocked = true;
                Log($"BLOCKED: actctr_off desired={(turnOn ? "ON" : "OFF")} read-back={(authoritativeIsOn ? "ON" : "OFF")}");
                if (e1Blocked)
                {
                    string gpoMsg = "เน€เธโฌเน€เธยเน€เธเธเน€เธเธ—เน€เธยเน€เธเธเน€เธยเน€เธยเน€เธเธ•เน€เธยเน€เธเธเน€เธเธเน€เธเธเน€เธยเน€เธยเน€เธยเน€เธยเน€เธโ€เน€เธโฌเน€เธเธเน€เธย/เน€เธโ€“เน€เธเธเน€เธย GPO เน€เธยเน€เธเธเน€เธเธ เน€เธยเน€เธยเน€เธเธ’เน€เธยเน€เธเธเน€เธโ€“เน€เธเธเน€เธยเน€เธโฌเน€เธยเน€เธเธ•เน€เธเธเน€เธยเน€เธโ€”เน€เธเธ‘เน€เธยเน€เธยเน€เธเธ…เน€เธเธ‘เน€เธย (~เน€เธโ€”เน€เธเธเน€เธย 90 เน€เธยเน€เธเธ’เน€เธโ€”เน€เธเธ•) เนโฌโ€ เน€เธโ€ขเน€เธยเน€เธเธเน€เธยเน€เธยเน€เธยเน€เธยเน€เธโ€”เน€เธเธ•เน€เธย policy เน€เธยเน€เธเธเน€เธยเน€เธเธเน€เธยเน€เธยเน€เธยเน€เธยเน€เธเธ.";
                    messages.Add(gpoMsg);
                    Log($"[ACTCTR-E1] {gpoMsg}");
                }
                if (failures.Count > 0) messages.Add(ClassifyActctrWriteFailure(failures[0]));
            }
            foreach (var m in messages) _applyMessages.Add(("actctr_off", m));
        }        private void DebugActctrLog(string message)
        {
            try
            {
                var exeFolder = AppDomain.CurrentDomain.BaseDirectory;
                var logPath = System.IO.Path.Combine(exeFolder, "debug_actctr.log");
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}";
                System.IO.File.AppendAllText(logPath, line + Environment.NewLine);
            }
            catch
            {
                // never throw from debug logging
            }
        }

        // โ•โ•โ• actctr_off helpers (Spec) โ•โ•โ•
        private void ApplyActctrPolicyDword(string hive, string key, string valueName, int desiredValue, string logLabel, List<string> failures, List<string> messages, bool checkGpoRevert = false)
        {
            try
            {
                var (ok, msg) = RegistryHelper.WriteValue(hive, key, valueName, desiredValue, "DWORD", broadcast: false);
                if (!ok) { failures.Add($"{logLabel}: {msg}"); Log($"FAILED: {logLabel}: {msg}"); return; }
                System.Threading.Thread.Sleep(200);
                var verify = RegistryHelper.ReadValue(hive, key, valueName);
                bool verified = verify != null && ValueEquals(verify, desiredValue);
                if (verified) Log($">> OK: {hive}\\{key}\\{valueName} = {desiredValue} (verified)");
                else { string actual = verify == null ? "null" : verify.ToString(); if (checkGpoRevert) { failures.Add($"{logLabel}: GPO reverted"); messages.Add("เน€เธเธฃเธทเนเธญเธเธเธตเนเธญเธขเธนเนเนเธเนเธ”เน€เธกเธ/เธ–เธนเธ GPO เธเธธเธก เธเนเธฒเธเธฐเธ–เธนเธเน€เธเธตเธขเธเธ—เธฑเธเธเธฅเธฑเธ (~เธ—เธธเธ 90 เธเธฒเธ—เธต) โ€” เธ•เนเธญเธเนเธเนเธ—เธตเน policy เธเธญเธเธญเธเธเนเธเธฃ."); Log($"[ACTCTR-E1] {logLabel}: GPO reverted desired={desiredValue} actual={actual}"); } else { failures.Add($"{logLabel}: verify failed (desired={desiredValue}, actual={actual})"); Log($"VERIFY FAILED: {logLabel}: desired={desiredValue} actual={actual}"); } }
            }
            catch (Exception ex) { failures.Add($"{logLabel}: {ClassifyActctrWriteFailure(ex.Message)}"); Log($"[ACTCTR-E2] {logLabel}: {ClassifyActctrWriteFailure(ex.Message)}"); }
        }
        private bool IsDomainJoined() { try { var (ok, output) = ProcessHelper.RunCommand("wmic computersystem get partofdomain /format:value", 10000, null); if (ok && output.IndexOf("PartOfDomain=True", StringComparison.OrdinalIgnoreCase) >= 0) return true; } catch { } try { return Environment.UserDomainName != Environment.MachineName; } catch { return false; } }
        private bool IsGpoManagedPolicy() { try { var ep = RegistryHelper.ReadValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Explorer", ""); var dp = RegistryHelper.ReadValue("HKLM", ActctrDefenderNotifKey, ""); return ep != null || dp != null; } catch { return false; } }
        private string ClassifyActctrWriteFailure(string errorOrMsg) { string msg = errorOrMsg ?? ""; if (msg.IndexOf("UnauthorizedAccess", StringComparison.OrdinalIgnoreCase) >= 0 || msg.IndexOf("access denied", StringComparison.OrdinalIgnoreCase) >= 0) return "BLOCKED: เธชเธดเธ—เธเธดเนเนเธกเนเธเธญ โ€” เธเธฃเธธเธ“เธฒเธฃเธฑเธเนเธเธเธฒเธเธฐ Administrator"; if (msg.IndexOf("GPO reverted", StringComparison.OrdinalIgnoreCase) >= 0) return "BLOCKED: เธ–เธนเธ GPO เธเธธเธก โ€” เธเนเธฒเธเธฐเธ–เธนเธเน€เธเธตเธขเธเธ—เธฑเธเธเธฅเธฑเธ"; return "BLOCKED: " + msg; }
        private Dictionary<string, string> LoadActctrBackup() { var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); try { if (File.Exists(ActctrBackupFile)) { foreach (var line in File.ReadAllText(ActctrBackupFile).Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)) { var parts = line.Split(new[] { '=' }, 2); if (parts.Length == 2) result[parts[0].Trim()] = parts[1].Trim(); } } } catch { } return result; }
        private void SaveActctrBackup(Dictionary<string, string> backup) { try { Directory.CreateDirectory(ActctrBackupDir); File.WriteAllLines(ActctrBackupFile, backup.Select(kv => kv.Key + "=" + kv.Value)); } catch { } }
        private List<string> EnumerateActctrCheckSubkeys(string checksRoot) { var result = new List<string>(); try { using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryHelper.PreferredView)) using (var rootKey = baseKey.OpenSubKey(checksRoot, writable: false)) { if (rootKey == null) return result; foreach (var name in rootKey.GetSubKeyNames()) result.Add(checksRoot + @"\" + name); } } catch { } return result; }
        private void RefreshActctrShell() { try { SHChangeNotify(0x8000000, 0, IntPtr.Zero, IntPtr.Zero); SendMessageTimeout((IntPtr)0xFFFF, 0x001A, IntPtr.Zero, IntPtr.Zero, 0x0002, 5000, out IntPtr _); } catch (Exception ex) { Log($"[ACTCTR] Shell refresh warning: {ex.Message}"); } }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)] private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);


        private void ApplyUacToggle(CfgItemVm item, bool turnOn, bool showRestartMessage = true)
        {
            // โ”€โ”€โ”€ Win7RegistryAdapter integration (Rule 09, Phase 3) โ”€โ”€โ”€
            // UAC uses same key on Win7 (EnableLUA under Policies\System) โ€” adapter confirms.
            string effKey = UacPolicyKey;
            if (OSCapabilityService.Current.IsWin7
                && Win7RegistryAdapter.TryGetWin7Equivalent(item.Id, out string w7Key, out string w7Val))
            {
                effKey = w7Key; // Same path, but explicit via adapter
                Log($"[Win7] {item.Id} remap: UAC key confirmed via adapter -> {effKey}\\{w7Val}");
            }

            var desiredValues = UacPolicyValues.ToDictionary(
                v => v.ValueName,
                v => turnOn ? v.DefaultValue : v.DisabledValue);

            var failures = new List<string>();

            foreach (var kv in desiredValues)
            {
                var (ok, msg) = RegistryHelper.WriteValue(
                    "HKLM", effKey, kv.Key, kv.Value, "DWORD", broadcast: false);

                if (!ok)
                {
                    failures.Add($"{kv.Key}: {msg}");
                    Log($"FAILED: {msg}");
                    continue;
                }

                var verify = RegistryHelper.ReadValue("HKLM", UacPolicyKey, kv.Key);
                if (!ValueEquals(verify, kv.Value))
                {
                    failures.Add($"{kv.Key}: registry still shows '{verify ?? "null"}' instead of '{kv.Value}'");
                    continue;
                }

                Log($">> OK: HKLM\\...\\{kv.Key} = {kv.Value}");
            }

            if (failures.Count > 0)
            {
                item.IsOn = !turnOn;
                ModernPopup.Error(Window.GetWindow(this),
                    "เน€เธเธฅเธตเนเธขเธ UAC เนเธกเนเธชเธณเน€เธฃเนเธเธเธฐ!",
                    "เน€เธเธตเธขเธเธเนเธฒ UAC เธฅเธ registry เนเธกเนเธเธฃเธเธ—เธธเธ key เธญเนเธฐ!\n\n" +
                    string.Join("\n", failures.Take(4)) +
                    "\n\nเธ•เธฃเธงเธเธชเธญเธเธ”เธตเน เธงเนเธฒเนเธเธฃเธฑเธเนเธเธ Administrator เธญเธขเธนเนเธเธฐ! เธเธญเธเนเธซเนเนเธฅเนเธงเธงเนเธฒเธญเธขเนเธฒเนเธซเนเธกเธฑเธเธเธฑเธ!");
                return;
            }

            item.IsOn = turnOn;
            // H2 hardening: the message must reflect the values actually written.
            // turnOn=true writes EnableLUA=0 / ConsentPromptBehaviorAdmin=0 โ’ "Never notify".
            // turnOn=false writes defaults (EnableLUA=1 / Consent=5) โ’ "restored to default".
            Log(turnOn
                ? ">> UAC set to Never notify / disabled."
                : ">> UAC restored to default (enabled).");
            Log(">> Note: UAC change requires a Windows REBOOT to take visible effect.");

            if (showRestartMessage)
            {
                ModernPopup.Info(Window.GetWindow(this),
                    "เธ•เนเธญเธเธฃเธตเธชเธ•เธฒเธฃเนเธ—เธเนเธญเธเธเธฐ!",
                    "UAC เธ–เธนเธเน€เธเธตเธขเธเน€เธฃเธตเธขเธเธฃเนเธญเธขเนเธฅเนเธง เนเธ•เนเธเธฐเธกเธตเธเธฅเธเนเธ•เนเธญเน€เธกเธทเนเธญเธฃเธตเธชเธ•เธฒเธฃเนเธ— Windows เนเธฅเนเธงเน€เธ—เนเธฒเธเธฑเนเธเธเธฐ!\n\n" +
                    "เธฃเธตเธชเธ•เธฒเธฃเนเธ—เน€เธญเธเนเธฅเนเธงเธเธฑเธเธฅเนเธฐ... เธเธฑเธเนเธกเนเนเธ”เนเนเธเธฃเนเธฒเธขเธซเธฃเธญเธ เนเธ•เนเธฃเธฐเธเธเน€เธเธฒเธเนเธ—เธณเธเธฒเธเนเธเธเธเธตเนเธกเธฒเธ•เธฑเนเธเนเธ•เนเนเธฃเธ!");
            }
        }

        // โ”€โ”€ B-3 Phase 2: unified per-item registry restore (SysDef + OriDef) โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        // `wantDelete` = the snapshot recorded this value as ABSENT at first run, so the
        // only true "restore" of the pre-app/original state is DELETE (not a synthetic
        // default write). Every write/delete is try/catch + Classified + [VERIFY]; a single
        // item never aborts the batch. Returns "OK" or "BLOCKED".
        private string RestoreRegistryValue(CfgItemVm item, object desiredValue, bool wantDelete)
        {
            if (wantDelete)
            {
                try
                {
                    // H4 hardening: explicit per-item snapshot-path decision log.
                    Log($"[RESTORE] {item.Id}: absent in snapshot -> DELETE value ({item.Hive}\\{item.Key}\\{item.ValueName}).");
                    var (dOk, dMsg) = RegistryHelper.DeleteValue(item.Hive, item.Key, item.ValueName);
                    if (dOk)
                    {
                        var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                        Log($"[VERIFY] {item.Id}: delete OK (actual={actual ?? "null"})");
                        item.IsOn = IsExplorerItem(item) ? ComputeExplorerIsOn(item, null) : ComputeIsOn(item, null);
                        item.IsBlocked = false; item.IsPending = false;
                        return "OK";
                    }
                    var classified = ClassifyWriteFailure(item, dMsg);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
                    return "BLOCKED";
                }
                catch (Exception ex)
                {
                    var classified = ClassifyWriteFailure(item, ex.Message);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    item.IsBlocked = true; item.IsPending = false;
                    return "BLOCKED";
                }
            }
            try
            {
                // ACL-locked WU services + ALL Security/RequiresAclBypass keys must use the
                // take-ownership bypass path โ€” never a plain write for Defender keys.
                var (ok, msg) = (IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security")
                    ? RegistryHelper.WriteValueWithAclBypass(item.Hive, item.Key, item.ValueName, desiredValue, item.ValueType)
                    : RegistryHelper.WriteValue(item.Hive, item.Key, item.ValueName, desiredValue, item.ValueType);
                var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                // H4 hardening: explicit per-item snapshot-path decision log (present branch).
                Log($"[RESTORE] {item.Id}: present in snapshot -> write {desiredValue ?? "null"} ({item.Hive}\\{item.Key}\\{item.ValueName}).");
                Log($"[VERIFY] {item.Id}: desired={desiredValue ?? "null"}, actual={actual ?? "null"}");
                item.IsOn = IsExplorerItem(item) ? ComputeExplorerIsOn(item, desiredValue) : ComputeIsOn(item, desiredValue);
                if (ok && actual?.ToString() == desiredValue?.ToString())
                {
                    item.IsBlocked = false; item.IsPending = false;
                    return "OK";
                }
                var reason = ok ? "verify mismatch" : msg;
                var classified = ClassifyWriteFailure(item, reason);
                Log($"BLOCKED: {item.Label}: {classified}");
                item.IsBlocked = true; item.IsPending = false;
                return "BLOCKED";
            }
            catch (Exception ex)
            {
                var classified = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classified}");
                item.IsBlocked = true; item.IsPending = false;
                return "BLOCKED";
            }
        }

        private void RestoreUacFromSnapshot(CfgItemVm item, Dictionary<string, object> snapshot)
        {
            int enableLua = SnapshotInt(snapshot, item.Id, 1);
            int fallbackConsent = enableLua == 0 ? 0 : 5;
            int fallbackSecure = enableLua == 0 ? 0 : 1;
            int fallbackInstaller = enableLua == 0 ? 0 : 1;

            var desiredValues = new Dictionary<string, int>
            {
                ["EnableLUA"] = enableLua,
                ["ConsentPromptBehaviorAdmin"] = SnapshotInt(snapshot, "uac_consent_prompt_behavior_admin", fallbackConsent),
                ["PromptOnSecureDesktop"] = SnapshotInt(snapshot, "uac_prompt_on_secure_desktop", fallbackSecure),
                ["EnableInstallerDetection"] = SnapshotInt(snapshot, "uac_enable_installer_detection", fallbackInstaller),
            };

            foreach (var kv in desiredValues)
                RegistryHelper.WriteValue("HKLM", UacPolicyKey, kv.Key, kv.Value, "DWORD", broadcast: false);

            var currentEnableLua = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "EnableLUA");
            var currentConsent = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "ConsentPromptBehaviorAdmin");
            var currentSecure = RegistryHelper.ReadValue("HKLM", UacPolicyKey, "PromptOnSecureDesktop");
            item.IsOn = ComputeUacIsOn(currentEnableLua, currentConsent, currentSecure);
        }

        private static bool IsDefenderEngineRunning()
        {
            try
            {
                var ps = Process.GetProcessesByName("MsMpEng");
                if (ps != null && ps.Length > 0)
                {
                    foreach (var p in ps) { try { p.Dispose(); } catch { } }
                    return true;
                }
            }
            catch { }
            try
            {
                using (var svc = new ServiceController("WinDefend"))
                    return svc.Status != ServiceControllerStatus.Stopped;
            }
            catch { return false; }
        }


        // โ”€โ”€ B-3 P6: DEFENDER MASTER CASCADE โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        /// <summary>
        /// B-3 P7 R2: when the Defender master (sec_defender) is queued OFF its
        /// cascade targets are auto-queued OFF through the SAME deferred queue AND
        /// locked + grayed (IsLocked=true, extreme-mode render semantics).
        /// Drive Exclusion / Device Encryption are NOT touched. Idempotent per action.
        /// Pre-slide states are saved for restore on unlock.
        /// </summary>
        private void CascadeSecuritySubItemsOff()
        {
            foreach (var id in SecurityCascadeOffIds)
            {
                var sub = _allItems.FirstOrDefault(i => i.Id == id);
                if (sub == null || !sub.IsCompatible) continue;
                if (sub.IsPending && !sub.PendingState) continue;      // already queued OFF
                if (!sub.IsOn && !sub.IsPending) continue;             // already OFF โ€” nothing to slide

                if (!_cascadeSavedStates.ContainsKey(id))
                    _cascadeSavedStates[id] = sub.IsOn;                // remember pre-cascade state

                sub.IsPending = true;
                sub.PendingState = false;
                sub.IsOn = false;
                sub.IsBlocked = false;
                sub.IsLocked = true;                                   // B-3 P7 R2: lock + gray
                _systemPendingStates[sub.Id] = false;
                Log($"[CASCADE] {sub.Id}: defender master OFF -> queued OFF + pending + LOCKED");
            }
            _securityMasterLock = true;
            _hasSystemPending = true;
        }

        /// <summary>B-3 P7 R2: master queued/flipped ON โ€” unlock every cascade row and
        /// cancel ONLY the OFF-queues this cascade itself created (rows the user had
        /// already queued OFF before the cascade keep their queue โ€” last-click-wins
        /// applies to the master click, not to independent user queues).</summary>
        private void UnlockSecuritySubItems()
        {
            foreach (var id in SecurityCascadeOffIds)
            {
                var sub = _allItems.FirstOrDefault(i => i.Id == id);
                if (sub == null) continue;

                bool wasSlidByCascade = _cascadeSavedStates.TryGetValue(id, out var savedState);
                if (wasSlidByCascade && sub.IsPending && !sub.PendingState)
                {
                    sub.IsPending = false;
                    sub.IsOn = savedState;                 // restore pre-cascade state
                    _systemPendingStates.Remove(sub.Id);
                    Log($"[UNLOCK] {sub.Id}: cascade OFF-queue cancelled, state restored to {(savedState ? "ON" : "OFF")}");
                }
                sub.IsLocked = false;
            }
            _cascadeSavedStates.Clear();
            _securityMasterLock = false;
            Log("[UNLOCK] security sub-toggles unlocked (defender master ON)");
        }

        /// <summary>B-3 P7 R2: on-load โ€” render the security sub-toggles locked when a
        /// DISABLED Defender is detected from the loaded registry state
        /// (sec_defender.IsOn == false). Queueing is NOT touched here.</summary>
        private void RefreshSecurityMasterLockFromRegistry()
        {
            var master = _allItems?.FirstOrDefault(IsSecurityMaster);
            if (master == null) return;

            bool lockSubs = !master.IsOn;
            foreach (var id in SecurityCascadeOffIds)
            {
                var sub = _allItems.FirstOrDefault(i => i.Id == id);
                if (sub != null) sub.IsLocked = lockSubs;
            }
            _securityMasterLock = lockSubs;
            if (lockSubs)
                Log("[LOCK] security sub-toggles locked (Defender disabled detected on load)");
        }

        /// <summary>
        /// RTP durability check (truthful): after writing DisableRealtimeMonitoring=1,
        /// wait 3s and re-read. Reverted by self-defense -> BLOCKED with the real reason.
        /// No fake OK, no background watcher.
        /// </summary>
        private bool VerifyRtpDurability(CfgItemVm item)
        {
            System.Threading.Thread.Sleep(3000);   // spec: wait 3s before re-read
            var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
            int asInt = 0;
            try { asInt = Convert.ToInt32(actual); } catch { }
            bool stillOff = asInt == 1;            // 1 = realtime monitoring disabled
            Log($"[VERIFY-DURABILITY] {item.Id}: after 3s re-read DisableRealtimeMonitoring={actual ?? "null"} " +
                $"({(stillOff ? "still off โ€” durable OK" : "reverted by Defender self-defense")})");
            return stillOff;
        }

        /// <summary>A2: runtime verification for win_defender โ€” engine must actually stop.</summary>
        private bool VerifyDefenderRuntimeDisabled(string itemId)
        {
            bool alive = IsDefenderEngineRunning();
            Log($"[VERIFY-RUNTIME] {itemId}: process={(alive ? "alive" : "dead")} (MsMpEng / WinDefend)");
            return !alive;
        }

        /// <summary>Phase 3 APPLY ALL sequencing: sec_tamper -> win_defender -> rtp -> rest.</summary>
        private List<string> GetOrderedSecurityIds()
        {
            var ordered = new List<string>();
            ordered.AddRange(SecurityOrderFirst.Where(id => _allItems.Any(i => i.Id == id)));
            ordered.AddRange(SecuritySubItemIds);
            return ordered;
        }

        /// <summary>Rank of an id inside the security sequence (unknown ids go last).</summary>
        private static int SecurityRank(string id, List<string> order)
        {
            var ix = order.IndexOf(id);
            return ix < 0 ? int.MaxValue : ix;
        }

        /// <summary>
        /// Applies ONE queued/re-applied security item through the Phase-3 truthful path.
        /// Command-type (sec_exclusion) routes to the exclusions machinery; registry rows
        /// route to ApplySecurityCatalogItem (ACL-bypass write + [VERIFY] + RTP durability +
        /// Defender runtime check). Returns "OK" | "BLOCKED" โ€” never throws upward.
        /// </summary>
        private string ApplyQueuedSecurityItem(CfgItemVm item, bool state)
        {
            try
            {
                if (item.Id == "sec_devdrive")
                {
                    // B-3 P7 R3: Dev Drive Protection via `fsutil devdrv` โ€” the documented
                    // OS control surface. Uses the EXISTING command path; every failure is
                    // classified truthfully (no fake OK, no silent gray).
                    bool devOk = ApplyDevDriveProtection(state);
                    item.IsPending = false;
                    item.IsBlocked = !devOk;
                    if (devOk)
                    {
                        item.IsOn = state;
                        Log($">> Dev Drive Protection {(state ? "ON (default filter policy โ€” AV attached)" : "OFF (detachable/performance mode)")}. Volumes updated: see [DEVDRIVE] lines above.");
                        return "OK";
                    }
                    return "BLOCKED";
                }
                else if (item.IsCmdType || item.Id == "sec_exclusion")
                {
                    var exclOk = new List<string>();
                    var exclBlocked = new List<string>();
                    bool anyOk = state
                        ? ApplyExclusionsOn(exclOk, exclBlocked)
                        : ApplyExclusionsOff(exclOk, exclBlocked);
                    item.IsPending = false;
                    item.IsBlocked = !anyOk;
                    if (anyOk)
                    {
                        item.IsOn = state;
                        Log($">> Exclusions {(state ? "added" : "removed")} ({exclOk.Count}): {string.Join(", ", exclOk)}");
                        return "OK";
                    }
                    Log("BLOCKED: sec_exclusion: " + string.Join(" | ", exclBlocked));
                    return "BLOCKED";
                }
                return ApplySecurityCatalogItem(item, state);
            }
            catch (Exception ex)
            {
                Log($"BLOCKED: {item.Id}: {ClassifyWriteFailure(item, ex.Message)}");
                item.IsPending = false;
                item.IsBlocked = true;
                return "BLOCKED";
            }
        }


        // โ”€โ”€ Exclusions (command-type item sec_exclusion) โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        // โ”€โ”€ B-3 P7 R3: Dev Drive Protection (command-type sec_devdrive) โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€โ”€
        // Microsoft documents `fsutil devdrv` as the control surface for Dev Drive
        // AV/filter policy โ€” there is no supported registry toggle. Implementation
        // reuses the EXISTING command path (ProcessHelper) and classifies every
        // failure truthfully via ClassifyWriteFailure (same pattern as sec_exclusion).
        /// <summary>Lists existing Dev Drive volumes via `fsutil devdrv query`
        /// (e.g. "D:\"). Returns an empty list when the command fails or none exist.</summary>
        private string ApplySecurityCatalogItem(CfgItemVm item, bool turnOn)
        {
            try
            {
                // B36 CASE B: enabling Tamper Protection (sec_tamper ON) is not scriptable -
                // the value is owned by the Windows Security platform and self-defense
                // reverts any external write. Guide the user to the Windows Security UI
                // (popup once per APPLY session) and dequeue so future APPLY ALL never
                // retries. `item.IsPending` gates the intercept so the re-apply pass
                // (already-ON items) never shows this popup for untouched toggles.
                if (item.Id == "sec_tamper" && turnOn && item.IsPending)
                {
                    FlagTamperEnableBlocked(item);
                    item.IsBlocked = true;
                    return "BLOCKED";
                }

                var desired = turnOn ? GetValueToApply(item, true) : GetValueToApply(item, false);
                Log($"[SECURITY] {item.Id}: {(turnOn ? "ON" : "OFF")} -> write {desired} ({item.Hive}\\{item.Key}\\{item.ValueName})");

                var (ok, msg) = RegistryHelper.WriteValueWithAclBypass(
                    item.Hive, item.Key, item.ValueName, desired, item.ValueType);
                var actual = RegistryHelper.ReadValue(item.Hive, item.Key, item.ValueName);
                Log($"[VERIFY] {item.Id}: desired={desired}, actual={actual ?? "null"}");

                if (!ok || actual?.ToString() != desired?.ToString())
                {
                    var classified = ClassifyWriteFailure(item, ok ? "verify mismatch" : msg);
                    Log($"BLOCKED: {item.Label}: {classified}");
                    MarkDefenderTpBlock(item, turnOn, classified, msg);
                    item.IsOn = turnOn;
                    item.IsPending = false;
                    item.IsBlocked = true;
                    return "BLOCKED";
                }

                // RTP durability: registry says OFF but Defender may revert within seconds.
                if (item.Id == "sec_rtp" && !turnOn && !VerifyRtpDurability(item))
                {
                    Log("BLOCKED: Real-Time Protection: RTP self-defense reverted the change. Requires Tamper Protection OFF first.");
                    MarkDefenderTpBlock(item, turnOn,
                        "BLOCKED: Real-Time Protection: RTP self-defense reverted the change. Requires Tamper Protection OFF first.");
                    item.IsOn = turnOn;        // B-3 P6 Task 4: KEEP desired position โ€” no silent snap-back
                    item.IsPending = false;
                    item.IsBlocked = true;     // red BLOCKED chip + reason logged above
                    return "BLOCKED";
                }

                // A2: win_defender โ€” engine must actually be gone, not just the registry key.
                if (IsSecurityMaster(item) && !turnOn && !VerifyDefenderRuntimeDisabled(item.Id))
                {
                    Log("BLOCKED: Windows Defender: Defender engine still active (MsMpEng running). Registry disable ignored on this build. TP must be OFF; reboot may be required.");
                    MarkDefenderTpBlock(item, turnOn,
                        "BLOCKED: Windows Defender: Defender engine still active (MsMpEng running). Registry disable ignored on this build. TP must be OFF; reboot may be required.");
                    item.IsOn = turnOn;        // B-3 P6 Task 4: KEEP desired position โ€” no silent snap-back
                    item.IsPending = false;
                    item.IsBlocked = true;     // red BLOCKED chip + reason logged above
                    return "BLOCKED";
                }

                item.IsOn = turnOn;
                item.IsPending = false;
                item.IsBlocked = false;

                // B-3 P7 R2: the Defender master cascades + LOCKS at QUEUE time
                // (CascadeSecuritySubItemsOff). The lock intentionally PERSISTS after
                // APPLY while the master stays OFF; flipping the master ON unlocks
                // (UnlockSecuritySubItems) and restores pre-cascade sub states.
                return "OK";
            }
            catch (Exception ex)
            {
                var classified = ClassifyWriteFailure(item, ex.Message);
                Log($"BLOCKED: {item.Label}: {classified}");
                MarkDefenderTpBlock(item, turnOn, classified, ex.Message);
                item.IsPending = false;
                item.IsBlocked = true;
                return "BLOCKED";
            }
        }

        /// <summary>Helper โ€” current ON/OFF state of a managed toggle by id.</summary>

    }
}
