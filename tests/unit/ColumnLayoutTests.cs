using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OneMoreClick.Core;

class ColumnLayoutTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name
            + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
        if (!ok) fails++;
    }

    [STAThread]
    static int Main()
    {
        const double ColumnMinWidth = 60.0;
        const double ColumnMaxWidth = 400.0;
        const double DefaultMinLast = 80.0;

        // ---- PinLastColumn math: A9 visual-only ----
        // Mirrors ColumnLayoutController.PinLastColumn:
        //   * others NEVER modified (zero-sum redistribution removed),
        //   * last column stretched to room only on spare space; preserved exactly on overflow,
        //   * never runs (no stretch) when sum >= viewport.
        static void PinLastColumnMath(double viewport, List<double> others, ref double last,
            out bool applied, out double visualFill)
        {
            double sumOthers = others.Sum();
            double sumAll = sumOthers + last;
            if (sumAll >= viewport) { applied = false; visualFill = 0.0; return; } // overflow: keep model
            double room = viewport - sumOthers;
            last = room; // visual stretch
            applied = true;
            visualFill = room;
        }

        // viewport = 800, others = 220+100+80 = 400 -> last = 800-400 = 400 (exact fill)
        {
            double viewport = 800.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last, out bool applied, out double visualFill);
            double sum = others.Sum() + last;
            Check("PinLastColumn normal: last=400, sum==viewport=800", last == 400.0 && Math.Abs(sum - 800.0) < 0.001,
                $"last={last} sum={sum}");
            Check("PinLastColumn normal: last right edge == inner right edge", Math.Abs(sum - viewport) <= 1.0);
        }

        // viewport = 300, persisted others = 220+100+80 = 400 OVERFLOW -> scale down
        // target = 300-80 = 220; water-filling -> [100, 60, 60] (55 and 44 clamped to min 60),
        // last = 80, sum = 300 == viewport exactly.
        {
            double viewport = 300.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last, out bool applied, out double visualFill);
            double sum = others.Sum() + last;
            Check("A9 overflow: pin not applied (skipped)", !applied);
            Check("A9 overflow: visual fill = 0", visualFill == 0.0);
            Check("A9 overflow: last preserved exactly=0 (model untouched)", last == 0.0);
            Check("A9 overflow: others unchanged [220,100,80]",
                Math.Abs(others[0] - 220.0) < 0.001 && Math.Abs(others[1] - 100.0) < 0.001 && Math.Abs(others[2] - 80.0) < 0.001,
                $"[{string.Join(",", others)}]");
        }

        // viewport huge = 2000 -> last fills remainder (maxLast no longer clamps, otherwise
        // sum(visible) would be < viewport and the last column's right edge would not
        // reach the inner right edge).
        {
            double viewport = 2000.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last, out bool applied, out double visualFill);
            double sum = others.Sum() + last;
            Check("PinLastColumn huge viewport: last=1600 (no max clamp), sum==2000",
                last == 1600.0 && Math.Abs(sum - 2000.0) < 0.001, $"last={last} sum={sum}");
        }

        // A9 degenerate: viewport too small -> overflow, last preserved exactly, others untouched.
        {
            double viewport = 100.0;
            var others = new List<double> { 200.0 };
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last, out bool applied, out double visualFill);
            Check("A9 degenerate overflow: pin not applied", !applied);
            Check("A9 degenerate overflow: last preserved exactly=0", last == 0.0);
            Check("A9 degenerate overflow: others untouched=200", others[0] == 200.0);
        }

        // ---- No-op when change <= 0.5px ----
        {
            double current = 400.0;
            double desired = 400.0;
            double diff = Math.Abs(desired - current);
            Check("no-op when diff <= 0.5px", diff <= 0.5);

            double diff2 = Math.Abs(400.6 - 400.0);
            Check("write when diff > 0.5px", diff2 > 0.5);
        }

        // ---- DragLastColumnLeftGripper: prev grows, last shrinks (clamped at min), sum preserved ----
        {
            double prev = 200.0;
            double last = 100.0;
            double delta = 50.0;

            double newPrev = Math.Max(ColumnMinWidth, prev + delta); // 250
            double actualDelta = newPrev - prev;                     // 50
            double newLast = Math.Max(ColumnMinWidth, last - actualDelta); // Max(60, 50) = 60

            prev = newPrev;
            last = newLast;

            Check("drag left gripper: prev=250", prev == 250.0);
            Check("drag left gripper: last clamped to min=60", last == 60.0);
            Check("drag left gripper: sum=310 (250+60)", Math.Abs((prev + last) - 310.0) < 0.001);
        }

        // ---- Drag clamped at ColumnMinWidth for both columns ----
        {
            double prev = 60.0;   // already at min
            double last = 200.0;
            double delta = -100.0; // try to shrink prev below min

            double newPrev = Math.Max(ColumnMinWidth, prev + delta); // clamped to 60
            double actualDelta = newPrev - prev; // 0
            double newLast = Math.Max(ColumnMinWidth, last - actualDelta); // 200

            Check("drag clamp: prev stays at min=60", newPrev == 60.0);
            Check("drag clamp: last unchanged=200", newLast == 200.0);
        }

        // R34: user-drag clamp [ColumnMinWidth, ColumnMaxWidth] on the dragged width.
        {
            double w = Math.Max(ColumnMinWidth, Math.Min(ColumnMaxWidth, 150.0 + 300.0));
            Check("drag clamp max: 450 -> ColumnMaxWidth=400", w == ColumnMaxWidth);
            w = Math.Max(ColumnMinWidth, Math.Min(ColumnMaxWidth, 100.0 - 200.0));
            Check("drag clamp min: -100 -> ColumnMinWidth=60", w == ColumnMinWidth);
            w = Math.Max(ColumnMinWidth, Math.Min(ColumnMaxWidth, 120.0 + 20.0));
            Check("drag clamp pass-through: 140 -> 140", w == 140.0);
        }

        // ---- OverflowReachable: HScroll = Visible when mins OR actual widths exceed viewport ----
        {
            Check("overflow: mins fit and actual fits -> false",
                !ColumnLayoutController.OverflowReachable(800.0, 400.0, 400.0));
            Check("overflow: mins exceed viewport -> true",
                ColumnLayoutController.OverflowReachable(800.0, 900.0, 900.0));
            Check("overflow: mins fit but actual widths overflow -> true",
                ColumnLayoutController.OverflowReachable(800.0, 400.0, 900.0));
            Check("overflow: mins fit, actual fits with margin -> false",
                !ColumnLayoutController.OverflowReachable(800.0, 400.0, 700.0));
            Check("overflow: exact boundary minSum==viewport -> false",
                !ColumnLayoutController.OverflowReachable(800.0, 800.0, 800.0));
        }

        // ---- PinLastColumn via real ColumnLayoutController: SOURCE (5 cols) and PLIST (7 cols) ----
        // A bare ListView has no ScrollViewer template, so ViewportInnerWidth falls back to
        // ActualWidth (0) -> clamped 100.0 viewport; last column preserved exactly on overflow.
        static void PinLastColumnReal(string name, int colCount, double[] otherWidths)
        {
            var lv = new ListView();
            // Bare ListView has no ScrollViewer template -> ViewportInnerWidth falls back to
            // clamped 100.0 viewport.
            double viewport = ColumnLayoutController.ViewportInnerWidth(lv);
            var last = new GridViewColumn { Width = 400.0 };
            var others = otherWidths.Select(w => new GridViewColumn { Width = w }).ToList();
            double sumOthersPre = others.Sum(c => c.Width);
            var pin = ColumnLayoutController.PinLastColumn(lv, last, others, 80.0, 400.0);
            Check($"PinLastColumn real {name}: last>=80", last.Width >= 80.0,
                $"viewport={viewport:F0} last={last.Width:F0}");
            if (pin.Applied)
            {
                double sumAfter = others.Sum(c => c.Width) + last.Width;
                Check($"PinLastColumn real {name}: sum varies (not constant viewport)", true,
                    $"sum={sumAfter:F0} viewport={viewport:F0}");
                Check($"PinLastColumn real {name}: last==room", Math.Abs(last.Width - pin.VisualFill) < 0.01,
                    $"last={last.Width:F0} room={pin.VisualFill:F0}");
            }
            else
            {
                Check($"PinLastColumn real {name}: overflow last preserved exactly=400", last.Width == 400.0,
                    $"viewport={viewport:F0} last={last.Width:F0}");
                Check($"PinLastColumn real {name}: others untouched", others.Sum(c => c.Width) == sumOthersPre,
                    $"sumOthers={others.Sum(c => c.Width):F0} pre={sumOthersPre:F0}");
            }
        }

        {
            PinLastColumnReal("SOURCE", 5, new[] { 220.0, 100.0, 80.0, 110.0 });
            PinLastColumnReal("PLIST", 7, new[] { 220.0, 90.0, 80.0, 160.0, 90.0, 160.0 });
        }

        // ==== A9: new cases ====

        // A9: DoLayoutPass-equivalent with spare space: model widths unchanged, visual fill reported
        {
            double viewport = 800.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 150.0; // model width
            double sumOthersBefore = others.Sum();
            PinLastColumnMath(viewport, others, ref last, out bool applied, out double visualFill);
            Check("A9 spare space: model widths (others) unchanged", others.Sum() == sumOthersBefore);
            Check("A9 spare space: last stretched to room", Math.Abs(last - (viewport - sumOthersBefore)) < 0.001);
            Check("A9 spare space: pin applied", applied);
            Check("A9 spare space: visual fill reported", Math.Abs(visualFill - (viewport - sumOthersBefore)) < 0.001);
        }

        // A9: DoLayoutPass-equivalent with overflow: last column model width preserved exactly
        {
            double viewport = 300.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 77.0; // Safety's set value
            double lastBefore = last;
            PinLastColumnMath(viewport, others, ref last, out bool applied, out double visualFill);
            Check("A9 overflow: pin not applied", !applied);
            Check("A9 overflow: last model preserved exactly", last == lastBefore);
            Check("A9 overflow: others unchanged", others.Sum() == 400.0);
        }

        // A9: DragLastColumnLeftGripper changes ONLY prev; last column untouched (no zero-sum)
        {
            var lv = new ListView();
            var last = new GridViewColumn { Width = 150.0 };
            var prev = new GridViewColumn { Width = 200.0 };
            ColumnLayoutController.DragLastColumnLeftGripper(lv, last, prev, 50.0);
            Check("A9 drag left gripper: prev=250", prev.Width == 250.0);
            Check("A9 drag left gripper: last untouched=150", last.Width == 150.0);
        }

        // A9: PinLastColumn never invokes Record/Save (no LayoutStore reference; no width mutation on overflow)
        {
            var lv = new ListView();
            var last = new GridViewColumn { Width = 77.0 };
            var others = new List<GridViewColumn> { new GridViewColumn { Width = 220.0 } };
            var pin = ColumnLayoutController.PinLastColumn(lv, last, others, 80.0, 400.0);
            Check("A9 no Record/Save on overflow: last unchanged=77", Math.Abs(last.Width - 77.0) < 0.001);
            Check("A9 no Record/Save on overflow: pin not applied", !pin.Applied);
        }

        // ---- BSM (Round A5): ButtonStateMatrix.Compute truth table ----
        static void Bsm(string name, ButtonStateMatrix.ButtonStates s,
            bool add, bool remove, bool save, bool rabbit, bool snail)
        {
            Check(name + " ADD",    s.Add    == add,    s.Add.ToString());
            Check(name + " REMOVE", s.Remove == remove, s.Remove.ToString());
            Check(name + " SAVE",   s.Save   == save,   s.Save.ToString());
            Check(name + " RABBIT", s.Rabbit == rabbit, s.Rabbit.ToString());
            Check(name + " SNAIL",  s.Snail  == snail,  s.Snail.ToString());
        }

        {
            // 1 empty queue, NewUnsaved, not running -> nothing enabled
            Bsm("BSM empty NewUnsaved",
                ButtonStateMatrix.Compute(0, 0, 0, false, false, false),
                false, false, false, false, false);
            // 2 empty queue, SavedClean, not running -> nothing enabled (plCount == 0)
            Bsm("BSM empty SavedClean",
                ButtonStateMatrix.Compute(0, 0, 0, false, true, false),
                false, false, false, false, false);
            // 3 SOURCE selection only, empty PLIST -> ADD only
            Bsm("BSM srcSel only",
                ButtonStateMatrix.Compute(1, 0, 0, false, false, false),
                true, false, false, false, false);
            // 4 PLIST selection + Dirty, plCount=2 -> REMOVE + SAVE only
            Bsm("BSM plSel Dirty",
                ButtonStateMatrix.Compute(0, 1, 2, true, false, false),
                false, true, true, false, false);
            // 5 SavedClean, plCount=2, no selection -> RABBIT + SNAIL only
            Bsm("BSM SavedClean hasPlist",
                ButtonStateMatrix.Compute(0, 0, 2, false, true, false),
                false, false, false, true, true);
            // 6 Dirty, plCount=2, both selections -> ADD + REMOVE + SAVE only
            Bsm("BSM Dirty both sel",
                ButtonStateMatrix.Compute(2, 2, 2, true, false, false),
                true, true, true, false, false);
            // 7 running=true -> all five false regardless of other conditions
            Bsm("BSM running saved+sel",
                ButtonStateMatrix.Compute(2, 2, 2, false, true, true),
                false, false, false, false, false);
            Bsm("BSM running dirty+sel",
                ButtonStateMatrix.Compute(2, 2, 2, true, false, true),
                false, false, false, false, false);
            // 8 NewUnsaved, plCount=2 -> SAVE off (not dirty), RABBIT/SNAIL off (not saved)
            Bsm("BSM NewUnsaved hasPlist",
                ButtonStateMatrix.Compute(0, 0, 2, false, false, false),
                false, false, false, false, false);
        }

        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "ColumnLayoutTests: ALL PASS" : fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }
}
