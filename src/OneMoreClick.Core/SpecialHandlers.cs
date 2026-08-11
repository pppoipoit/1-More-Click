 
using System;
using System.Windows.Automation;
using System.Threading;
using OneMoreClick.Core.Models;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Phase 2 special-case handlers (bundling removal, sub-windows, etc.).
    /// Currently implements the "Advanced + Uncheck all offers" flow for
    /// Unlocker and Partition Wizard (MiniTool) installers.
    /// </summary>
    public static class SpecialHandlers
    {
        // Known bundled/offer software captions (checkbox text substrings).
        private static readonly string[] BundledOfferCaptions =
        {
            "delta toolbar", "delta", "search protect", "pc optimizer",
            "chromium", "browse safely", "rewards", "coupon", "deal",
            "avast", "avg", "mcafee", "toolbar", "extension"
        };

        private const int ControlWaitMs = 500;
        private const int MaxWaitMs = 10 * 60 * 1000;

        public static void HandleBundlingOffers(IntPtr hwnd, Action<string> log)
        {
            if (hwnd == IntPtr.Zero) return;
            var root = AutomationElement.FromHandle(hwnd);

            // 1. Select "Advanced" radio button if present.
            var advanced = FindByTypeAndCaption(root, ControlType.RadioButton, new[] { "advanced" });
            if (advanced != null)
            {
                SelectRadio(advanced);
                log("  [Special] selected 'Advanced' installation mode");
            }
            else
            {
                log("  [Special] 'Advanced' radio not found - proceeding with checkbox scan");
            }

            // 2. Uncheck every bundled-offer checkbox.
            int removed = 0;
            var checkboxes = root.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox));
            foreach (AutomationElement cb in checkboxes)
            {
                var name = (cb.Current.Name ?? string.Empty).ToLowerInvariant();
                if (Array.Exists(BundledOfferCaptions, c => name.Contains(c)))
                {
                    if (ToggleOff(cb)) { removed++; log($"  [Special] unchecked bundle offer: '{cb.Current.Name}'"); }
                }
            }
            log($"  [Special] removed {removed} bundled offer(s)");

            // 3. Click Next > once all offers are unchecked.
            var next = FindByTypeAndCaption(root, ControlType.Button,
                new[] { "next >", "&next >", "ถัดไป >", "suivant", "siguiente", "weiter", "avanti" });
            if (next != null && WaitEnabled(next))
            {
                Invoke(next);
                log("  [Special] clicked 'Next >' after removing offers");
            }
            else
            {
                log("  [Special] 'Next >' not found/active after offer removal");
            }
        }

        private static AutomationElement FindByTypeAndCaption(AutomationElement root, ControlType type, string[] captions)
        {
            var els = root.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, type));
            foreach (AutomationElement e in els)
            {
                var name = e.Current.Name ?? string.Empty;
                foreach (var c in captions)
                    if (name.IndexOf(c, StringComparison.OrdinalIgnoreCase) >= 0) return e;
            }
            return null;
        }

        private static void SelectRadio(AutomationElement el)
        {
            if (el.GetCurrentPattern(SelectionItemPattern.Pattern) is SelectionItemPattern p)
                p.Select();
        }

        private static bool ToggleOff(AutomationElement el)
        {
            // Only uncheck if currently checked.
            if (el.GetCurrentPattern(TogglePattern.Pattern) is TogglePattern tp)
            {
                if (tp.Current.ToggleState == ToggleState.On)
                {
                    tp.Toggle();
                    return true;
                }
            }
            return false;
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
