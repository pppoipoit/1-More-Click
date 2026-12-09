using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using OneMoreClick.Core;

class LayoutStoreTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name
            + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
        if (!ok) fails++;
    }

    static string TempDir => Path.Combine(Path.GetTempPath(), "LayoutStoreTests_" + Guid.NewGuid().ToString("N"));

    static int Main()
    {
        // ---- Round-trip: save + load preserves widths/orders/visibility ----
        var dir1 = TempDir;
        Directory.CreateDirectory(dir1);
        var log1 = new List<string>();
        var store1 = new LayoutStore(dir1, s => log1.Add(s));

        store1.Record("SOURCE", "Name", 280.0, 0, true);
        store1.Record("SOURCE", "Size", 105.0, 1, true);
        store1.Record("SOURCE", "Safety", 110.0, 4, true);
        store1.Save(); // force immediate
        store1.Load();

        Check("round-trip SOURCE Name width", store1.GetWidth("SOURCE", "Name") == 280.0,
            $"got={store1.GetWidth("SOURCE", "Name")}");
        Check("round-trip SOURCE Size width", store1.GetWidth("SOURCE", "Size") == 105.0,
            $"got={store1.GetWidth("SOURCE", "Size")}");
        Check("round-trip SOURCE Safety width", store1.GetWidth("SOURCE", "Safety") == 110.0,
            $"got={store1.GetWidth("SOURCE", "Safety")}");
        Check("round-trip SOURCE Safety visible", store1.GetVisible("SOURCE", "Safety") == true);
        Check("round-trip SOURCE Safety order", store1.GetOrder("SOURCE", "Safety") == 4,
            $"got={store1.GetOrder("SOURCE", "Safety")}");
        Check("round-trip unknown header returns null", store1.GetWidth("SOURCE", "Unknown") == null);
        Check("round-trip unknown list returns null", store1.GetWidth("NOPE", "Name") == null);

        // ---- Append new header after load ----
        store1.Record("SOURCE", "Type", 100.0, 2, true);
        store1.Save();
        var store1b = new LayoutStore(dir1, s => log1.Add(s));
        store1b.Load();
        Check("append new header persisted", store1b.GetWidth("SOURCE", "Type") == 100.0);

        // ---- Corrupt file -> defaults + one log line ----
        var dir2 = TempDir;
        Directory.CreateDirectory(Path.Combine(dir2, "config"));
        File.WriteAllText(Path.Combine(dir2, "config", "ui_layout.json"), "{{{ not valid json }}");
        var log2 = new List<string>();
        var store2 = new LayoutStore(dir2, s => log2.Add(s));
        store2.Load();
        Check("corrupt file: width null", store2.GetWidth("SOURCE", "Name") == null);
        Check("corrupt file: at least one log line", log2.Count >= 1 &&
            log2.Exists(l => l.Contains("corrupt")),
            $"log lines={log2.Count}");

        // ---- Missing file -> defaults + one log line ----
        var dir3 = TempDir;
        Directory.CreateDirectory(dir3);
        var log3 = new List<string>();
        var store3 = new LayoutStore(dir3, s => log3.Add(s));
        store3.Load();
        Check("missing file: width null", store3.GetWidth("SOURCE", "Name") == null);
        Check("missing file: at least one log line", log3.Count >= 1 &&
            log3.Exists(l => l.Contains("not found")),
            $"log lines={log3.Count}");

        // ---- Clamp widths ----
        var dir4 = TempDir;
        Directory.CreateDirectory(dir4);
        var store4 = new LayoutStore(dir4);
        store4.Record("PLIST", "Name", 9999.0, 0, true); // absurdly wide
        store4.Record("PLIST", "Safety", 5.0, 6, true);   // below min
        store4.Save();
        var store4b = new LayoutStore(dir4);
        store4b.Load();
        Check("clamp: absurd high width clamped on load to MaxLayoutWidth",
            store4b.GetWidth("PLIST", "Name") == 4000.0,
            $"got={store4b.GetWidth("PLIST", "Name")}");
        Check("clamp: below-min width clamped on load to ColumnMinWidth",
            store4b.GetWidth("PLIST", "Safety") == ColumnLayoutController.ColumnMinWidth,
            $"got={store4b.GetWidth("PLIST", "Safety")}");

        // ---- Order restore ----
        var dir5 = TempDir;
        Directory.CreateDirectory(dir5);
        var store5 = new LayoutStore(dir5);
        store5.Record("PLIST", "Switch", 160.0, 5, true);
        store5.Record("PLIST", "Status", 90.0, 4, true);
        store5.Record("PLIST", "Date", 160.0, 3, true);
        store5.Save();
        var store5b = new LayoutStore(dir5);
        store5b.Load();
        Check("order: Switch=5", store5b.GetOrder("PLIST", "Switch") == 5);
        Check("order: Status=4", store5b.GetOrder("PLIST", "Status") == 4);
        Check("order: Date=3", store5b.GetOrder("PLIST", "Date") == 3);

        // ---- Guard: identical serialized payload -> no repeat write / no extra [LAYOUT] line ----
        var dir7 = TempDir;
        Directory.CreateDirectory(dir7);
        var log7 = new List<string>();
        var store7 = new LayoutStore(dir7, s => log7.Add(s));
        store7.Record("PLIST", "Name", 100.0, 0, true, "user-drag");
        store7.Save("user-drag"); // first save writes the payload
        store7.Record("PLIST", "Name", 100.0, 0, true, "user-drag"); // re-dirty with identical payload
        store7.Save("user-drag"); // payload identical to last saved -> skipped
        int saved7 = log7.Count(l => l.Contains("[LAYOUT] saved"));
        Check("guard: identical payload saved exactly once", saved7 == 1, $"count={saved7}");
        var store7b = new LayoutStore(dir7, s => log7.Add(s));
        store7b.Load();
        Check("guard: payload persisted intact", store7b.GetWidth("PLIST", "Name") == 100.0);

        // ---- Reason logging: auditable cause per save ----
        var dir8 = TempDir;
        Directory.CreateDirectory(dir8);
        var log8 = new List<string>();
        var store8 = new LayoutStore(dir8, s => log8.Add(s));
        store8.Record("PLIST", "Visibility", 90.0, 0, true, "visibility");
        store8.Save("visibility");
        store8.Record("PLIST", "Name", 100.0, 0, true, "close");
        store8.Save(); // default reason = close
        Check("reason: visibility logged", log8.Exists(l => l.Contains("reason=visibility")));
        Check("reason: close (default) logged", log8.Exists(l => l.Contains("reason=close")));

        // ---- Thread-safety: timer callback on ThreadPool thread must not touch UI ---
        var dir6 = TempDir;
        Directory.CreateDirectory(dir6);
        var log6 = new List<string>();
        var store6 = new LayoutStore(dir6, s => log6.Add(s));
        bool threadSaveThrew = false;
        Exception threadEx = null;
        var reset = new ManualResetEventSlim(false);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                // Trigger save path from ThreadPool thread (simulates timer callback)
                store6.Record("PLIST", "Name", 150.0, 0, true);
                // Wait for debounce timer (500ms) to fire DoSave on this same thread
                reset.Wait(2000);
            }
            catch (Exception ex)
            {
                threadSaveThrew = true;
                threadEx = ex;
            }
        });
        // Give the timer callback time to run on the ThreadPool thread
        reset.Set();
        Thread.Sleep(800);
        bool fileWritten = File.Exists(Path.Combine(dir6, "config", "ui_layout.json"));
        bool loggerInvoked = log6.Exists(l => l.Contains("saved"));
        Check("thread-safety: no exception on ThreadPool save", !threadSaveThrew,
            threadSaveThrew ? threadEx?.ToString() : "");
        Check("thread-safety: file written after ThreadPool save", fileWritten);
        Check("thread-safety: logger invoked after ThreadPool save", loggerInvoked);

        // ---- C.4b: array migration validation (plausible → migrated + validated + written back) ----
        var dir9 = TempDir;
        Directory.CreateDirectory(Path.Combine(dir9, "config"));
        File.WriteAllText(Path.Combine(dir9, "config", "ui_layout.json"),
            @"[[""PLIST"",""Name"",220.0,0,true],[""PLIST"",""Size"",90.0,1,true],[""PLIST"",""Safety"",60.0,2,true]]");
        var log9 = new List<string>();
        var store9 = new LayoutStore(dir9, s => log9.Add(s));
        store9.Load();
        Check("array migration: PLIST Name width migrated", store9.GetWidth("PLIST", "Name") == 220.0,
            $"got={store9.GetWidth("PLIST", "Name")}");
        Check("array migration: PLIST Size width migrated", store9.GetWidth("PLIST", "Size") == 90.0);
        Check("array migration: PLIST Safety width migrated", store9.GetWidth("PLIST", "Safety") == 60.0);
        Check("array migration: migrated array→object logged", log9.Exists(l => l.Contains("migrated array→object")));
        string written9 = File.ReadAllText(Path.Combine(dir9, "config", "ui_layout.json"));
        Check("array migration: file written back as object schema", written9.TrimStart().StartsWith("{"));
        Check("array migration: version 2 persisted", written9.Contains("\"Version\": 2"));

        // ---- C.4b: implausible array (width out of [60,4000]) → rejected + defaults + no write-back ----
        var dir10 = TempDir;
        Directory.CreateDirectory(Path.Combine(dir10, "config"));
        File.WriteAllText(Path.Combine(dir10, "config", "ui_layout.json"), @"[[""PLIST"",""Name"",50000.0,0,true]]");
        var log10 = new List<string>();
        var store10 = new LayoutStore(dir10, s => log10.Add(s));
        store10.Load();
        Check("implausible array: width out of range → width null", store10.GetWidth("PLIST", "Name") == null);
        Check("implausible array: migration rejected logged", log10.Exists(l => l.Contains("migration rejected")));
        string still10 = File.ReadAllText(Path.Combine(dir10, "config", "ui_layout.json"));
        Check("implausible array: no write-back (file still array)", still10.TrimStart().StartsWith("["));

        // ---- C.4b: implausible array (duplicate order per list) → rejected + defaults ----
        var dir11 = TempDir;
        Directory.CreateDirectory(Path.Combine(dir11, "config"));
        File.WriteAllText(Path.Combine(dir11, "config", "ui_layout.json"),
            @"[[""PLIST"",""Name"",100.0,0,true],[""PLIST"",""Size"",90.0,0,true]]");
        var store11 = new LayoutStore(dir11);
        store11.Load();
        Check("implausible array: duplicate order → width null", store11.GetWidth("PLIST", "Name") == null);

        // ---- C.4b: implausible array (empty header) → rejected + defaults ----
        var dir12 = TempDir;
        Directory.CreateDirectory(Path.Combine(dir12, "config"));
        File.WriteAllText(Path.Combine(dir12, "config", "ui_layout.json"), @"[[""PLIST"","",100.0,0,true]]");
        var store12 = new LayoutStore(dir12);
        store12.Load();
        Check("implausible array: empty header → width null", store12.GetWidth("PLIST", "Name") == null);

        // ---- Hide/Show visibility round-trip (underlies column Hide/Show menu) ----
        {
            var dir = TempDir;
            Directory.CreateDirectory(dir);
            var log = new List<string>();
            var store = new LayoutStore(dir, s => log.Add(s));
            store.Record("SOURCE", "Name", 280.0, 0, true);
            store.Record("SOURCE", "Size", 105.0, 1, true);
            store.Record("SOURCE", "Safety", 110.0, 4, true);
            store.Save();

            var s2 = new LayoutStore(dir, s => log.Add(s));
            s2.Load();
            Check("hide/show: initial Size visible=true", s2.GetVisible("SOURCE", "Size") == true);

            // Hide Size: keep pre-hide width in store so Show can restore it, visible=false
            store.Record("SOURCE", "Size", 105.0, 1, false, "hide");
            store.Save("hide");
            var s3 = new LayoutStore(dir, s => log.Add(s));
            s3.Load();
            Check("hide/show: Size visible=false after hide", s3.GetVisible("SOURCE", "Size") == false,
                $"got={s3.GetVisible("SOURCE", "Size")}");
            Check("hide/show: Size width preserved=105", s3.GetWidth("SOURCE", "Size") == 105.0,
                $"got={s3.GetWidth("SOURCE", "Size")}");
            Check("hide/show: Name still visible=true", s3.GetVisible("SOURCE", "Name") == true);
            Check("hide/show: Safety still visible=true (mandatory never hidden)", s3.GetVisible("SOURCE", "Safety") == true);

            // Show Size: restore the stored width, visible=true
            store.Record("SOURCE", "Size", 105.0, 1, true, "show");
            store.Save("show");
            var s4 = new LayoutStore(dir, s => log.Add(s));
            s4.Load();
            Check("hide/show: Size visible=true after show", s4.GetVisible("SOURCE", "Size") == true);
            Check("hide/show: Size width restored=105", s4.GetWidth("SOURCE", "Size") == 105.0,
                $"got={s4.GetWidth("SOURCE", "Size")}");
            Check("hide/show: hide and show both logged",
                log.Exists(l => l.Contains("hide")) && log.Exists(l => l.Contains("show")));
        }

        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "LayoutStoreTests: ALL PASS" : fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }
}
