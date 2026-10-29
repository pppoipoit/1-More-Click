Set fso = CreateObject("Scripting.FileSystemObject")
Set file = fso.OpenTextFile("e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs", 1, False, 65001)  ' 65001 = UTF-8
content = file.ReadAll
file.Close

' Fix 1: GRP3 DebugActctrLog line
content = Replace(content, "DebugActctrLog($""GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \""CHECKED\"" : \""UNCHECKED\""\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}"");", "DebugActctrLog($""GRP3 blob {entryId} ({entry.Label}): {(turnOn ? ""CHECKED"" : ""UNCHECKED"")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}"");")

' Fix 2: GRP3 Log line
content = Replace(content, "Log($"">> OK: GRP3 {entry.Label} = {(turnOn ? \""ON\"" : \""OFF\""\")} (verified)"");", "Log($">> OK: GRP3 {entry.Label} = {(turnOn ? ""ON"" : ""OFF"")} (verified)"");")

' Fix 3: GRP4 DebugActctrLog line
content = Replace(content, "DebugActctrLog($""GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}"");", "DebugActctrLog($""GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}"");")

' Fix 4: GRP4 Log line - fix double backslash
content = Replace(content, "Log($"">> OK: {ActctrPolicyKey}\\\{ActctrValueName} = {desiredHide} (verified)"");", "Log($"">> OK: {ActctrPolicyKey}\{ActctrValueName} = {desiredHide} (verified)"");")

' Fix 5: actctr_off Log line
content = Replace(content, "Log($"">> OK: actctr_off set to {(turnOn ? \""ON\"" : \""OFF\""\")} (all 4 groups verified)"");", "Log($"">> OK: actctr_off set to {(turnOn ? ""ON"" : ""OFF"")} (all 4 groups verified)"");")

' Fix 6: BLOCKED Log line
content = Replace(content, "Log($""[BLOCKED] actctr_off: write/verify failed — {string.Join(\"", "; ", failures)}"");", "Log($""[BLOCKED] actctr_off: write/verify failed — {string.Join(""; "", failures)}"");")

' Fix 7: BLOCKED DebugActctrLog line
content = Replace(content, "DebugActctrLog($""BLOCKED: {string.Join(""; "", failures)}"");", "DebugActctrLog($""BLOCKED: {string.Join(""; "", failures)}"");")

' Fix 8: Fix DebugActctrLog method string interpolation
content = Replace(content, "var line = $""{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}"";", "var line = $""{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}"";")

' Fix 9: Remove duplicate GRP1 code after DebugActctrLog method
content = Replace(content, "private void DebugActctrLog(string message)" & vbCrLf & "            bool verifiedMaster = okMaster && ValueEquals(verifyMaster, desiredNotif);" & vbCrLf & "            string verifyMasterStr = verifyMaster?.ToString() ?? ""null"";" & vbCrLf & "            DebugActctrLog($""GRP1 master: desired={desiredNotif} ok={okMaster} verify={verifyMasterStr} verified={verifiedMaster}"");" & vbCrLf & "            if (verifiedMaster)" & vbCrLf & "                Log($"">> OK: master notification channel {ActctrNotifValueName}={desiredNotif} (verified)"");" & vbCrLf & "            else" & vbCrLf & "            {" & vbCrLf & "                allVerified = false;" & vbCrLf & "                failures.Add($""master {ActctrNotifValueName}: {msgMaster}"");" & vbCrLf & "            }", "private void DebugActctrLog(string message)" & vbCrLf & "        {")

Set file = fso.OpenTextFile("e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs", 2, True, 65001)  ' 2 = ForWriting, True = Create, 65001 = UTF-8
file.Write content
file.Close

WScript.Echo "Done"