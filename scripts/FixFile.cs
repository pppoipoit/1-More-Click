using System;
using System.IO;
using System.Text;

class FixFile
{
    static void Main()
    {
        string path = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        string content = File.ReadAllText(path, Encoding.Unicode);
        
        // Fix the specific problematic lines
        content = content.Replace(
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";",
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";");
        
        content = content.Replace(
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \\\"CHECKED\\\" : \\\"UNCHECKED\\\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");",
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");");
        
        content = content.Replace(
            "DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");",
            "DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");");
        
        content = content.Replace(
            "Log($\">> OK: actctr_off set to {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} (all 4 groups verified)\");",
            "Log($\">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)\");");
        
        content = content.Replace(
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");",
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");");
        
        // Remove leftover garbage lines
        content = content.Replace(
            "DebugActctrLog($\"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}\");\r\n\r\n                \r\n                \r\n                item.IsOn = turnOn;\r\n                \r\n                \r\n                \r\n            {\r\n                \r\n                \r\n                \r\n        {",
            "");
        
        File.WriteAllText(path, content, Encoding.Unicode);
        Console.WriteLine("Fixed!");
    }
}