// B32 WYSIWYG export — backend round-trip test (no UI required).
// Verifies the exported payload contract with the SHIPPED Newtonsoft.Json.dll:
//   { appVersion, profileVersion:"1.2.0", timestamp, items:[{Id,Category,IsOn,Value}] }
// Simulates the B32 overlay result (pending-overlaid + live items) and both
// import-compatible shapes (wrapper object + legacy root list).
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

public class ExportItem { public string Id; public string Category; public bool IsOn; public object Value; }
public class Payload { public string appVersion; public string profileVersion; public string timestamp; public List<ExportItem> items; }

public static class Test
{
    public static int Main()
    {
        // B32 overlay simulation: uac_off pending=true, wu_never pending=false,
        // show_ext has no pending entry (exported = live).
        var items = new List<ExportItem> {
            new ExportItem { Id="uac_off",  Category="system",   IsOn=true,  Value=0 },
            new ExportItem { Id="wu_never", Category="wu",       IsOn=false, Value=4 },
            new ExportItem { Id="show_ext", Category="explorer", IsOn=true,  Value=1 }
        };
        var payload = new Payload { appVersion="1.1.0", profileVersion="1.2.0",
                                    timestamp="2026-08-29 19:05:00", items=items };

        string json = JsonConvert.SerializeObject(payload, Formatting.Indented);
        Console.WriteLine("--- serialized wrapper payload ---");
        Console.WriteLine(json);

        var parsed = JsonConvert.DeserializeObject<Payload>(json);
        Console.WriteLine("--- parse check ---");
        Console.WriteLine("items.Count=" + parsed.items.Count + " profileVersion=" + parsed.profileVersion);
        foreach (var it in parsed.items)
            Console.WriteLine("item " + it.Id + ": IsOn=" + it.IsOn + ", Value=" + it.Value);

        // import path also accepts legacy root-list profiles (unchanged in B32)
        var legacy = JsonConvert.DeserializeObject<List<ExportItem>>(
            JsonConvert.SerializeObject(items));
        Console.WriteLine("legacy root-list parse OK: count=" + legacy.Count);

        bool pass = parsed.items.Count == 3
                 && parsed.profileVersion == "1.2.0"
                 && legacy.Count == 3;
        Console.WriteLine(pass ? "RESULT: PASS" : "RESULT: FAIL");
        return pass ? 0 : 1;
    }
}
