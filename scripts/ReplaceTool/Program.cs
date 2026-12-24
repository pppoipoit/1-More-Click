using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

class Program
{
    static void Main()
    {
        string filePath = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        
        byte[] bom = new byte[2];
        using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
            fs.Read(bom, 0, 2);
        }
        
        Encoding encoding;
        if (bom[0] == 0xFF && bom[1] == 0xFE)
            encoding = Encoding.Unicode;
        else if (bom[0] == 0xFE && bom[1] == 0xFF)
            encoding = Encoding.BigEndianUnicode;
        else
            encoding = Encoding.Unicode;
        
        string content = File.ReadAllText(filePath, encoding);
        
        // Replace ApplyActctrToggle
        string oldApplyStart = "private void ApplyActctrToggle(CfgItemVm item, bool turnOn)";
        string oldApplyEnd = "private void DebugActctrLog(string message)";
        
        int applyStart = content.IndexOf(oldApplyStart);
        int applyEnd = content.IndexOf(oldApplyEnd, applyStart);
        
        if (applyStart >= 0 && applyEnd >= 0)
        {
            string newApplyMethod = @"private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            DebugActctrLog(\"--- ApplyActctrToggle START (Registry Policy Mode) ---\");
            DebugActctrLog($\"Requested state: {(turnOn ? \\\"ENABLE notifications\\\" : \\\"DISABLE notifications\\\")}\");

            var os = OneMoreClick.Core.OSCapabilityService.Current;
            var failures = new List<string>();

            int disableNotifCenterVal = turnOn ? 0 : 1;
            int enableBalloonVal = turnOn ? 1 : 0;
            int hideSCAVal = turnOn ? 0 : 1;

            string policyExplorerKey = @\"SOFTWARE\\Policies\\Microsoft\\Windows\\Explorer\"";
            string legacyExplorerKey = @\"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer\"";

            if (os.IsWin7)
            {
                WriteAndVerifyRegistry(\"HKCU\", policyExplorerKey, \"EnableBalloonTips\", enableBalloonVal, Microsoft.Win32.RegistryValueKind.DWord, failures);
                DebugActctrLog($\"[Win7] Applied EnableBalloonTips policy.\");
            }
            else
            {
                WriteAndVerifyRegistry(\"HKCU\", policyExplorerKey, \"DisableNotificationCenter\", disableNotifCenterVal, Microsoft.Win32.RegistryValueKind.DWord, failures);
                WriteAndVerifyRegistry(\"HKCU\", legacyExplorerKey, \"HideSCAHealth\", hideSCAVal, Microsoft.Win32.RegistryValueKind.DWord, failures);
            }

            if (failures.Count == 0)
            {
                item.IsOn = turnOn;
                DebugActctrLog($\">> OK: actctr_off set to {(turnOn ? \\\"ON\\\" : \\\"OFF\\\")} via Registry Policy.\");
            }
            else
            {
                item.IsOn = !turnOn;
                DebugActctrLog($\"BLOCKED: actctr_off failed. Failures: {string.Join(\\\", \\\", failures)}\");
            }

            DebugActctrLog($\"--- ApplyActctrToggle END ---\");
        }

        private void WriteAndVerifyRegistry(string hive, string key, string valueName, int value, Microsoft.Win32.RegistryValueKind kind, List<string> failures)
        {
            var (ok, msg) = RegistryHelper.WriteValue(hive, key, valueName, value, kind == Microsoft.Win32.RegistryValueKind.DWord ? \"DWORD\" : \"BINARY\");
            var verify = RegistryHelper.ReadValue(hive, key, valueName);
            bool verified = ok && Convert.ToInt32(verify ?? -1) == value;

            DebugActctrLog($\"[{hive}] {key}\\\\{valueName}: desired={value} ok={ok} verify={verify} verified={verified}\");

            if (!verified)
            {
                failures.Add($\"{key}\\\\{valueName}\");
            }
        }";
            
            content = content.Substring(0, applyStart) + newApplyMethod + content.Substring(applyEnd);
            Console.WriteLine("ApplyActctrToggle replaced successfully");
        }
        else
        {
            Console.WriteLine("ERROR: Could not find ApplyActctrToggle method");
            return;
        }
        
        // Replace ComputeActctrIsOn
        string oldComputeStart = "private bool ComputeActctrIsOn()";
        string oldComputeEnd = "private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)";
        
        int computeStart = content.IndexOf(oldComputeStart);
        int computeEnd = content.IndexOf(oldComputeEnd, computeStart);
        
        if (computeStart >= 0 && computeEnd >= 0)
        {
            string newComputeMethod = @"        private bool ComputeActctrIsOn()
        {
            var os = OneMoreClick.Core.OSCapabilityService.Current;
            string policyExplorerKey = @\"SOFTWARE\\Policies\\Microsoft\\Windows\\Explorer\"";
            string legacyExplorerKey = @\"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer\"";

            if (os.IsWin7)
            {
                var balloon = RegistryHelper.ReadValue(\"HKCU\", policyExplorerKey, \"EnableBalloonTips\");
                if (balloon != null && Convert.ToInt32(balloon) == 0) return false;
                return true;
            }
            else
            {
                var disableNC = RegistryHelper.ReadValue(\"HKCU\", policyExplorerKey, \"DisableNotificationCenter\");
                var hideSCA = RegistryHelper.ReadValue(\"HKCU\", legacyExplorerKey, \"HideSCAHealth\");

                if (disableNC != null && Convert.ToInt32(disableNC) == 1) return false;
                if (hideSCA != null && Convert.ToInt32(hideSCA) == 1) return false;
                
                return true;
            }
        }
        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)";
            
            content = content.Substring(0, computeStart) + newComputeMethod + content.Substring(computeEnd);
            Console.WriteLine("ComputeActctrIsOn replaced successfully");
        }
        else
        {
            Console.WriteLine("ERROR: Could not find ComputeActctrIsOn method");
            return;
        }
        
        File.WriteAllText(filePath, content, encoding);
        Console.WriteLine("File written successfully with UTF-16 encoding");
    }
}