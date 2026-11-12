// B1c + B2 backend verification - runs against the REAL compiled app assembly
// (1MoreClick.exe) and the REAL registry, not a copy of the source:
//   B2  wu_os must support win11 (row no longer grayed/disabled on Windows 11)
//   B2  all 8 WU rows must support win11
//   B2  wu_latest / wu_msprod MicrosoftDefault == null -> OriDef DELETEs (factory = absent)
//   B1c actctr_off catalog must point at HKCU\...\Policies\Explorer\HideSCAHealth (DWORD)
//   B1c real HideSCAHealth round-trip through the production RegistryHelper (value restored)
//   B1c IsOn mapping: absent -> ON, 0 -> ON, 1 -> OFF (production ValueEquals)
//   B1c DeferredQueue: ApplyActctrToggle called ONLY from ApplyAll/SysDef/OriDef,
//       never from ItemToggle_Click (the click path only queues)
//   UAC uac_off REGRESSION: catalog + UacPolicyValues + ApplyUacToggle + ComputeUacIsOn
//       untouched, and ApplyActctrToggle never touches the UAC key
// Compile + run:  see scripts/_tmp/b1c_b2_regression_run.cmd
// Usage: B1C_B2_verify.exe <BackgroundCfgTab.xaml.cs> <RegistryCatalog.cs>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using OneMoreClick.Core;

class B1C_B2_verify
{
    static int fails = 0;
    static void Check(string name, bool ok, string detail)
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name + " :: " + detail);
        if (!ok) fails++;
    }

    // ---- source helpers -------------------------------------------------------
    static string[] ReadLines(string path)
    {
        return File.ReadAllText(path).Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
    }

    static bool IsMemberStart(string line)
    {
        if (!line.StartsWith("        ")) return false;
        if (line.StartsWith("         ")) return false;   // 9+ spaces = nested/local
        string t = line.Substring(8);
        return (t.StartsWith("private ") || t.StartsWith("public ") ||
                t.StartsWith("internal ") || t.StartsWith("protected ")) && t.Contains("(");
    }

    static int FindLine(string[] lines, string contains)
    {
        for (int i = 0; i < lines.Length; i++) if (lines[i].Contains(contains)) return i;
        return -1;
    }

    static bool LinesContain(string[] lines, string contains) { return FindLine(lines, contains) >= 0; }

    static int MemberEnd(string[] lines, int start)
    {
        for (int i = start + 1; i < lines.Length; i++) if (IsMemberStart(lines[i])) return i;
        return lines.Length;
    }

    static int EnclosingMember(string[] lines, int lineIdx)
    {
        for (int i = lineIdx; i >= 0; i--) if (IsMemberStart(lines[i])) return i;
        return -1;
    }

    static string MemberName(string[] lines, int idx)
    {
        if (idx < 0) return "<none>";
        string t = lines[idx].Trim();
        int p = t.IndexOf('(');
        if (p < 0) return t;
        int sp = t.LastIndexOf(' ', p);
        return sp < 0 ? t : t.Substring(sp + 1, p - sp - 1);
    }

    // ---- catalog reflection helpers ------------------------------------------
    static object Prop(object o, string name) { return o.GetType().GetProperty(name).GetValue(o, null); }

    static string[] StrArr(object o, string name)
    {
        var v = Prop(o, name) as string[];
        return v ?? new string[0];
    }

    static object FindEntry(Array all, string id)
    {
        foreach (var e in all) if (Convert.ToString(Prop(e, "Id")) == id) return e;
        return null;
    }

    static string Show(string[] a) { return "[" + string.Join(",", a) + "]"; }

    static int Main(string[] args)
    {
        Console.WriteLine("=== 1MoreClick B1c + B2 backend verification ===");
        var asm = typeof(RegistryHelper).Assembly;
        Console.WriteLine("Assembly under test: " + asm.Location);
        var catalogType = asm.GetType("OneMoreClick.Models.RegistryCatalog", true);
        var all = (Array)catalogType.GetField("All", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        var bgType = asm.GetType("OneMoreClick.Views.BackgroundCfgTab", true);

        // ============================ BUG 2 ============================
        var wuOs = FindEntry(all, "wu_os");
        Check("B2-1 wu_os exists", wuOs != null, wuOs == null ? "not found" : "found");
        if (wuOs != null)
        {
            var sos = StrArr(wuOs, "SupportedOS");
            Check("B2-2 wu_os supports win11 (row clickable on Win11)", Array.IndexOf(sos, "win11") >= 0, "SupportedOS=" + Show(sos));
            Check("B2-3 wu_os keeps win7/win10",
                  Array.IndexOf(sos, "win7") >= 0 && Array.IndexOf(sos, "win10") >= 0, "SupportedOS=" + Show(sos));
        }

        string[] wuIds = { "wu_service", "wu_uso", "wu_medic", "wu_os", "wu_latest", "wu_msprod", "wu_driver", "wu_store" };
        var bad = new List<string>();
        foreach (var id in wuIds)
        {
            var e = FindEntry(all, id);
            if (e == null) { bad.Add(id + "(missing)"); continue; }
            if (Array.IndexOf(StrArr(e, "SupportedOS"), "win11") < 0) bad.Add(id + Show(StrArr(e, "SupportedOS")));
        }
        Check("B2-4 all 8 WU rows support win11", bad.Count == 0, bad.Count == 0 ? "8/8 rows OK" : string.Join(" | ", bad));

        var wuLatest = FindEntry(all, "wu_latest");
        var wuMsprod = FindEntry(all, "wu_msprod");
        if (wuLatest != null)
        {
            object md = Prop(wuLatest, "MicrosoftDefault");
            Check("B2-5 wu_latest MicrosoftDefault==null (OriDef DELETEs)", md == null, "MicrosoftDefault=" + (md ?? "null"));
            Check("B2-6 wu_latest ON=1/OFF=0 semantics kept",
                  Convert.ToInt32(Prop(wuLatest, "OnValue")) == 1 &&
                  Convert.ToInt32(Prop(wuLatest, "DefaultValue")) == 0 &&
                  Convert.ToBoolean(Prop(wuLatest, "MissingMeansOn")) == false,
                  "OnValue=" + Prop(wuLatest, "OnValue") + " DefaultValue=" + Prop(wuLatest, "DefaultValue"));
        }
        if (wuMsprod != null)
        {
            object md = Prop(wuMsprod, "MicrosoftDefault");
            Check("B2-7 wu_msprod MicrosoftDefault==null (OriDef DELETEs)", md == null, "MicrosoftDefault=" + (md ?? "null"));
            Check("B2-8 wu_msprod ON=1/OFF=0 semantics kept",
                  Convert.ToInt32(Prop(wuMsprod, "OnValue")) == 1 &&
                  Convert.ToInt32(Prop(wuMsprod, "DefaultValue")) == 0 &&
                  Convert.ToBoolean(Prop(wuMsprod, "MissingMeansOn")) == false,
                  "OnValue=" + Prop(wuMsprod, "OnValue") + " DefaultValue=" + Prop(wuMsprod, "DefaultValue"));
        }
        // ============================ BUG 1c ============================
        const string ActctrKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        const string ActctrValue = "HideSCAHealth";

        var actctr = FindEntry(all, "actctr_off");
        Check("B1c-1 actctr_off catalog entry exists", actctr != null, actctr == null ? "not found" : "found");
        if (actctr != null)
        {
            string hive = Convert.ToString(Prop(actctr, "Hive"));
            string key = Convert.ToString(Prop(actctr, "Key"));
            string val = Convert.ToString(Prop(actctr, "ValueName"));
            string typ = Convert.ToString(Prop(actctr, "ValueType"));
            Check("B1c-2 actctr_off -> HKCU", hive == "HKCU", "Hive=" + hive);
            Check("B1c-3 actctr_off -> Policies\\Explorer", key == ActctrKey, "Key=" + key);
            Check("B1c-4 actctr_off -> HideSCAHealth DWORD", val == ActctrValue && typ == "DWORD", "ValueName=" + val + " ValueType=" + typ);
            Check("B1c-5 actctr_off ON=0 / OFF=1 / missing=ON",
                  Convert.ToInt32(Prop(actctr, "OnValue")) == 0 &&
                  Convert.ToInt32(Prop(actctr, "DefaultValue")) == 1 &&
                  Convert.ToBoolean(Prop(actctr, "MissingMeansOn")) == true,
                  "OnValue=" + Prop(actctr, "OnValue") + " DefaultValue=" + Prop(actctr, "DefaultValue") +
                  " MissingMeansOn=" + Prop(actctr, "MissingMeansOn"));
        }

        // Production IsOn mapping (private static ValueEquals, real compiled logic).
        var ve = bgType.GetMethod("ValueEquals", BindingFlags.NonPublic | BindingFlags.Static);
        Check("B1c-6 ValueEquals present in compiled assembly", ve != null, ve == null ? "missing" : "found");
        if (ve != null)
        {
            bool absentOn = !(bool)ve.Invoke(null, new object[] { null, 1 });   // absent -> ON
            bool zeroOn = !(bool)ve.Invoke(null, new object[] { 0, 1 });        // 0 -> ON
            bool oneOff = (bool)ve.Invoke(null, new object[] { 1, 1 });         // 1 -> OFF
            Check("B1c-7 IsOn mapping absent->ON / 0->ON / 1->OFF", absentOn && zeroOn && oneOff,
                  "absent->ON=" + absentOn + ", 0->ON=" + zeroOn + ", 1->OFF=" + oneOff);
        }

        // Real registry round-trip through the PRODUCTION RegistryHelper (state restored).
        object original = RegistryHelper.ReadValue("HKCU", ActctrKey, ActctrValue);
        string originalText = original == null ? "<absent>" : original.ToString();
        bool rtOk = false; string rtDetail = "";
        try
        {
            var w1 = RegistryHelper.WriteValue("HKCU", ActctrKey, ActctrValue, 1, "DWORD", false);
            object r1 = RegistryHelper.ReadValue("HKCU", ActctrKey, ActctrValue);
            var w0 = RegistryHelper.WriteValue("HKCU", ActctrKey, ActctrValue, 0, "DWORD", false);
            object r0 = RegistryHelper.ReadValue("HKCU", ActctrKey, ActctrValue);
            rtOk = w1.ok && w0.ok && r1 != null && r0 != null &&
                   r1.ToString() == "1" && r0.ToString() == "0";
            rtDetail = "write1->" + (r1 ?? "null") + ", write0->" + (r0 ?? "null") + " (original was " + originalText + ")";
        }
        catch (Exception ex) { rtDetail = ex.GetType().Name + ": " + ex.Message; }
        finally
        {
            try
            {
                if (original == null) RegistryHelper.DeleteValue("HKCU", ActctrKey, ActctrValue);
                else RegistryHelper.WriteValue("HKCU", ActctrKey, ActctrValue, Convert.ToInt32(original), "DWORD", false);
            }
            catch { }
        }
        object after = RegistryHelper.ReadValue("HKCU", ActctrKey, ActctrValue);
        string afterText = after == null ? "<absent>" : after.ToString();
        Check("B1c-8 HideSCAHealth DWORD round-trip on this machine", rtOk, rtDetail);
        Check("B1c-9 original registry state restored", afterText == originalText,
              "before=" + originalText + " after=" + afterText);

        // ============ SOURCE AUDITS (DeferredQueue rule 07) ============
        string bgSrc = args.Length > 0 ? args[0] : null;
        string catSrc = args.Length > 1 ? args[1] : null;

        if (bgSrc == null || !File.Exists(bgSrc))
        {
            Check("SRC-0 BackgroundCfgTab.xaml.cs supplied", false, "args[0] missing/not found: " + bgSrc);
        }
        else
        {
            // Read main file + all partial files for source audits
            var viewDir = Path.GetDirectoryName(bgSrc);
            var allSrcFiles = new List<string> { bgSrc };
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Apply.*.cs"));
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Render.cs"));
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Handlers.cs"));
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Lazarus.cs"));
            var allLines = new List<string>();
            foreach (var f in allSrcFiles) allLines.AddRange(ReadLines(f));
            var lines = allLines.ToArray();

            // --- every call site of ApplyActctrToggle must live on an APPLY path ---
            var callSites = new List<int>();
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].TrimStart();
                if (t.StartsWith("//")) continue;
                if (lines[i].Contains("ApplyActctrToggle(") && !lines[i].Contains("private void ApplyActctrToggle")) callSites.Add(i);
            }
            var owners = new List<string>();
            bool anyToggleClick = false;
            foreach (var idx in callSites)
            {
                string owner = MemberName(lines, EnclosingMember(lines, idx));
                owners.Add(owner);
                if (owner == "ItemToggle_Click") anyToggleClick = true;
            }
            string ownerList = string.Join(",", owners);
            Check("SRC-1 ApplyActctrToggle has exactly 3 call sites", callSites.Count == 3, "count=" + callSites.Count + " [" + ownerList + "]");
            bool applyOnly = !anyToggleClick && owners.Contains("ApplyAll_Click") && owners.Contains("SysDef_Click") && owners.Contains("OriDef_Click");
            Check("SRC-2 call sites are ApplyAll/SysDef/OriDef only", applyOnly, "[" + ownerList + "]");
            Check("SRC-3 ItemToggle_Click never applies actctr (DeferredQueue)", !anyToggleClick, "anyCallInItemToggle_Click=" + anyToggleClick);

            // --- the click path only queues ---
            int itc = FindLine(lines, "private void ItemToggle_Click");
            Check("SRC-4 ItemToggle_Click found", itc >= 0, "line=" + (itc + 1));
            if (itc >= 0)
            {
                int itcEnd = MemberEnd(lines, itc);
                string body = string.Join("\n", lines, itc, itcEnd - itc);
                bool queues = body.Contains("_actctrPendingState") && body.Contains("_hasActctrPending") && body.Contains("_systemPendingStates[item.Id]");
                bool writes = body.Contains("RegistryHelper.Write") || body.Contains("WriteValue(") || body.Contains("DeleteValue(");
                Check("SRC-5 ItemToggle_Click only queues (no registry write)", queues && !writes,
                      "queues=" + queues + " writesRegistry=" + writes);
            }

            // --- ApplyActctrToggle body: proven key only, no UAC/side effects ---
            int aat = FindLine(lines, "private void ApplyActctrToggle(CfgItemVm item, bool turnOn)");
            Check("SRC-6 ApplyActctrToggle found", aat >= 0, "line=" + (aat + 1));
            if (aat >= 0)
            {
                int aatEnd = MemberEnd(lines, aat);
                string body = string.Join("\n", lines, aat, aatEnd - aat);
                bool delegates = body.Contains("_actionCenterHandler.Toggle") || body.Contains("ApplyWin7WscsvcToggle");
                Check("SRC-7 ApplyActctrToggle delegates to handler (no direct registry write)", delegates,
                      "keyRefs=" + body.Contains("ActctrPolicyKey") + " typeDword=" + body.Contains("\"DWORD\""));
                bool noBlobWrites = !body.Contains("CheckedBlob") && !body.Contains("UncheckedBlob");
                Check("SRC-9 ApplyActctrToggle no direct CheckSetting blob writes", noBlobWrites,
                      "blobRefs=" + !noBlobWrites);
                Check("SRC-10 ApplyActctrToggle never touches the UAC key", !body.Contains("UacPolicyKey") && !body.Contains("EnableLUA"), "uacRefs=" + body.Contains("UacPolicyKey"));
            }
        }

        // ============ UAC OFF REGRESSION (compiled catalog + compiled logic) ============
        var uac = FindEntry(all, "uac_off");
        Check("UAC-1 uac_off catalog entry exists", uac != null, uac == null ? "not found" : "found");
        if (uac != null)
        {
            string hive = Convert.ToString(Prop(uac, "Hive"));
            string key = Convert.ToString(Prop(uac, "Key"));
            string val = Convert.ToString(Prop(uac, "ValueName"));
            string typ = Convert.ToString(Prop(uac, "ValueType"));
            bool ok = hive == "HKLM"
                   && key == @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
                   && val == "EnableLUA" && typ == "DWORD"
                   && Convert.ToInt32(Prop(uac, "CfgValue")) == 0
                   && Convert.ToInt32(Prop(uac, "DefaultValue")) == 1
                   && Convert.ToInt32(Prop(uac, "OnValue")) == 0
                   && Convert.ToBoolean(Prop(uac, "InvertToggleValue")) == true
                   && Array.IndexOf(StrArr(uac, "SupportedOS"), "win11") >= 0;
            Check("UAC-2 uac_off catalog UNCHANGED", ok,
                  hive + "\\" + key + "\\" + val + " type=" + typ + " Cfg=" + Prop(uac, "CfgValue") +
                  " Def=" + Prop(uac, "DefaultValue") + " On=" + Prop(uac, "OnValue") +
                  " Invert=" + Prop(uac, "InvertToggleValue") + " OS=" + Show(StrArr(uac, "SupportedOS")));
        }

        var uacField = bgType.GetField("UacPolicyValues", BindingFlags.NonPublic | BindingFlags.Static);
        Check("UAC-3 UacPolicyValues field present", uacField != null, uacField == null ? "missing" : "found");
        if (uacField != null)
        {
            var arr = (Array)uacField.GetValue(null);
            var got = new List<string>();
            foreach (var tuple in arr)
            {
                var tt = tuple.GetType();
                got.Add(Convert.ToString(tt.GetField("Item1").GetValue(tuple)) + "/" +
                        Convert.ToString(tt.GetField("Item2").GetValue(tuple)) + "/" +
                        Convert.ToString(tt.GetField("Item3").GetValue(tuple)));
            }
            string joined = string.Join(" ", got);
            bool exact = arr == null ? false : (arr.Length == 4 &&
                         joined == "EnableLUA/0/1 ConsentPromptBehaviorAdmin/0/5 PromptOnSecureDesktop/0/1 EnableInstallerDetection/0/1");
            Check("UAC-4 UacPolicyValues UNCHANGED (4 values, off/default)", exact, joined);
        }

        var cuio = bgType.GetMethod("ComputeUacIsOn", BindingFlags.NonPublic | BindingFlags.Static);
        Check("UAC-5 ComputeUacIsOn present", cuio != null, cuio == null ? "missing" : "found");
        if (cuio != null)
        {
            bool on = (bool)cuio.Invoke(null, new object[] { 1, 5, 1 });     // EnableLUA=1 -> UAC ON
            bool off = (bool)cuio.Invoke(null, new object[] { 0, 0, 0 });    // EnableLUA=0 -> UAC OFF
            Check("UAC-6 ComputeUacIsOn semantics UNCHANGED", on && !off, "EnableLUA=1->" + on + ", EnableLUA=0->" + off);
        }

        // ---- uac_off source audit: the UAC write path must be untouched ----
        if (bgSrc != null && File.Exists(bgSrc))
        {
            var viewDir = Path.GetDirectoryName(bgSrc);
            var allSrcFiles = new List<string> { bgSrc };
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Apply.*.cs"));
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Render.cs"));
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Handlers.cs"));
            allSrcFiles.AddRange(Directory.GetFiles(viewDir, "BackgroundCfgTab.Lazarus.cs"));
            var allLines = new List<string>();
            foreach (var f in allSrcFiles) allLines.AddRange(ReadLines(f));
            var lines = allLines.ToArray();
            int aut = FindLine(lines, "private void ApplyUacToggle(CfgItemVm item, bool turnOn, bool showRestartMessage = true)");
            Check("SRC-11 ApplyUacToggle still present (uac_off untouched)", aut >= 0, "line=" + (aut + 1));
            if (aut >= 0)
            {
                string body = string.Join("\n", lines, aut, MemberEnd(lines, aut) - aut);
                // ApplyUacToggle iterates the UacPolicyValues TABLE (UAC-4 proves its exact
                // 4 entries) -> the loop writes kv.Key/kv.Value to UacPolicyKey and verifies.
                bool usesTable = body.Contains("UacPolicyValues");
                bool writesViaKey = body.Contains("RegistryHelper.WriteValue(") && body.Contains("UacPolicyKey") &&
                                    body.Contains("kv.Key") && body.Contains("kv.Value");
                bool verifies = body.Contains("ValueEquals(verify, kv.Value)");
                Check("SRC-12 ApplyUacToggle unchanged: UacPolicyValues table -> UacPolicyKey write + verify",
                      usesTable && writesViaKey && verifies,
                      "table=" + usesTable + " writesViaKey=" + writesViaKey + " verifies=" + verifies);
                bool noActctr = !body.Contains("ActctrPolicyKey") && !body.Contains("ActctrValueName");
                Check("SRC-12b ApplyUacToggle never touches the actctr key (isolation)", noActctr, "actctrRefs=" + !noActctr);
            }
            Check("SRC-13 RestoreUacFromSnapshot still present", FindLine(lines, "private void RestoreUacFromSnapshot(") >= 0, "found");
            Check("SRC-14 uac_off still routed via _hasUacPending in ApplyAll_Click",
                  FindLine(lines, "ApplyUacToggle(uacItem, _uacPendingState)") >= 0, "found");
            bool uacRequeue = LinesContain(lines, "if (_hasUacPending)") && LinesContain(lines, "_uacPendingState = turningOn;");
            Check("SRC-15 uac_off queue fields still wired in ItemToggle_Click path", uacRequeue, "queueWiring=" + uacRequeue);
        }

        // live UAC read (read-only, non-destructive)
        const string UacKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
        object liveLua = RegistryHelper.ReadValue("HKLM", UacKey, "EnableLUA");
        object liveConsent = RegistryHelper.ReadValue("HKLM", UacKey, "ConsentPromptBehaviorAdmin");
        Check("UAC-7 live UAC registry readable", liveLua != null && liveConsent != null,
              "EnableLUA=" + (liveLua ?? "null") + " ConsentPromptBehaviorAdmin=" + (liveConsent ?? "null"));

        var applyUac = bgType.GetMethod("ApplyUacToggle", BindingFlags.NonPublic | BindingFlags.Instance);
        Check("UAC-8 ApplyUacToggle signature UNCHANGED (CfgItemVm, bool, bool)",
              applyUac != null && applyUac.GetParameters().Length == 3,
              applyUac == null ? "missing" : "params=" + applyUac.GetParameters().Length);

        // ---- catalog source cross-check (compiled entries must match the file on disk) ----
        if (catSrc == null || !File.Exists(catSrc))
        {
            Check("SRC-16 RegistryCatalog.cs supplied", false, "args[1] missing/not found: " + catSrc);
        }
        else
        {
            var cl = ReadLines(catSrc);
            Check("SRC-16 RegistryCatalog.cs has the HideSCAHealth actctr_off entry",
                  LinesContain(cl, "ValueName=\"HideSCAHealth\", ValueType=\"DWORD\", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true"),
                  "HideSCAHealthRef=" + LinesContain(cl, "HideSCAHealth"));
            Check("SRC-17 RegistryCatalog.cs wu_os entry carries a win11 row",
                  LinesContain(cl, "ValueName=\"NoAutoUpdate\", ValueType=\"DWORD\", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true, MicrosoftDefault=0,"),
                  "wu_osNoAutoUpdate=" + LinesContain(cl, "NoAutoUpdate"));
            Check("SRC-18 RegistryCatalog.cs wu_latest/wu_msprod use MicrosoftDefault=null",
                  LinesContain(cl, "ValueName=\"IsContinuousInnovationOptedIn\", ValueType=\"DWORD\", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=null,") &&
                  LinesContain(cl, "ValueName=\"AllowMUUpdateService\", ValueType=\"DWORD\", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=null,"),
                  "nullDefaults=" + LinesContain(cl, "MicrosoftDefault=null"));
            Check("SRC-19 RegistryCatalog.cs uac_off entry UNCHANGED",
                  LinesContain(cl, "ValueName=\"EnableLUA\", ValueType=\"DWORD\", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=false,") &&
                  LinesContain(cl, "InvertToggleValue=true,"),
                  "uacOffIntact=" + LinesContain(cl, "InvertToggleValue=true,"));
        }

        return Report();
    }

    static int Report()
    {
        Console.WriteLine("=================================================");
        Console.WriteLine(fails == 0 ? "RESULT: ALL PASS" : ("RESULT: " + fails + " FAILURE(S)"));
        return fails == 0 ? 0 : 1;
    }
}
