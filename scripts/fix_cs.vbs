Set fso = CreateObject("Scripting.FileSystemObject")
Set file = fso.OpenTextFile("e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs", 1, False, -1)  ' -1 = Unicode
content = file.ReadAll
file.Close

' Fix 1: GRP3 blob DebugActctrLog
content = Replace(content, "DebugActctrLog($""GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \""CHECKED\"" : \""UNCHECKED\""")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}"");", "DebugActctrLog($""GRP3 blob {entryId} ({entry.Label}): {(turnOn ? ""CHECKED"" : ""UNCHECKED"")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}"");")

' Fix 2: GRP4 DebugActctrLog
content = Replace(content, "DebugActctrLog($""GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}"");", "DebugActctrLog($""GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}"");")

' Fix 3: Log actctr_off set to ON/OFF
content = Replace(content, "Log($"">> OK: actctr_off set to {(turnOn ? \""ON\"" : \""OFF\""")} (all 4 groups verified)"");", "Log($"">> OK: actctr_off set to {(turnOn ? ""ON"" : ""OFF"")} (all 4 groups verified)"");")

' Fix 4: DebugActctrLog BLOCKED
content = Replace(content, "DebugActctrLog($""BLOCKED: {string.Join(\"", "; ", failures)}"");", "DebugActctrLog($""BLOCKED: {string.Join(""; "", failures)}"");")

' Fix 5: Remove leftover code - this is harder with simple Replace, skip for now

' Fix 6: Fix DebugActctrLog method string interpolation
content = Replace(content, "var line = $""{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}"";", "var line = $""{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}"";")

Set file = fso.OpenTextFile("e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs", 2, True, -1)  ' 2 = ForWriting, True = Create, -1 = Unicode
file.Write content
file.Close

WScript.Echo "Done"