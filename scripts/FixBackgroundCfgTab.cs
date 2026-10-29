using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

class FixBackgroundCfgTab
{
    static void Main()
    {
        string filePath = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        
        // Read with UTF-16 (Unicode) encoding as the file is UTF-16 BE with BOM
        string content = File.ReadAllText(filePath, Encoding.Unicode);
        
        // Fix 1: DebugActctrLog GRP3 blob line
        content = content.Replace(
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \\\"CHECKED\\\" : \\\"UNCHECKED\\\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");",
            "DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\");");
        
        // Fix 2: DebugActctrLog GRP4 line
        content = content.Replace(
            "DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");",
            "DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\");");
        
        // Fix 3: Log actctr_off set to ON/OFF
        content = content.Replace(
            "Log($\">> OK: actctr_off set to {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} (all 4 groups verified)\");",
            "Log($\">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)\");");
        
        // Fix 4: DebugActctrLog BLOCKED line
        content = content.Replace(
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");",
            "DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\");");
        
        // Fix 5: Remove leftover DebugActctrLog Requested state line
        content = content.Replace(
            "DebugActctrLog($\"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}\");\r\n\r\n                \r\n                \r\n                item.IsOn = turnOn;\r\n                \r\n                \r\n                \r\n            {\r\n                \r\n                \r\n                \r\n        {",
            "");
        
        // Fix 6: Fix the DebugActctrLog method string interpolation
        content = content.Replace(
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";",
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";");
        
        // Write back with UTF-16 encoding
        File.WriteAllText(filePath, content, Encoding.Unicode);
        Console.WriteLine("Fixed successfully!");
    }
}