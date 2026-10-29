using System;
using System.IO;
using System.Text;

class FixFile
{
    static void Main()
    {
        string path = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        string content = File.ReadAllText(path, Encoding.Unicode);
        
        // Fix 1: DebugActctrLog method string interpolation
        content = content.Replace(
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";",
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";");
        
        // Fix 2: GRP3 blob DebugActctrLog
        content = content.Replace(
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \\\"CHECKED\\\" : \\\"UNCHECKED\\\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");",
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");");
        
        // Fix 3: GRP3 Log
        content = content.Replace(
            "Log($\">> OK: GRP3 {entry.Label} = {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} (verified)\");",
            "Log($\">> OK: GRP3 {entry.Label} = {(turnOn ? \"ON\" : \"OFF\")} (verified)\");");
        
        // Fix 4: actctr_off Log
        content = content.Replace(
            "Log($\">> OK: actctr_off set to {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} (all 4 groups verified)\");",
            "Log($\">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)\");");
        
        // Fix 5: BLOCKED DebugActctrLog
        content = content.Replace(
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");",
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");");
        
        File.WriteAllText(path, content, Encoding.Unicode);
        Console.WriteLine("Fixed!");
    }
}