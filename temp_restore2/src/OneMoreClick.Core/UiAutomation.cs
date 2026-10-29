 
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Automation;
using System.Diagnostics;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Drives installer UI: finds and clicks buttons in sequence, waiting for
    /// each control to become Active (Enabled) instead of using static delays.
    /// </summary>
    public static class UiAutomation
    {
        // Multi-language button captions (TH/EN/FR/ES/DE/IT).
        private static readonly string[] NextCaptions =
            { "Next >", "&Next >", "ถัดไป >", "Suivant", "Siguiente", "Weiter", "Avanti" };
        private static readonly string[] InstallCaptions =
            { "&Install", "Install", "ติดตั้ง", "Installer", "Instalar", "Installieren" };
        private static readonly string[] FinishCaptions =
            { "&Finish", "Finish", "เสร็จสิ้น", "Terminer", "Finalizar", "Fertigstellen", "Close", "Close " };
        private static readonly string[] AgreeCaptions =
            { "I &Agree", "I Agree", "&Agree", "Agree", "ยอมรับ", "Accepter", "Aceptar" };

        private const int ControlWaitMs = 500;
        private const int MaxWaitMs = 10 * 60 * 1000; // 10 minutes hard cap

        public static void RunStandardFlow(IntPtr mainWindowHandle, Action<string> log)
        {
            // 1. Agreement checkbox / Agree button
            ClickAny(mainWindowHandle, AgreeCaptions, log, "Agreement");
            // 2. Next
            ClickAny(mainWindowHandle, NextCaptions, log, "Next");
            // 3. Install
            ClickAny(mainWindowHandle, InstallCaptions, log, "Install");
            // 4. Wait for Finish/Close to become Active, then click
            WaitAndClick(mainWindowHandle, FinishCaptions, log, "Finish");
        }

        private static void ClickAny(IntPtr hwnd, string[] captions, Action<string> log, string label)
        {
            var btn = FindButton(hwnd, captions);
            if (btn == null)
            {
                log($"  [UI] '{label}' button not found (may not exist in this installer) - skip");
                return;
            }
            if (!WaitEnabled(btn)) { log($"  [UI] '{label}' not enabled - skip"); return; }
            try { Invoke(btn); log($"  [UI] clicked '{label}'"); }
            catch (Exception ex) { log($"  [UI] click '{label}' failed: {ex.Message}"); }
        }

        private static void WaitAndClick(IntPtr hwnd, string[] captions, Action<string> log, string label)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < MaxWaitMs)
            {
                var btn = FindButton(hwnd, captions);
                if (btn != null && WaitEnabled(btn))
                {
                    try { Invoke(btn); log($"  [UI] clicked '{label}'"); return; }
                    catch (Exception ex) { log($"  [UI] click '{label}' failed: {ex.Message}"); return; }
                }
                Thread.Sleep(ControlWaitMs);
            }
            log($"  [UI] '{label}' never became active within timeout - skip");
        }

        private static AutomationElement FindButton(IntPtr hwnd, string[] captions)
        {
            if (hwnd == IntPtr.Zero) return null;
            var root = AutomationElement.FromHandle(hwnd);
            var cond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            var buttons = root.FindAll(TreeScope.Descendants, cond);
            foreach (AutomationElement b in buttons)
            {
                var name = b.Current.Name ?? string.Empty;
                foreach (var c in captions)
                    if (name.IndexOf(c, StringComparison.OrdinalIgnoreCase) >= 0) return b;
            }
            return null;
        }

        private static bool WaitEnabled(AutomationElement el)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < MaxWaitMs)
            {
                if (el.Current.IsEnabled) return true;
                Thread.Sleep(ControlWaitMs);
            }
            return false;
        }

        private static void Invoke(AutomationElement el)
        {
            if (el.GetCurrentPattern(InvokePattern.Pattern) is InvokePattern p)
                p.Invoke();
        }
    }
}
