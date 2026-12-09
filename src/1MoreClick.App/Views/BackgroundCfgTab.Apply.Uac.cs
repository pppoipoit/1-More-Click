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
using OneMoreClick.Services.ActionCenter;

namespace OneMoreClick.Views
{
    public partial class BackgroundCfgTab : UserControl
    {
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

        private bool ComputeActctrIsOn() => ActionCenterService.ComputeIsOn(msg => Log(msg));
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

        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
            => ActionCenterService.ApplyToggle(item, turnOn, msg => Log(msg), _applyMessages);

        // โ•โ•โ• actctr_off helpers (Spec) โ•โ•โ•
        private void RefreshActctrShell()
            => ActionCenterService.RefreshShell(msg => Log(msg));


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
                    "เปลี่ยน UAC ไม่สำเร็จนะ!",
                    "เขียนค่า UAC ลง registry ไม่ครบทุก key อ่ะ!\n\n" +
                    string.Join("\n", failures.Take(4)) +
                    "\n\nตรวจสอบดีๆ ว่าแกรันแบบ Administrator อยู่นะ! บอกให้แล้วว่าอย่าให้มันพัง!");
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
                    "ต้องรีสตาร์ทก่อนนะ!",
                    "UAC ถูกเขียนเรียบร้อยแล้ว แต่จะมีผลก็ต่อเมื่อรีสตาร์ท Windows แล้วเท่านั้นนะ!\n\n" +
                    "รีสตาร์ทเองแล้วกันล่ะ... ฉันไม่ได้ใจร้ายหรอก แต่ระบบเขาก็ทำงานแบบนี้มาตั้งแต่แรก!");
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
    }
}
