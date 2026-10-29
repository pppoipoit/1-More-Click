$content = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [Text.Encoding]::Unicode)

# Remove the old duplicate code block (lines 2947-2966 in the corrupted version)
$content = $content -replace 'DebugActctrLog\$\"--- ApplyActctrToggle START ---\"\);\r\n\s*DebugActctrLog\$\"Requested state: \{\(turnOn \? \\\"ON/enabled\\\" : \\\"OFF/disabled\\\"\)\}\"\);\r\n\s*// Use ActionCenterManager to write to HKLM\\\\Action Center\\\\Checks\r\n\s*OneMoreClick\.Models\.ActionCenterManager\.ExecuteToggleAction\(turnOn\);\r\n\s*item\.IsOn = turnOn;\r\n\s*Log\(\$\">> OK: Action Center checkboxes updated \(\" \+ \(turnOn \? \"ON\" : \"OFF\"\) \+ \"\)\"\);\r\n\s*DebugActctrLog\(\$\"Action Center updated: \" \+ \(turnOn \? \"ON\" : \"OFF\"\)\);\r\n\s*DebugActctrLog\$\"--- ApplyActctrToggle END ---\"\);\r\n\s*\}\r\n\s*catch \(Exception ex\)\r\n\s*\{\r\n\s*Log\(\$\"\[APPLY\] actctr_off: EXCEPTION: \{ex\.GetType\(\)\.Name\}: \{ex\.Message\}\"\);\r\n\s*DebugActctrLog\(\$\"EXCEPTION: \{ex\.GetType\(\)\.Name\}: \{ex\.Message\}\"\);\r\n\s*DebugActctrLog\(\$\"StackTrace: \{ex\.StackTrace\}\"\);\r\n\s*item\.IsOn = !turnOn;\r\n\s*\}\r\n\s*\}', ''

# Add the GRP3, GRP4, and ending code after the GRP2 loop
$newCode = @'
            // ====== GRP3: 11 CheckSetting binary blobs (Security and Maintenance Checks) ======
            foreach (var secEntry in RegistryCatalog.SecurityMaintenance)
            {
                string entryId = secEntry.Key;
                var entry = secEntry.Value;

                if (entryId == "actctr_off") continue;
                if (ActctrGrayedIds.Contains(entryId)) continue;

                string subkey = SecurityMaintenanceChecksBase + "\\" + entry.Key + "\\CheckSetting";

                byte[] blob;
                if (turnOn)
                {
                    blob = entry.CheckedBlob;
                }
                else
                {
                    try
                    {
                        byte[] plaintext = DpapiHelper.CreateUncheckedPlaintext();
                        blob = DpapiHelper.Protect(plaintext);
                        DebugActctrLog($"[ACTCTR-DPAPI] Generated unchecked blob for {entryId}: {blob.Length} bytes");
                    }
                    catch (Exception ex)
                    {
                        Log($"[ACTCTR-DPAPI] CryptProtectData failed for {entryId}: {ex.Message}, using fallback");
                        blob = entry.UncheckedBlob;
                    }
                }

                var (okBlob, msgBlob) = RegistryHelper.WriteValue(
                    "HKCU", subkey, "CheckSetting", blob, "BINARY", broadcast: false);
                var verifyBlob = RegistryHelper.ReadValue("HKCU", subkey, "CheckSetting");
                var writtenBytes = verifyBlob as byte[];
                bool verifiedBlob = okBlob && writtenBytes != null && writtenBytes.SequenceEqual(blob);
                DebugActctrLog($"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}");
                if (verifiedBlob)
                    Log($">> OK: GRP3 {entry.Label} = {(turnOn ? \"ON\" : \"OFF\")} (verified)");
                else
                {
                    allVerified = false;
                    failures.Add($"GRP3 {entry.Label}: {msgBlob}");
                }
            }

            // ====== GRP4: Legacy HideSCAHealth (controls System Tray icon) ======
            var (okHide, msgHide) = RegistryHelper.WriteValue(
                "HKCU", ActctrPolicyKey, ActctrValueName, desiredHide, "DWORD", broadcast: false);
            var verifyHide = RegistryHelper.ReadValue("HKCU", ActctrPolicyKey, ActctrValueName);
            bool verifiedHide = okHide && ValueEquals(verifyHide, desiredHide);
            string verifyHideStr = verifyHide?.ToString() ?? "null";
            DebugActctrLog($"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}");
            if (verifiedHide)
                Log($">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desiredHide} (verified)");
            else
            {
                allVerified = false;
                failures.Add($"HideSCAHealth: {msgHide}");
            }

            if (allVerified)
            {
                item.IsOn = turnOn;
                Log($">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)");
            }
            else
            {
                item.IsOn = !turnOn;
                Log($"[BLOCKED] actctr_off: write/verify failed — {string.Join(\"; \", failures)}");
                DebugActctrLog($"BLOCKED: {string.Join(\"; \", failures)}");
            }

            DebugActctrLog("--- ApplyActctrToggle END ---");
        }
'@

$content = $content -replace '\}\s*// ====== GRP2: 11 sub-channels ======', '}'

# Insert the new code after the GRP2 loop
$content = $content -replace 'failures\.Add\$\"sub-channel \{subChannel\}: \{msgSub\}\"\);\s*\}\s*\}', 'failures.Add($"sub-channel {subChannel}: {msgSub}");' + "`r`n            }" + "`r`n" + $newCode

# Fix the DebugActctrLog method string interpolation
$content = $content -replace 'var line = \\$"\{DateTime\.Now:yyyy-MM-dd HH:mm:ss\.fff\} \{message\}"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'

[IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [Text.Encoding]::Unicode)
Write-Host 'Done'