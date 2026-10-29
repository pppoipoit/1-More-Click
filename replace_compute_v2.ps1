$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$old = "        private bool ComputeActctrIsOn()`n        {`n            try`n            {`n                // B1c: HideSCAHealth is the proven switch (see ActctrPolicyKey).`n                //   1 = notifications disabled (OFF), 0 = enabled (ON).`n                //   Missing value = Windows factory state = notifications enabled = ON.`n                var raw = RegistryHelper.ReadValue(\"HKCU\", ActctrPolicyKey, ActctrValueName);`n                bool isOn = !ValueEquals(raw, 1);`n                Log($\"[LOAD] actctr_off: {ActctrValueName}={raw ?? \"null\"} -> IsOn={isOn}\");`n                return isOn;`n            }`n            catch (Exception ex)`n            {`n                Log($\"[LOAD] actctr_off: ERROR reading registry: {ex.Message}\");`n                return true;`n            }`n        }"
$new = "        private bool ComputeActctrIsOn()`n        {`n            try`n            {`n                // Tier 1: Master notification channel`n                var masterRaw = RegistryHelper.ReadValue(\"HKCU\", ActctrNotifBaseKey, ActctrNotifValueName);`n                if (masterRaw != null)`n                {`n                    bool isOn = ValueEquals(masterRaw, 1);`n                    Log($\"[LOAD] actctr_off: master {ActctrNotifValueName}={masterRaw} -> IsOn={isOn}\");`n                    return isOn;`n                }`n`n                // Tier 2: Legacy HideSCAHealth`n                var hideRaw = RegistryHelper.ReadValue(\"HKCU\", ActctrPolicyKey, ActctrValueName);`n                // HideSCAHealth: 1 = notifications DISABLED (OFF), 0 = ENABLED (ON), missing = factory = ON`n                bool isOn = hideRaw == null || !ValueEquals(hideRaw, 1);`n                Log($\"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}\");`n                return isOn;`n            }`n            catch (Exception ex)`n            {`n                Log($\"[LOAD] actctr_off: ERROR reading registry: {ex.Message}\");`n                return true; // Factory default = ON`n            }`n        }"
if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host "Replaced ComputeActctrIsOn"
} else {
    Write-Host "Pattern not found"
    # Try to find it
    $idx = $content.IndexOf("private bool ComputeActctrIsOn()")
    if ($idx -ge 0) {
        Write-Host "Found at index $idx"
        Write-Host $content.Substring($idx, 500)
    }
}