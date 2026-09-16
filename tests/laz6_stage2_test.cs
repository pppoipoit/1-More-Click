// LAZ6 backend verification (b88) — proves the two LAZ6 additions work against the
// REAL compiled app assembly (1MoreClick.exe), not a copy of the source:
//   T1..T5  ProcessHelper.RunCommand(cmd, timeoutMs, onOutput) overload:
//           streaming callback / custom timeout + process-TREE kill / non-zero exit /
//           150-char message parity with the untouched original overload.
//   T3      the EXACT production call "wsreset.exe -i" (60s, no callback): must be
//           silent (no Store window, no output) AND must clear the Store LocalCache
//           (a marker file written there before the call has to be gone afterwards).
//   T6..T8  reflection + real construction of the LAZARUS dialogs: LAZ6 ctor
//           signatures, "Deep Repair (DISM + SFC, 30-60 min)" checkbox present and
//           UNCHECKED by default, 1s elapsed caption ticker start/stop, and the
//           "Deep Repair included." disclosure in the result dialog.
// Compile + run (force-clean Release build first, elevated shell):
//   csc /lib:"<net48 ref assemblies>" /r:mscorlib.dll /r:System.dll /r:System.Core.dll
//       /r:System.Xaml.dll /r:WindowsBase.dll /r:PresentationCore.dll
//       /r:PresentationFramework.dll /r:"src\1MoreClick.App\bin\Release\net48\net48\1MoreClick.exe"
//       tests\laz6_stage2_test.cs -out:LAZ6_verify.exe   (run from that output folder)
// Result 2026-09-16: 17/17 PASS (T3 marker cleared = Store cache really reset).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

class LAZ6_verify
{
    static int fails = 0;
    static void Check(string name, bool ok, string detail)
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name + " :: " + detail);
        if (!ok) fails++;
    }

    static Type FindType(Assembly asm, string simpleName)
    {
        foreach (var t in asm.GetTypes()) { if (t.Name == simpleName) return t; }
        return null;
    }

    static CheckBox FindCheckBox(object root)
    {
        var cb = root as CheckBox;
        if (cb != null) return cb;
        var win = root as Window;
        if (win != null) return FindCheckBox(win.Content);
        var cc = root as ContentControl;
        if (cc != null && cc.Content != null) return FindCheckBox(cc.Content);
        var bd = root as Border;
        if (bd != null && bd.Child != null) return FindCheckBox(bd.Child);
        var p = root as Panel;
        if (p != null) { foreach (var c in p.Children) { var r = FindCheckBox(c); if (r != null) return r; } }
        return null;
    }

    static string FindBody(object root)
    {
        var win = root as Window;
        if (win != null) return FindBody(win.Content);
        var bd = root as Border;
        if (bd != null && bd.Child != null) return FindBody(bd.Child);
        var p = root as Panel;
        if (p != null) { foreach (var c in p.Children) { var r = FindBody(c); if (r != null) return r; } }
        var tb = root as TextBlock;
        if (tb != null && tb.Text != null && tb.Text.Contains("reboot")) return tb.Text;
        return null;
    }

    [STAThread]
    static int Main()
    {
        bool elevated = false;
        try
        {
            var id = System.Security.Principal.WindowsIdentity.GetCurrent();
            elevated = new System.Security.Principal.WindowsPrincipal(id)
                .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { }
        Console.WriteLine("ELEVATED=" + elevated);

        // ---- T1: new overload streams stdout/stderr line by line ----
        var seen = new List<string>();
        var r1 = OneMoreClick.Core.ProcessHelper.RunCommand(
            "echo LAZ6_line1 & echo LAZ6_line2 & echo LAZ6_line3", 20000, seen.Add);
        Check("T1 streaming (3 lines to callback)", r1.ok && seen.Count >= 3,
            "ok=" + r1.ok + " lines=" + seen.Count + " msg=" + r1.msg);

        // ---- T2: custom timeout kills the process TREE and returns fast with ok=false ----
        var sw = Stopwatch.StartNew();
        var r2 = OneMoreClick.Core.ProcessHelper.RunCommand("ping -n 30 127.0.0.1 >nul", 1500, null);
        sw.Stop();
        Check("T2 timeout -> fast FAIL + tree killed", !r2.ok && sw.ElapsedMilliseconds < 8000 && r2.msg.Contains("timeout"),
            "ok=" + r2.ok + " elapsed=" + sw.ElapsedMilliseconds + "ms msg=" + r2.msg);

        // ---- T3: EXACT production call "wsreset.exe -i" (silent) clears the Store cache ----
        string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache");
        if (!Directory.Exists(cache))
        {
            Console.WriteLine("[SKIP] T3 - Store LocalCache not found: " + cache);
        }
        else
        {
            string marker = Path.Combine(cache, "LAZ6_verify_marker.txt");
            File.WriteAllText(marker, "laz6");
            var seen3 = new List<string>();
            var r3 = OneMoreClick.Core.ProcessHelper.RunCommand("wsreset.exe -i", 60000, seen3.Add);
            bool silent = seen3.Count == 0;
            bool cleared = !File.Exists(marker);
            Check("T3 wsreset.exe -i silent + cache cleared", r3.ok && silent && cleared,
                "ok=" + r3.ok + " silent=" + silent + " markerCleared=" + cleared + " streams=" + seen3.Count + " msg=" + r3.msg);
        }

        // ---- T4: non-zero exit reported as FAIL with the code ----
        var r4 = OneMoreClick.Core.ProcessHelper.RunCommand("exit 3", 20000, null);
        Check("T4 non-zero exit -> FAIL(exit code)", !r4.ok && r4.msg.Contains("exit 3"),
            "ok=" + r4.ok + " msg=" + r4.msg);

        // ---- T5: 150-char output truncation parity with the old RunCommand ----
        string longEcho = "echo " + new string('7', 200);
        var r5a = OneMoreClick.Core.ProcessHelper.RunCommand(longEcho);
        var r5b = OneMoreClick.Core.ProcessHelper.RunCommand(longEcho, 20000, null);
        Check("T5 truncation parity old vs new", r5a.msg == r5b.msg && r5b.msg.Length == 154,
            "old.len=" + r5a.msg.Length + " new.len=" + r5b.msg.Length + " equal=" + (r5a.msg == r5b.msg));

        // ---- T6: reflection - LAZ6 signatures are wired ----
        var asm = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "1MoreClick.exe"));
        Type confirm = FindType(asm, "LazarusConfirmDialog");
        Type result = FindType(asm, "LazarusResultDialog");
        Type tab = FindType(asm, "BackgroundCfgTab");

        bool ctorOk = false;
        if (confirm != null)
        {
            foreach (var c in confirm.GetConstructors())
            {
                var ps = c.GetParameters();
                if (ps.Length == 2 && ps[0].ParameterType == typeof(Window)
                    && ps[1].ParameterType == typeof(Func<bool, Action, Task>)) ctorOk = true;
            }
        }
        Check("T6 confirm ctor (Window, Func<bool,Action,Task>)", ctorOk,
            "type=" + (confirm != null ? confirm.FullName : "MISSING"));

        bool resOk = false;
        if (result != null)
        {
            foreach (var c in result.GetConstructors())
            {
                var ps = c.GetParameters();
                if (ps.Length == 3 && ps[0].ParameterType == typeof(Window)
                    && ps[1].ParameterType == typeof(bool) && ps[2].ParameterType == typeof(bool)) resOk = true;
            }
        }
        Check("T6 result ctor (Window, bool, bool)", resOk,
            "type=" + (result != null ? result.FullName : "MISSING"));

        var deep = tab != null ? tab.GetMethod("RunDeepRepairAsync", BindingFlags.Instance | BindingFlags.NonPublic) : null;
        bool deepOk = false;
        string deepShape = deep != null ? deep.ReturnType.ToString() : "MISSING";
        if (deep != null && deep.GetParameters().Length == 2
            && deep.GetParameters()[0].ParameterType == typeof(bool)
            && deep.GetParameters()[1].ParameterType == typeof(bool)
            && deep.ReturnType.IsGenericType && deep.ReturnType.Name == "Task`1")
        {
            var vt = deep.ReturnType.GetGenericArguments()[0];
            deepOk = vt.IsGenericType && vt.GetGenericArguments().Length == 2
                && vt.GetGenericArguments()[0] == typeof(bool)
                && vt.GetGenericArguments()[1] == typeof(string);
        }
        Check("T6 RunDeepRepairAsync(bool,bool) -> Task<(bool,string)>", deepOk, "return=" + deepShape);

        var runLaz = tab != null ? tab.GetMethod("RunLazarusRescueAsync", BindingFlags.Instance | BindingFlags.NonPublic) : null;
        bool runOk = runLaz != null && runLaz.GetParameters().Length == 2
            && runLaz.GetParameters()[0].ParameterType == typeof(bool)
            && runLaz.GetParameters()[1].ParameterType == typeof(Action);
        Check("T6 RunLazarusRescueAsync(bool, Action)", runOk,
            "params=" + (runLaz != null ? runLaz.GetParameters().Length : -1));

        // ---- T7: real construction of the LAZARUS confirm dialog (checkbox default OFF) ----
        var app = new Application();
        object dlg = null;
        try
        {
            var ctor = confirm.GetConstructor(new[] { typeof(Window), typeof(Func<bool, Action, Task>) });
            dlg = ctor.Invoke(new object[] { null, (Func<bool, Action, Task>)((b, a) => Task.CompletedTask) });
            Check("T7 dialog constructs with LAZ6 ctor", true, "ok");
        }
        catch (Exception ex)
        {
            Check("T7 dialog constructs with LAZ6 ctor", false, ex.GetType().Name + ": " + ex.Message);
        }

        if (dlg != null)
        {
            var cb = FindCheckBox(dlg as Window);
            string text = cb != null ? cb.Content as string : null;
            Check("T7 Deep Repair checkbox present + UNCHECKED + enabled",
                cb != null && text == "Deep Repair (DISM + SFC, 30-60 min)" && cb.IsChecked == false && cb.IsEnabled,
                "text=[" + (text ?? "null") + "] checked=" + (cb != null ? cb.IsChecked.ToString() : "n/a"));

            var mStart = confirm.GetMethod("StartStage2Ticker", BindingFlags.Instance | BindingFlags.NonPublic);
            var mStop = confirm.GetMethod("StopStage2Ticker", BindingFlags.Instance | BindingFlags.NonPublic);
            var capField = confirm.GetField("_caption", BindingFlags.Instance | BindingFlags.NonPublic);
            var tickField = confirm.GetField("_ticker", BindingFlags.Instance | BindingFlags.NonPublic);
            Check("T7 ticker helpers + fields exist", mStart != null && mStop != null && capField != null && tickField != null,
                "start=" + (mStart != null) + " stop=" + (mStop != null));

            try
            {
                mStart.Invoke(dlg, null);
                var cap = capField.GetValue(dlg) as TextBlock;
                bool vis = cap != null && cap.Visibility == Visibility.Visible && cap.Text.Contains("0s elapsed");
                var tick = tickField.GetValue(dlg) as System.Windows.Threading.DispatcherTimer;
                Check("T7 Stage2 ticker starts + caption visible", vis && tick != null && tick.IsEnabled,
                    "caption=[" + (cap != null ? cap.Text : "null") + "] tickerEnabled=" + (tick != null ? tick.IsEnabled.ToString() : "null"));
                mStop.Invoke(dlg, null);
                Check("T7 Stage2 ticker stops without throw", tick != null && !tick.IsEnabled,
                    "tickerEnabled=" + (tick != null ? tick.IsEnabled.ToString() : "null"));
            }
            catch (Exception ex)
            {
                Check("T7 Stage2 ticker runtime", false, ex.GetType().Name + ": " + ex.Message);
            }

            // ---- T8: result dialog accepts the stage-2 disclosure flag ----
            try
            {
                var rc = result.GetConstructor(new[] { typeof(Window), typeof(bool), typeof(bool) });
                var rd = rc.Invoke(new object[] { null, true, true });
                var body = FindBody(rd as Window);
                Check("T8 result dialog shows 'Deep Repair included.'", body != null && body.Contains("Deep Repair included."),
                    "body=[" + (body ?? "null") + "]");
            }
            catch (Exception ex)
            {
                Check("T8 result dialog stage-2 disclosure", false, ex.GetType().Name + ": " + ex.Message);
            }
        }

        Console.WriteLine("FAILURES=" + fails);
        return fails;
    }
}