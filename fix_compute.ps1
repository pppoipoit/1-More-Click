$content = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')

# Fix ComputeActctrIsOn method
$old = @"
        /// <summary>
        /// 2-tier read for actctr_off (Security & Maintenance Notification):
        ///   Tier 1: GRP1 — Master notification channel Enabled (HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled)
        ///   Tier 2: GRP4 — Legacy HideSCAHealth (HKCU\...\Policies\Explorer\HideSCAHealth)
        /// Missing value = factory default = ON (notifications enabled).
        /// REMOVED: Tier 2 GRP2 sub-channels (fake human-readable keys — Windows ignores them)
        /// REMOVED: GRP3 CheckSetting blobs (DPAPI-encrypted, per-machine, cross-machine incompatible)
        /// </summary>
                /// <summary>
        /// 2-tier read for actctr_off (Security & Maintenance Notification):
        ///   Tier 1: GRP1 — Master notification channel Enabled (HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled)
        ///   Tier 2: GRP4 — Legacy HideSCAHealth (HKCU\...\Policies\Explorer\HideSCAHealth)
        /// Missing value = factory default = ON (notifications enabled).
        /// REMOVED: Tier 2 GRP2 sub-channels (fake human-readable keys — Windows ignores them)
        /// REMOVED: GRP3 CheckSetting blobs (DPAPI-encrypted, per-machine, cross-machine incompatible)
        /// </summary>
        private bool ComputeActctrIsOn()
        {
            try
            {
                // Tier 1: Master notification channel
                var masterRaw = RegistryHelper.ReadValue(""HKCU"", ActctrNotifBaseKey, ActctrNotifValueName);
                if (masterRaw != null)
                {
                    bool isOn = ValueEquals(masterRaw, 1);
                    Log($""[LOAD] actctr_off: master {ActctrNotifValueName}={masterRaw} -> IsOn={isOn}"");
                    return isOn;
                }

                // Tier 2: Legacy HideSCAHealth
                var hideRaw = RegistryHelper.ReadValue(""HKCU"", ActctrPolicyKey, ActctrValueName);
                // HideSCAHealth: 1 = notifications DISABLED (OFF), 0 = ENABLED (ON), missing = factory = ON
                bool isOn = hideRaw == null || !ValueEquals(hideRaw, 1);
                Log($""[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \""null\""} -> IsOn={isOn}"");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($""[LOAD] actctr_off: ERROR reading registry: {ex.Message}"");
                return true; // Factory default = ON
            }
        }ctctrPolicyKey, ActctrValueName);
                        // HideSCAHealth: 1 = notifications DISABLED (OFF), 0 = ENABLED (ON), missing = factory = ON
                        isOn = !ValueEquals(hideRaw, 1);
                        Log($""[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \""null\""} -> IsOn={isOn}"");
                    }
                }

                Log($""[LOAD] actctr_off: final IsOn={isOn}"");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($""[LOAD] actctr_off: ERROR reading registry: {ex.Message}"");
                return true; // Factory default = ON
            }
        }

        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
"@

$new = @"
        /// <summary>
        /// 2-tier read for actctr_off (Security & Maintenance Notification):
        ///   Tier 1: GRP1 — Master notification channel Enabled (HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled)
        ///   Tier 2: GRP4 — Legacy HideSCAHealth (HKCU\...\Policies\Explorer\HideSCAHealth)
        /// Missing value = factory default = ON (notifications enabled).
        /// REMOVED: Tier 2 GRP2 sub-channels (fake human-readable keys — Windows ignores them)
        /// REMOVED: GRP3 CheckSetting blobs (DPAPI-encrypted, per-machine, cross-machine incompatible)
        /// </summary>
        private bool ComputeActctrIsOn()
        {
            try
            {
                // Tier 1: Master notification channel
                var masterRaw = RegistryHelper.ReadValue(""HKCU"", ActctrNotifBaseKey, ActctrNotifValueName);
                if (masterRaw != null)
                {
                    bool isOn = ValueEquals(masterRaw, 1);
                    Log($""[LOAD] actctr_off: master {ActctrNotifValueName}={masterRaw} -> IsOn={isOn}"");
                    return isOn;
                }

                // Tier 2: Legacy HideSCAHealth
                var hideRaw = RegistryHelper.ReadValue(""HKCU"", ActctrPolicyKey, ActctrValueName);
                // HideSCAHealth: 1 = notifications DISABLED (OFF), 0 = ENABLED (ON), missing = factory = ON
                bool isOn = hideRaw == null || !ValueEquals(hideRaw, 1);
                Log($""[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \""null\""} -> IsOn={isOn}"");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($""[LOAD] actctr_off: ERROR reading registry: {ex.Message}"");
                return true; // Factory default = ON
            }
        }

        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
"@

if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host 'Fixed ComputeActctrIsOn'
} else {
    Write-Host 'Pattern not found'
}