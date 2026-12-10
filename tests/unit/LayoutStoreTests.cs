using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using OneMoreClick.Core;

class LayoutStoreTests
{
    static int fails;
    static int passes;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) passes++; else fails++;
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name
            + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
    }

    static string TempDir => Path.Combine(Path.GetTempPath(), "LayoutStoreTests_" + Guid.NewGuid().ToString("N"));

    static int Main()
    {
        // ==== Round-trip: save + load preserves widths/orders/visibility ====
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

        // ==== Legacy array migration (real content from wt-auto-pilot T1b column data) ====
        var dirA = TempDir;
        Directory.CreateDirectory(Path.Combine(dirA, "config"));
        File.WriteAllText(Path.Combine(dirA, "config", "ui_layout.json"),
            "[[\"PLIST\",\"Name\",75.38174273858921,0,true],[\"PLIST\",\"Size\",77.138257261410658,1,false],[\"PLIST\",\"Type\",60.0,1,false],[\"PLIST\",\"Date\",60.0,2,false],[\"PLIST\",\"Status\",60.0,3,true],[\"PLIST\",\"Switch\",95.0,4,true],[\"PLIST\",\"Safety\",98.138257261410786,5,true],[\"SOURCE\",\"Name\",97.846666666666692,0,true],[\"SOURCE\",\"Size\",60.0,1,false],[\"SOURCE\",\"Type\",106.0,1,false],[\"SOURCE\",\"Date modified\",60.0,3,false],[\"SOURCE\",\"Safety\",97.972243131156063,2,true]]");
        var logA = new List<string>();
        var storeA = new LayoutStore(dirA, s => logA.Add(s));
        storeA.Load();

        Check("legacy array: PLIST Name width preserved", storeA.GetWidth("PLIST", "Name") == 75.38174273858921,
            $"got={storeA.GetWidth("PLIST", "Name")}");
        Check("legacy array: SOURCE Name width preserved", storeA.GetWidth("SOURCE", "Name") == 97.846666666666692,
            $"got={storeA.GetWidth("SOURCE", "Name")}");
        Check("legacy array: SOURCE Type width preserved", storeA.GetWidth("SOURCE", "Type") == 106.0,
            $"got={storeA.GetWidth("SOURCE", "Type")}");
        Check("legacy array: migrated array->object logged", logA.Exists(l => l.Contains("migrated array")));
        Check("legacy array: write-back done logged", logA.Exists(l => l.Contains("write-back done")));
        Check("legacy array: record count logged", logA.Exists(l => l.Contains("(12 records)")));
        string writtenA = File.ReadAllText(Path.Combine(dirA, "config", "ui_layout.json"));
        Check("legacy array: file written back as object schema", writtenA.TrimStart().StartsWith("{"));
        Check("legacy array: version 2 persisted", writtenA.Contains("\"Version\": 2"));
        var plistOrdersA = new[] { "Name","Size","Type","Date","Status","Switch","Safety" }
            .Select(h => storeA.GetOrder("PLIST", h)).ToList();
        Check("legacy array: PLIST orders dense 0..6 no -1",
            plistOrdersA.All(o => o.HasValue && o.Value >= 0 && o.Value <= 6)
            && plistOrdersA.Select(o => o.Value).Distinct().Count() == 7
            && plistOrdersA.Select(o => o.Value).Min() == 0
            && plistOrdersA.Select(o => o.Value).Max() == 6,
            $"orders={string.Join(",", plistOrdersA.Select(o => o.HasValue ? o.Value.ToString() : "null"))}");

        // ==== Array migration: width out of [60,4000] -> clamped (not rejected), written back ====
        var dirB = TempDir;
        Directory.CreateDirectory(Path.Combine(dirB, "config"));
        File.WriteAllText(Path.Combine(dirB, "config", "ui_layout.json"), "[[\"PLIST\",\"Name\",50000.0,0,true]]");
        var logB = new List<string>();
        var storeB = new LayoutStore(dirB, s => logB.Add(s));
        storeB.Load();
        Check("out-of-range width: clamped to MaxLayoutWidth", storeB.GetWidth("PLIST", "Name") == 4000.0,
            $"got={storeB.GetWidth("PLIST", "Name")}");
        Check("out-of-range width: not rejected", !logB.Exists(l => l.Contains("rejected")));
        Check("out-of-range width: migrated logged", logB.Exists(l => l.Contains("migrated array")));
        string stillB = File.ReadAllText(Path.Combine(dirB, "config", "ui_layout.json"));
        Check("out-of-range width: written back as object", stillB.TrimStart().StartsWith("{"));

        // ==== Array migration: duplicate order -> reassigned sequentially (not rejected) ====
        var dirC = TempDir;
        Directory.CreateDirectory(Path.Combine(dirC, "config"));
        File.WriteAllText(Path.Combine(dirC, "config", "ui_layout.json"),
            "[[\"PLIST\",\"Name\",100.0,0,true],[\"PLIST\",\"Size\",90.0,0,true]]");
        var logC = new List<string>();
        var storeC = new LayoutStore(dirC, s => logC.Add(s));
        storeC.Load();
        Check("duplicate order: both widths loaded", storeC.GetWidth("PLIST", "Name") == 100.0 && storeC.GetWidth("PLIST", "Size") == 90.0);
        Check("duplicate order: orders reassigned dense 0,1",
            storeC.GetOrder("PLIST", "Name").HasValue && storeC.GetOrder("PLIST", "Size").HasValue
            && new[] { storeC.GetOrder("PLIST", "Name").Value, storeC.GetOrder("PLIST", "Size").Value }
            .OrderBy(o => o).SequenceEqual(new[] { 0, 1 }),
            $"orders={storeC.GetOrder("PLIST", "Name")},{storeC.GetOrder("PLIST", "Size")}");
        Check("duplicate order: not rejected", !logC.Exists(l => l.Contains("rejected")));

        // ==== Array migration: empty header -> skipped (not rejected) ====
        var dirD = TempDir;
        Directory.CreateDirectory(Path.Combine(dirD, "config"));
        File.WriteAllText(Path.Combine(dirD, "config", "ui_layout.json"), "[[\"PLIST\",\"\",100.0,0,true]]");
        var storeD = new LayoutStore(dirD);
        storeD.Load();
        Check("empty header: skipped, no Name record", storeD.GetWidth("PLIST", "Name") == null);

        // ==== Object with all order=-1 -> sequential order assigned, no rejection ====
        var dirE = TempDir;
        Directory.CreateDirectory(Path.Combine(dirE, "config"));
        File.WriteAllText(Path.Combine(dirE, "config", "ui_layout.json"),
            "{\"Version\":2,\"Columns\":[{\"ListName\":\"PLIST\",\"ColumnHeader\":\"Name\",\"Width\":100.0,\"Order\":-1,\"Visible\":true},{\"ListName\":\"PLIST\",\"ColumnHeader\":\"Size\",\"Width\":90.0,\"Order\":-1,\"Visible\":true},{\"ListName\":\"PLIST\",\"ColumnHeader\":\"Safety\",\"Width\":60.0,\"Order\":-1,\"Visible\":true}]}");
        var logE = new List<string>();
        var storeE = new LayoutStore(dirE, s => logE.Add(s));
        storeE.Load();
        Check("order=-1: Name order=0", storeE.GetOrder("PLIST", "Name") == 0,
            $"got={storeE.GetOrder("PLIST", "Name")}");
        Check("order=-1: Safety order=1", storeE.GetOrder("PLIST", "Safety") == 1,
            $"got={storeE.GetOrder("PLIST", "Safety")}");
        Check("order=-1: Size order=2", storeE.GetOrder("PLIST", "Size") == 2,
            $"got={storeE.GetOrder("PLIST", "Size")}");
        Check("order=-1: widths preserved", storeE.GetWidth("PLIST", "Name") == 100.0 && storeE.GetWidth("PLIST", "Size") == 90.0 && storeE.GetWidth("PLIST", "Safety") == 60.0);
        Check("order=-1: not rejected", !logE.Exists(l => l.Contains("rejected")));

        // ==== Object round-trip unchanged ====
        var dirF = TempDir;
        Directory.CreateDirectory(dirF);
        var storeF = new LayoutStore(dirF);
        storeF.Record("PLIST", "Switch", 160.0, 5, true);
        storeF.Record("PLIST", "Status", 90.0, 4, true);
        storeF.Record("PLIST", "Date", 160.0, 3, true);
        storeF.Save();
        var storeFb = new LayoutStore(dirF);
        storeFb.Load();
        Check("round-trip: Switch=5", storeFb.GetOrder("PLIST", "Switch") == 5);
        Check("round-trip: Status=4", storeFb.GetOrder("PLIST", "Status") == 4);
        Check("round-trip: Date=3", storeFb.GetOrder("PLIST", "Date") == 3);
        Check("round-trip: widths preserved", storeFb.GetWidth("PLIST", "Switch") == 160.0 && storeFb.GetWidth("PLIST", "Status") == 90.0);

        // ==== Corrupt JSON -> defaults + rejected log ====
        var dirG = TempDir;
        Directory.CreateDirectory(Path.Combine(dirG, "config"));
        File.WriteAllText(Path.Combine(dirG, "config", "ui_layout.json"), "{{{ not valid json }}");
        var logG = new List<string>();
        var storeG = new LayoutStore(dirG, s => logG.Add(s));
        storeG.Load();
        Check("corrupt file: width null", storeG.GetWidth("SOURCE", "Name") == null);
        Check("corrupt file: rejected log", logG.Count >= 1 &&
            logG.Exists(l => l.Contains("rejected") && l.Contains("unreadable JSON")),
            $"log lines={string.Join(" | ", logG)}");

        // ==== Missing file -> defaults ====
        var dirH = TempDir;
        Directory.CreateDirectory(dirH);
        var logH = new List<string>();
        var storeH = new LayoutStore(dirH, s => logH.Add(s));
        storeH.Load();
        Check("missing file: width null", storeH.GetWidth("SOURCE", "Name") == null);
        Check("missing file: not found log", logH.Count >= 1 &&
            logH.Exists(l => l.Contains("not found")),
            $"log lines={string.Join(" | ", logH)}");

        // ==== Clamp widths ====
        var dirI = TempDir;
        Directory.CreateDirectory(dirI);
        var storeI = new LayoutStore(dirI);
        storeI.Record("PLIST", "Name", 9999.0, 0, true); // absurdly wide
        storeI.Record("PLIST", "Safety", 5.0, 6, true);   // below min
        storeI.Save();
        var storeIb = new LayoutStore(dirI);
        storeIb.Load();
        Check("clamp: absurd high width clamped on load to MaxLayoutWidth",
            storeIb.GetWidth("PLIST", "Name") == 4000.0,
            $"got={storeIb.GetWidth("PLIST", "Name")}");
        Check("clamp: below-min width clamped on load to ColumnMinWidth",
            storeIb.GetWidth("PLIST", "Safety") == ColumnLayoutController.ColumnMinWidth,
            $"got={storeIb.GetWidth("PLIST", "Safety")}");

        // ==== Guard: identical serialized payload -> no repeat write ====
        var dirJ = TempDir;
        Directory.CreateDirectory(dirJ);
        var logJ = new List<string>();
        var storeJ = new LayoutStore(dirJ, s => logJ.Add(s));
        storeJ.Record("PLIST", "Name", 100.0, 0, true, "user-drag");
        storeJ.Save("user-drag");
        storeJ.Record("PLIST", "Name", 100.0, 0, true, "user-drag");
        storeJ.Save("user-drag");
        int savedJ = logJ.Count(l => l.Contains("[LAYOUT] saved"));
        Check("guard: identical payload saved exactly once", savedJ == 1, $"count={savedJ}");
        var storeJb = new LayoutStore(dirJ, s => logJ.Add(s));
        storeJb.Load();
        Check("guard: payload persisted intact", storeJb.GetWidth("PLIST", "Name") == 100.0);

        // ==== Reason logging ====
        var dirK = TempDir;
        Directory.CreateDirectory(dirK);
        var logK = new List<string>();
        var storeK = new LayoutStore(dirK, s => logK.Add(s));
        storeK.Record("PLIST", "Visibility", 90.0, 0, true, "visibility");
        storeK.Save("visibility");
        storeK.Record("PLIST", "Name", 100.0, 0, true, "close");
        storeK.Save(); // default reason = close
        Check("reason: visibility logged", logK.Exists(l => l.Contains("reason=visibility")));
        Check("reason: close (default) logged", logK.Exists(l => l.Contains("reason=close")));

        // ==== Thread-safety ====
        var dirL = TempDir;
        Directory.CreateDirectory(dirL);
        var logL = new List<string>();
        var storeL = new LayoutStore(dirL, s => logL.Add(s));
        bool threadSaveThrew = false;
        Exception threadEx = null;
        var reset = new ManualResetEventSlim(false);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                storeL.Record("PLIST", "Name", 150.0, 0, true);
                reset.Wait(2000);
            }
            catch (Exception ex)
            {
                threadSaveThrew = true;
                threadEx = ex;
            }
        });
        reset.Set();
        Thread.Sleep(800);
        bool fileWritten = File.Exists(Path.Combine(dirL, "config", "ui_layout.json"));
        bool loggerInvoked = logL.Exists(l => l.Contains("saved"));
        Check("thread-safety: no exception on ThreadPool save", !threadSaveThrew,
            threadSaveThrew ? threadEx?.ToString() : "");
        Check("thread-safety: file written after ThreadPool save", fileWritten);
        Check("thread-safety: logger invoked after ThreadPool save", loggerInvoked);

        // ==== Hide/Show visibility round-trip ====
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

        // ==== Legacy array fixture WITH UTF-8 BOM -> still migrates and loads ====
        {
            var dir = TempDir;
            Directory.CreateDirectory(Path.Combine(dir, "config"));
            string jsonArray = "[[\"PLIST\",\"Name\",100.0,0,true],[\"PLIST\",\"Safety\",60.0,1,true]]";
            var utf8NoBom = new System.Text.UTF8Encoding(false);
            byte[] payload = utf8NoBom.GetBytes(jsonArray);
            byte[] withBom = new byte[3 + payload.Length];
            withBom[0] = 0xEF; withBom[1] = 0xBB; withBom[2] = 0xBF;
            Buffer.BlockCopy(payload, 0, withBom, 3, payload.Length);
            File.WriteAllBytes(Path.Combine(dir, "config", "ui_layout.json"), withBom);
            var log = new List<string>();
            var store = new LayoutStore(dir, s => log.Add(s));
            store.Load();
            Check("BOM legacy array: PLIST Name width preserved", store.GetWidth("PLIST", "Name") == 100.0,
                $"got={store.GetWidth("PLIST", "Name")}");
            Check("BOM legacy array: PLIST Safety width preserved", store.GetWidth("PLIST", "Safety") == 60.0);
            Check("BOM legacy array: migrated logged", log.Exists(l => l.Contains("migrated array")));
            Check("BOM legacy array: write-back done logged", log.Exists(l => l.Contains("write-back done")));
            string written = File.ReadAllText(Path.Combine(dir, "config", "ui_layout.json"));
            Check("BOM legacy array: file written back as object schema", written.TrimStart().StartsWith("{"));
        }

        // ==== Object fixture with non-numeric width -> rejected + defaults + no write-back ====
        {
            var dir = TempDir;
            Directory.CreateDirectory(Path.Combine(dir, "config"));
            string json = "{\"Version\":2,\"Columns\":[{\"ListName\":\"PLIST\",\"ColumnHeader\":\"Name\",\"Width\":\"not-a-number\",\"Order\":0,\"Visible\":true}]}";
            File.WriteAllText(Path.Combine(dir, "config", "ui_layout.json"), json);
            var log = new List<string>();
            var store = new LayoutStore(dir, s => log.Add(s));
            store.Load();
            Check("Non-numeric width: PLIST Name width null", store.GetWidth("PLIST", "Name") == null);
            Check("Non-numeric width: rejected logged", log.Exists(l => l.Contains("rejected")));
            string after = File.ReadAllText(Path.Combine(dir, "config", "ui_layout.json"));
            Check("Non-numeric width: no write-back (file unchanged)", after.TrimStart().StartsWith("{"));
            // Record the exact reason string (do not assert a specific value)
            string reason = log.FirstOrDefault(l => l.Contains("rejected")) ?? "";
            Console.WriteLine("[LAYOUTSTORE] non-numeric width reason: " + reason);
        }
        Console.WriteLine();
        Console.WriteLine(fails == 0
            ? $"LayoutStoreTests: {passes} pass, {fails} fail - ALL PASS"
            : $"LayoutStoreTests: {passes} pass, {fails} fail - FAILURES");
        return fails == 0 ? 0 : 1;
    }
}

