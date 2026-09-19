// Phase 1 backend verification - REAL compiled app assembly (1MoreClick.exe).
//  1. singleton + Initialize idempotence + Logged event count (fresh process)
//  2. live detection consistency on THIS machine (Win11: Full, RtlGetVersion)
//  3. simulated rows (Win7 SP1 / 8.1 / 10 1809 / 10 20H1 / 10 21H2 / 11 x2 / Vista)
//  4. StartupMessage integrity: [OS] prefix + version text + tier label + Thai present
//  5. App.xaml.cs wiring: Logged sink + Initialize() inside OnStartup, UTF-16 BOM
// Compile + run: scripts/_tmp/phase1_verify_run.cmd
// Usage: Phase1_verify.exe <repo-root>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using OneMoreClick.Core;

class Phase1_verify
{
    static int fails = 0;

    static void Check(string name, bool ok, string detail)
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name + " :: " + detail);
        if (!ok) fails++;
    }

    static object MkSim(Type t, int major, int minor, int build, string src)
    {
        return Activator.CreateInstance(t,
            BindingFlags.NonPublic | BindingFlags.Instance, null,
            new object[] { major, minor, build, src }, null);
    }

    static bool GetBool(object o, string prop) { return (bool)o.GetType().GetProperty(prop).GetValue(o, null); }
    static string GetStr(object o, string prop) { return (string)o.GetType().GetProperty(prop).GetValue(o, null); }
    static int GetInt(object o, string prop) { return (int)o.GetType().GetProperty(prop).GetValue(o, null); }
    static object GetEnum(object o, string prop) { return o.GetType().GetProperty(prop).GetValue(o, null); }

    static int Main(string[] args)
    {
        string repoRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        Type svcType = typeof(OSCapabilityService);

        List<string> events = new List<string>();
        OSCapabilityService.Logged += (Action<string>)(line => events.Add(line));
        OSCapabilityService.Initialize();
        Check("T1 init flag", OSCapabilityService.IsInitialized, "IsInitialized=true after Initialize()");
        Check("T2 event fired twice", events.Count == 2,
            "Logged raised exactly 2 lines, got=" + events.Count);
        int before = OSCapabilityService.StartupLogLines.Count;
        OSCapabilityService.Initialize();
        Check("T3 idempotent", OSCapabilityService.StartupLogLines.Count == before && events.Count == 2,
            "repeat Initialize(): logLines=" + OSCapabilityService.StartupLogLines.Count + " events=" + events.Count);

        var a = OSCapabilityService.Current;
        var b = OSCapabilityService.Current;
        Check("T4 singleton", Object.ReferenceEquals(a, b), "Current returns the same cached instance");

        var live = OSCapabilityService.Current;
        int build = live.BuildNumber;
        OsTier liveTier = (OsTier)GetEnum(live, "Tier");
        bool liveWin10p = live.OsVersion.Major > 10
            || (live.OsVersion.Major == 10 && live.OsVersion.Minor == 0);
        bool expectFull = liveWin10p && build >= OSCapabilityService.DwmColoringMinBuild;
        bool expectFunc = liveWin10p && build < OSCapabilityService.DwmColoringMinBuild;
        bool tierOk = (expectFull && liveTier == OsTier.Full)
            || (expectFunc && liveTier == OsTier.Functional)
            || (!liveWin10p && liveTier != OsTier.Full);
        Check("T5 live tier consistent", tierOk,
            "live=" + live.OsVersion + " src=" + live.DetectionSource + " tier=" + live.TierLabel);
        Check("T6 live flags", live.IsWin10OrNewer == liveWin10p
            && live.IsWin11OrNewer == (liveWin10p && build >= OSCapabilityService.Win11MinBuild)
            && live.SupportsDwmColoring == expectFull,
            "IsWin7=" + live.IsWin7 + " IsWin10+=" + live.IsWin10OrNewer
            + " IsWin11+=" + live.IsWin11OrNewer + " DWM=" + live.SupportsDwmColoring
            + " gpedit=" + live.SupportsGpEditHome + " src=" + live.DetectionSource);
        Check("T7 live RtlGetVersion", live.DetectionSource.StartsWith("RtlGetVersion"),
            "primary native source used, no fallback: " + live.DetectionSource);
        Check("T8 live this machine", live.IsWin11OrNewer && build >= 22000,
            "test env is Win11 (build " + build + "); Tier=" + live.TierLabel);

        SimRow(svcType, "T9 Win7 SP1", 6, 1, 7601, true, false, false, false, false, OsTier.SafeMode, "Tier=SAFE-MODE", "Windows 7");
        SimRow(svcType, "T10 Win8.1", 6, 3, 9600, false, false, false, false, false, OsTier.Functional, "Tier=FUNCTIONAL", "Windows 8.1");
        SimRow(svcType, "T11 Win10 1809", 10, 0, 17763, false, true, false, false, true, OsTier.Functional, "Tier=FUNCTIONAL", "Windows 10");
        SimRow(svcType, "T12 Win10 20H1", 10, 0, 19041, false, true, false, true, true, OsTier.Full, "Tier=FULL", "Windows 10");
        SimRow(svcType, "T13 Win10 21H2", 10, 0, 19044, false, true, false, true, true, OsTier.Full, "Tier=FULL", "Windows 10");
        SimRow(svcType, "T14 Win11 21H2", 10, 0, 22000, false, true, true, true, true, OsTier.Full, "Tier=FULL", "Windows 11");
        SimRow(svcType, "T15 Win11 cur", 10, 0, 26100, false, true, true, true, true, OsTier.Full, "Tier=FULL", "Windows 11");
        SimRow(svcType, "T16 Vista", 6, 0, 6002, false, false, false, false, false, OsTier.SafeMode, "Tier=SAFE-MODE", "Windows Vista");


        string appCs = Path.Combine(repoRoot, "src", "1MoreClick.App", "App.xaml.cs");
        byte[] head = new byte[2];
        using (FileStream fs = File.OpenRead(appCs)) { fs.Read(head, 0, 2); }
        Check("T17 UTF-16 BOM", head[0] == 0xFF && head[1] == 0xFE,
            "App.xaml.cs still UTF-16 LE + BOM after patch");
        string src = File.ReadAllText(appCs);
        int iStartup = src.IndexOf("protected override void OnStartup");
        int iInit = src.IndexOf("OSCapabilityService.Initialize();");
        int iHook = src.IndexOf("OSCapabilityService.Logged +=");
        int iAdmin = src.IndexOf("ElevationHelper.IsAdmin()");
        Check("T18 init in OnStartup", iStartup >= 0 && iInit > iStartup,
            "Initialize() called inside OnStartup");
        Check("T19 hook before init", iHook >= 0 && iHook < iInit,
            "Logged sink attached before Initialize()");
        Check("T20 init before UI path", iInit >= 0 && iInit < iAdmin
            && src.IndexOf("new MainWindow(") < 0,
            "Initialize() runs before MainWindow loads (no new MainWindow in App.xaml.cs)");
        Check("T21 console path intact", src.IndexOf("WriteToAttachedConsole") >= 0
            && src.IndexOf("WriteConsoleW") >= 0 && src.IndexOf("CONOUT$") >= 0
            && src.IndexOf("private void OnDispatcherUnhandledException") >= 0,
            "terminal log helpers + existing crash handlers present");
        string appXaml = Path.Combine(repoRoot, "src", "1MoreClick.App", "App.xaml");
        string xaml = File.ReadAllText(appXaml);
        Check("T22 StartupUri", xaml.IndexOf("StartupUri") >= 0,
            "App.xaml creates MainWindow via StartupUri (after OnStartup)");

        Check("T24 console sinks present", src.IndexOf("WriteConsoleW") >= 0
            && src.IndexOf("CONOUT$") >= 0 && src.IndexOf("Trace.WriteLine") >= 0
            && src.IndexOf("startup_os.log") >= 0,
            "console attach + stdout/Trace/log sinks all wired");

        Type rtl = svcType.GetNestedType("RtlOsVersionInfo", BindingFlags.NonPublic);
        int size = (int)typeof(System.Runtime.InteropServices.Marshal)
            .GetMethod("SizeOf", new Type[] { typeof(Type) }).Invoke(null, new object[] { rtl });
        Check("T23 rtl struct", size >= 276,
            "marshalled RtlOsVersionInfo size=" + size + " (>=276 required by RtlGetVersion)");

        Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }

    static void SimRow(Type t, string tag, int major, int minor, int build,
        bool win7, bool win10p, bool win11p, bool dwm, bool gpedit, OsTier tier,
        string tierLabel, string osName)
    {
        object s = MkSim(t, major, minor, build, "sim");
        bool ok = GetBool(s, "IsWin7") == win7
            && GetBool(s, "IsWin10OrNewer") == win10p
            && GetBool(s, "IsWin11OrNewer") == win11p
            && GetBool(s, "SupportsDwmColoring") == dwm
            && GetBool(s, "SupportsGpEditHome") == gpedit
            && ((OsTier)GetEnum(s, "Tier")) == tier
            && GetStr(s, "OsName") == osName
            && GetInt(s, "BuildNumber") == build;
        Check(tag + " flags", ok,
            major + "." + minor + "." + build + " -> " + GetStr(s, "OsName")
            + " Tier=" + GetStr(s, "TierLabel") + " DWM=" + GetBool(s, "SupportsDwmColoring"));

        string msg = GetStr(s, "StartupMessage");
        string det = GetStr(s, "DetailMessage");
        bool msgOk = msg.StartsWith("[OS] ")
            && msg.IndexOf(tierLabel) >= 0
            && msg.IndexOf(major + "." + minor + "." + build) >= 0
            && msg.IndexOf((char)0xFFFD) < 0
            && msg.IndexOf((char)0x0E15) >= 0
            && det.IndexOf("Tier=") >= 0 && det.IndexOf("DWM=") >= 0 && det.IndexOf("gpedit=") >= 0
            && msg.IndexOf("startup_os.log") < 0;
        Check(tag + " msg", msgOk,
            msg.Length > 120 ? msg.Substring(0, 60) + "..." : msg);
    }
}


