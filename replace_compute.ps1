$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$old = @"
        private bool ComputeActctrIsOn()
        {
            try
            {
                // B1c: HideSCAHealth is the proven switch (see ActctrPolicyKey).
                //   1 = notifications disabled (OFF), 0 = enabled (ON).
                //   Missing value = Windows factory state = notifications enabled = ON.
                var raw = RegistryHelper.ReadValue(\"HKCU\", ActctrPolicyKey, ActctrValueName);
                bool isOn = !ValueEquals(raw, 1);
                Log($\"[LOAD] actctr_off: {ActctrValueName}={raw ?? \"null\"} -> IsOn={isOn}\");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($\"[LOAD] actctr_off: ERROR reading registry: {ex.Message}\");
                return true;
            }
        }"
$new = @"
        private bool ComputeActctrIsOn()
        {
            try
            {
                // Tier 1: Master notification channel
                var masterRaw = RegistryHelper.ReadValue(\"HKCU\", ActctrNotifBaseKey, ActctrNotifValueName);
                if (masterRaw != null)
                {
                    bool isOn = ValueEquals(masterRaw, 1);
                    Log($\"[LOAD] actctr_off: master {ActctrNotifValueName}={masterRaw} -> IsOn={isOn}\");
                    return isOn;
                }

                // Tier 2: Legacy HideSCAHealth
                var hideRaw = RegistryHelper.ReadValue(\"HKCU\", ActctrPolicyKey, ActctrValueName);
                // HideSCAHealth: 1 = notifications DISABLED (OFF), 0 = ENABLED (ON), missing = factory = ON
                bool isOn = hideRaw == null || !ValueEquals(hideRaw, 1);
                Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($\"[LOAD] actctr_off: ERROR reading registry: {ex.Message}\");
                return true; // Factory default = ON
            }
        }"
if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host "Replaced ComputeActctrIsOn"
} else {
    Write-Host "Pattern not found"
}