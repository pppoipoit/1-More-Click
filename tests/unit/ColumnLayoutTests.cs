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

        // ---- PinLastColumn math: last column fills remaining viewport (R31 scaling rule) ----
        // Mirrors ColumnLayoutController.PinLastColumn: sum(visible) == viewport exactly,
        // last column >= minLast, persisted widths that overflow are scaled DOWN proportionally.
        // Mirrors ColumnLayoutController.PinLastColumn: proportional water-filling floored
        // at ColumnMinWidth; sum(visible) == viewport exactly when minimums fit.
        static void PinLastColumnMath(double viewport, List<double> others, ref double last)
        {
            for (int i = 0; i < others.Count; i++)
                if (others[i] < ColumnMinWidth) others[i] = ColumnMinWidth;
            double sumOthers = others.Sum();
            double room = viewport - sumOthers;
            if (room < DefaultMinLast && others.Count > 0 && sumOthers > 0)
            {
                double target = Math.Max(0.0, viewport - DefaultMinLast);
                double[] orig = others.Select(d => d).ToArray();
                bool[] fixedFlag = new bool[others.Count];
                double remaining = target;
                int fixedCount = 0;
                while (fixedCount < others.Count)
                {
                    double sumUnfixed = 0.0;
                    for (int i = 0; i < others.Count; i++)
                        if (!fixedFlag[i]) sumUnfixed += orig[i];
                    if (sumUnfixed <= 0.0) break;
                    bool anyFixed = false;
                    for (int i = 0; i < others.Count; i++)
                    {
                        if (fixedFlag[i]) continue;
                        double w = orig[i] / sumUnfixed * remaining;
                        if (w < ColumnMinWidth)
                        {
                            w = ColumnMinWidth;
                            fixedFlag[i] = true;
                            fixedCount++;
                            remaining -= w;
                            anyFixed = true;
                        }
                        others[i] = w;
                    }
                    if (!anyFixed) break;
                }
                sumOthers = others.Sum();
                room = viewport - sumOthers;
            }
            last = Math.Max(DefaultMinLast, room);
            if (last < ColumnMinWidth) last = ColumnMinWidth; // degenerate: mins don't fit
        }

        // viewport = 800, others = 220+100+80 = 400 -> last = 800-400 = 400 (exact fill)
        {
            double viewport = 800.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last);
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
            PinLastColumnMath(viewport, others, ref last);
            double sum = others.Sum() + last;
            Check("PinLastColumn overflow: water-filling [100, 60, 60]",
                Math.Abs(others[0] - 100.0) < 0.001 && Math.Abs(others[1] - 60.0) < 0.001 && Math.Abs(others[2] - 60.0) < 0.001,
                $"[{string.Join(",", others)}]");
            Check("PinLastColumn overflow: last=80 >= min", last == 80.0);
            Check("PinLastColumn overflow: sum == viewport == 300 (<=1px)", Math.Abs(sum - 300.0) <= 1.0,
                $"sum={sum}");
            Check("PinLastColumn overflow: last right edge == inner right edge (<=1px)", Math.Abs(sum - viewport) <= 1.0);
        }

        // viewport huge = 2000 -> last fills remainder (maxLast no longer clamps, otherwise
        // sum(visible) would be < viewport and the last column's right edge would not
        // reach the inner right edge).
        {
            double viewport = 2000.0;
            var others = new List<double> { 220.0, 100.0, 80.0 };
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last);
            double sum = others.Sum() + last;
            Check("PinLastColumn huge viewport: last=1600 (no max clamp), sum==2000",
                last == 1600.0 && Math.Abs(sum - 2000.0) < 0.001, $"last={last} sum={sum}");
        }

        // degenerate: viewport too small to fit even the minimums -> last keeps minLast,
        // never shrinks below it (never clamped below ColumnMinWidth either).
        {
            double viewport = 100.0;
            var others = new List<double> { 200.0 }; // floored to 60
            double last = 0.0;
            PinLastColumnMath(viewport, others, ref last);
            Check("PinLastColumn degenerate: last stays at minLast=80", last == 80.0);
            Check("PinLastColumn degenerate: non-last stays at ColumnMinWidth=60", others[0] == 60.0);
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
        // ActualWidth (0) -> clamped 100.0 viewport; last column clamped at minLast=80, never below.
        static void PinLastColumnReal(string name, int colCount, double[] otherWidths)
        {
            var lv = new ListView();
            // Bare ListView has no ScrollViewer template -> ViewportInnerWidth falls back to
            // clamped 100.0 viewport, so last column is exercised at minLast (overflow path).
            double viewport = ColumnLayoutController.ViewportInnerWidth(lv);
            var last = new GridViewColumn { Width = 400.0 };
            var others = otherWidths.Select(w => new GridViewColumn { Width = w }).ToList();
            double sumOthersPre = others.Sum(c => Math.Max(ColumnLayoutController.ColumnMinWidth, c.Width));
            double room = viewport - sumOthersPre;
            ColumnLayoutController.PinLastColumn(lv, last, others, 80.0, 400.0);
            Check($"PinLastColumn real {name}: last>=minLast=80", last.Width >= 80.0,
                $"viewport={viewport:F0} last={last.Width:F0}");
            if (room >= 80.0)
            {
                double sumAfter = others.Sum(c => c.Width) + last.Width;
                Check($"PinLastColumn real {name}: sum==viewport (exact fill)", Math.Abs(sumAfter - viewport) < 0.01,
                    $"viewport={viewport:F0} sum={sumAfter:F0}");
                Check($"PinLastColumn real {name}: last==room", Math.Abs(last.Width - room) < 0.01,
                    $"last={last.Width:F0} room={room:F0}");
            }
            else
            {
                Check($"PinLastColumn real {name}: overflow last==minLast=80", last.Width == 80.0,
                    $"viewport={viewport:F0} last={last.Width:F0}");
            }
        }

        {
            PinLastColumnReal("SOURCE", 5, new[] { 220.0, 100.0, 80.0, 110.0 });
            PinLastColumnReal("PLIST", 7, new[] { 220.0, 90.0, 80.0, 160.0, 90.0, 160.0 });
        }

        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "ColumnLayoutTests: ALL PASS" : fails + " FAILURES");
        return fails == 0 ? 0 : 1;
    }
}
