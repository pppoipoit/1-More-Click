using System;
using System.IO;
using System.Text;

class FixCode
{
    static void Main()
    {
        string srcPath = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        string newMethodPath = @"e:\Project\1 More Click\1 More Click v0.5\scripts\applyactctr_newmethod.txt";
        
        string content = File.ReadAllText(srcPath, Encoding.UTF8);
        string newMethod = File.ReadAllText(newMethodPath, Encoding.UTF8);
        
        int startIdx = content.IndexOf("private void ApplyActctrToggle(CfgItemVm item, bool turnOn)");
        if (startIdx < 0) { Console.WriteLine("Method not found"); return; }
        
        string endMarker = "DebugActctrLog(\"--- ApplyActctrToggle END ---\");";
        int endMarkerIdx = content.IndexOf(endMarker, startIdx);
        if (endMarkerIdx < 0) { Console.WriteLine("End marker not found"); return; }
        
        int braceIdx = content.IndexOf('}', endMarkerIdx);
        if (braceIdx < 0) { Console.WriteLine("Closing brace not found"); return; }
        
        int endIdx = braceIdx + 1;
        
        Console.WriteLine($"Method found at {startIdx} to {endIdx}");
        
        string newContent = content.Substring(0, startIdx) + newMethod + content.Substring(endIdx);
        
        // Fix DebugActctrLog string interpolation
        newContent = newContent.Replace(
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";",
            "var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\";");
        
        File.WriteAllText(srcPath, newContent, Encoding.UTF8);
        Console.WriteLine("Replaced successfully!");
    }
}