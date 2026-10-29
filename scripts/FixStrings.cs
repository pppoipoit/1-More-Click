using System;
using System.IO;
using System.Text;

class FixStrings
{
    static void Main()
    {
        string path = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        string content = File.ReadAllText(path, Encoding.UTF8);
        
        // Fix 1: GRP3 DebugActctrLog
        content = content.Replace(
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \\\"CHECKED\\\" : \\\"UNCHECKED\\\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");",
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");");
        
        // Fix 2: GRP3 Log
        content = content.Replace(
            "Log($\">> OK: GRP3 {entry.Label} = {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} (verified)\");",
            "Log($\">> OK: GRP3 {entry.Label} = {(turnOn ? \"ON\" : \"OFF\")} (verified)\");");
        
        // Fix 3: GRP4 DebugActctrLog
        content = content.Replace(
            "DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");",
            "DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");");
        
        // Fix 4: GRP4 Log - double backslash
        content = content.Replace(
            "Log($\">> OK: {ActctrPolicyKey}\\\\{ActctrValueName} = {desiredHide} (verified)\");",
            "Log($\">> OK: {ActctrPolicyKey}\\{ActctrValueName} = {desiredHide} (verified)\");");
        
        // Fix 5: actctr_off Log
        content = content.Replace(
            "Log($\">> OK: actctr_off set to {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} (all 4 groups verified)\");",
            "Log($\">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)\");");
        
        // Fix 6: BLOCKED Log
        content = content.Replace(
            "Log($\"[BLOCKED] actctr_off: write/verify failed — {string.Join(\\\"; \\\", failures)}\");",
            "Log($\"[BLOCKED] actctr_off: write/verify failed — {string.Join(\"; \", failures)}\");");
        
        // Fix 7: BLOCKED DebugActctrLog
        content = content.Replace(
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");",
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");");
        
        // Fix 8: DebugActctrLog method string interpolation
        content = content.Replace(
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";",
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";");
        
        // Fix 9: Remove duplicate GRP1 code after DebugActctrLog method
        // This is more complex - skip for now
        
        File.WriteAllText(path, content, Encoding.UTF8);
        Console.WriteLine("Fixed!");
    }
}