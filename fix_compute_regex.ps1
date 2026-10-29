$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')

# Use regex to find and replace the ComputeActctrIsOn method
$pattern = 'private bool ComputeActctrIsOn\(\)\s*\{[\s\S]*?^\s{8}\}'
$replacement = @"
        private bool ComputeActctrIsOn()
        {
            try
            {
                // Tier 1: Master notification channel
                var masterRaw = RegistryHelper.ReadValue("HKCU", ActctrNotifBaseKey, ActctrNotifValueName);
                if (masterRaw != null)
                {
                    bool isOn = ValueEquals(masterRaw, 1);
                    Log($"[LOAD] actctr_off: master {ActctrNotifValueName}={masterRaw} -> IsOn={isOn}");
                    return isOn;
                }

                // Tier 2: Legacy HideSCAHealth
                var hideRaw = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
                // HideSCAHealth: 1 = notifications DISABLED (OFF), 0 = ENABLED (ON), missing = factory = ON
                bool isOn = hideRaw == null || !ValueEquals(hideRaw, 1);
                Log($"[LOAD] actctr_off: fallback HideSCAHealth={hideRaw ?? \"null\"} -> IsOn={isOn}");
                return isOn;
            }
            catch (Exception ex)
            {
                Log($"[LOAD] actctr_off: ERROR reading registry: {ex.Message}");
                return true; // Factory default = ON
            }
        }
"@

$newContent = [System.Text.RegularExpressions.Regex]::Replace($content, $pattern, $replacement, [System.Text.RegularExpressions.RegexOptions]::Multiline)
if ($newContent -ne $content) {
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
    Write-Host "Replaced ComputeActctrIsOn via regex"
} else {
    Write-Host "Regex did not match"
}