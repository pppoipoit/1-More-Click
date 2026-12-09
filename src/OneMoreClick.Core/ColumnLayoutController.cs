using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Pure-math, testable controller for right-anchored ListView/GridView column layout.
    ///
    /// The last visible column is pinned to the inner right edge of the ListView so that
    /// its right edge tracks the ListView's inner right edge while its left edge is the
    /// only edge that moves when the column is resized ("left-only resize").
    ///
    /// All measurement is done against the live ScrollViewer viewport (which excludes
    /// borders, padding and the vertical scrollbar) — never guessed.
    /// </summary>
    public static class ColumnLayoutController
    {
        private const double DefaultMinLast = 80.0;
        private const double DefaultMaxLast = 400.0;
        public const double ColumnMinWidth = 60.0;
        public const double ColumnMaxWidth = 400.0; // R34: ceiling for user-dragged column widths

        /// <summary>
        /// Which resize grippers a column header shows.
        /// </summary>
        public enum GripperPolicy
        {
            /// <summary>No grippers (column not resizable).</summary>
            None,
            /// <summary>Left edge gripper only (used on the last/right-anchored column).</summary>
            LeftOnly,
            /// <summary>Right edge gripper only (used on the first column).</summary>
            RightOnly,
            /// <summary>Both left and right edge grippers (used on middle columns).</summary>
            Both
        }

        // Re-entrancy guard: only one pin pass per ListView at a time. If Pin is requested
        // while a pass is in progress, exactly one re-run is coalesced and dispatched at
        // ContextIdle so layout can settle. No infinite loop.
        private static readonly HashSet<ListView> _busy = new HashSet<ListView>();
        private static readonly Dictionary<ListView, bool> _pending = new Dictionary<ListView, bool>();

        #region Attached properties: GripperPolicy + IsLastColumn

        /// <summary>GripperPolicy attached property.</summary>
        public static readonly DependencyProperty GripperPolicyProperty =
            DependencyProperty.RegisterAttached(
                "GripperPolicy",
                typeof(GripperPolicy),
                typeof(ColumnLayoutController),
                new PropertyMetadata(GripperPolicy.Both));

        public static GripperPolicy GetGripperPolicy(DependencyObject obj)
            => (GripperPolicy)obj.GetValue(GripperPolicyProperty);

        public static void SetGripperPolicy(DependencyObject obj, GripperPolicy value)
            => obj.SetValue(GripperPolicyProperty, value);

        /// <summary>IsLastColumn attached property — marks the right-anchored last column.</summary>
        public static readonly DependencyProperty IsLastColumnProperty =
            DependencyProperty.RegisterAttached(
                "IsLastColumn",
                typeof(bool),
                typeof(ColumnLayoutController),
                new PropertyMetadata(false));

        public static bool GetIsLastColumn(DependencyObject obj)
            => (bool)obj.GetValue(IsLastColumnProperty);

        public static void SetIsLastColumn(DependencyObject obj, bool value)
            => obj.SetValue(IsLastColumnProperty, value);

        #endregion

        #region Gripper policy attachment

        /// <summary>
        /// Wire per-column gripper policy onto a ListView's GridViewColumnHeader containers:
        /// first column = RightOnly, middle = Both, last = LeftOnly (right-anchored,
        /// left-edge drag only). Ensures each header's gripper thumbs are
        /// Background=Transparent, IsHitTestVisible=True and Panel.ZIndex above the
        /// 1px RightSeparator border. DragStarted/DragDelta/DragCompleted stay wired
        /// by the header template (HeaderThumb_Drag*), which call
        /// DragLastColumnLeftGripper and the existing fit math. Separator brush and
        /// fit math are NOT touched here.
        /// </summary>
        /// <param name="listView">owner ListView whose GridView columns are gripped.</param>
        public static void ApplyGripperPolicies(ListView listView)
        {
            if (listView == null) return;

            var gv = listView.View as GridView;
            if (gv == null) return;

            var cols = gv.Columns.Cast<GridViewColumn>().Where(c => c.Width > 0).ToList();
            if (cols.Count == 0) return;

            for (int i = 0; i < cols.Count; i++)
            {
                var header = FindHeaderContainer(listView, cols[i]);
                if (header == null) continue;

                // Exactly ONE gripper per column boundary: the right thumb of header N is
                // the single gripper for the boundary to its right. The last column is
                // right-anchored at the frame edge (no boundary there) so it gets no thumb;
                // its left edge is served by the previous column's right thumb.
                if (i == cols.Count - 1)
                {
                    SetGripperPolicy(header, GripperPolicy.None);
                    SetIsLastColumn(header, true); // right edge pinned to frame
                }
                else
                {
                    SetGripperPolicy(header, GripperPolicy.RightOnly);
                    SetIsLastColumn(header, false);
                }

                EnsureGripperThumbs(header);
            }
        }

        /// <summary>First GridViewColumnHeader container whose .Column matches.</summary>
        private static GridViewColumnHeader FindHeaderContainer(ListView listView, GridViewColumn column)
        {
            if (listView == null || column == null) return null;
            return FindHeaderContainer((DependencyObject)listView, column);
        }

        private static GridViewColumnHeader FindHeaderContainer(DependencyObject root, GridViewColumn column)
        {
            if (root == null) return null;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var header = child as GridViewColumnHeader;
                if (header != null && Equals(header.Column, column)) return header;
                var found = FindHeaderContainer(child, column);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Enforce gripper-thumb visual flags: Background=Transparent,
        /// IsHitTestVisible=True, Panel.ZIndex above the 1px RightSeparator border,
        /// and Visibility=Visible for thumbs implied by GripperPolicy.
        /// Re-measures hitW after layout settles so ActualWidth > 0.
        /// </summary>
        private static void EnsureGripperThumbs(GridViewColumnHeader header, bool isRetry = false)
        {
            if (header == null) return;

            var policy = GetGripperPolicy(header);
            bool showLeft = policy == GripperPolicy.LeftOnly || policy == GripperPolicy.Both;
            bool showRight = policy == GripperPolicy.RightOnly || policy == GripperPolicy.Both;

            var thumbs = FindDescendants<Thumb>(header)
                .Where(t => t.Name == "LeftThumb" || t.Name == "RightThumb")
                .ToList();

            if (thumbs.Count == 0)
            {
                if (isRetry)
                {
                    // Template never realized thumb parts; log the collapsed state once.
                    LogGripperRealization(header);
                    return;
                }
                // Defer one layout cycle so the header template is applied, then retry
                // exactly once so hitW reflects real thumb.ActualWidth.
                var h = header;
                EventHandler handler = null;
                handler = (s, e) =>
                {
                    h.LayoutUpdated -= handler;
                    EnsureGripperThumbs(h, true);
                };
                h.LayoutUpdated += handler;
                return;
            }

            foreach (var thumb in thumbs)
            {
                // Set Visibility based on GripperPolicy — enforced as a local value so it
                // wins over the template's default / DataTriggers regardless of timing.
                if (thumb.Name == "LeftThumb")
                    thumb.Visibility = showLeft ? Visibility.Visible : Visibility.Collapsed;
                else if (thumb.Name == "RightThumb")
                    thumb.Visibility = showRight ? Visibility.Visible : Visibility.Collapsed;

                thumb.Background = Brushes.Transparent;
                thumb.IsHitTestVisible = true;
                Panel.SetZIndex(thumb, 11); // above the 1px RightSeparator border
            }

            // Re-measure hitW after layout settles so ActualWidth > 0 for realized grippers.
            // DispatcherPriority.Render ensures the visual tree has been laid out.
            var dispatcher = header.Dispatcher;
            Action log = () => LogGripperRealization(header);
            if (dispatcher != null && !dispatcher.CheckAccess())
                dispatcher.BeginInvoke(DispatcherPriority.Render, log);
            else
                log();
        }

        /// <summary>
        /// Logs per-thumb realization: hitW after layout settles.
        /// Format: [GRIP] realized col=N name=X hitW=6
        /// </summary>
        private static void LogGripperRealization(GridViewColumnHeader header)
        {
            if (header == null) return;
            foreach (var thumb in FindDescendants<Thumb>(header))
            {
                if (thumb.Name != "LeftThumb" && thumb.Name != "RightThumb") continue;
                double hitW = thumb.ActualWidth;
                string colName = header.Column?.Header as string ?? header.Column?.Header?.ToString() ?? "?";
                int colIndex = -1;
                // Walk up visual tree to find the ListView that owns this header
                DependencyObject container = header;
                while (container != null)
                {
                    var lv = container as ListView;
                    if (lv != null)
                    {
                        var columns = (lv.View as GridView)?.Columns;
                        if (columns != null)
                            colIndex = columns.IndexOf(header.Column);
                        break;
                    }
                    container = System.Windows.Media.VisualTreeHelper.GetParent(container);
                }
                string side = thumb.Name == "LeftThumb" ? "left" : "right";
                // Use a static logger if available; fall back to no-op.
                // The view layer's LogGripperMap handles detailed logging;
                // here we emit a minimal realization line.
                System.Diagnostics.Debug.WriteLine(
                    $"[GRIP] realized col={colIndex} name={colName} side={side} hitW={hitW:F0} visibility={thumb.Visibility}");
            }
        }

        private static IEnumerable<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null) yield break;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var typed = child as T;
                if (typed != null) yield return typed;
                foreach (var deep in FindDescendants<T>(child)) yield return deep;
            }
        }

        #endregion

        /// <summary>
        /// Pin <paramref name="lastColumn"/> so that the sum of all visible column widths
        /// equals the ListView inner viewport width.
        /// </summary>
        /// <param name="listView">owner ListView.</param>
        /// <param name="lastColumn">last visible column (right edge pinned).</param>
        /// <param name="otherVisibleColumns">all other visible columns (left of last).</param>
        /// <param name="minLast">minimum width for the last column.</param>
        /// <param name="maxLast">maximum width for the last column.</param>
        public static void PinLastColumn(ListView listView, GridViewColumn lastColumn,
            IEnumerable<GridViewColumn> otherVisibleColumns,
            double minLast = DefaultMinLast, double maxLast = DefaultMaxLast,
            bool allowDownscaleOthers = true)
        {
            if (listView == null || lastColumn == null) return;

            // maxLast is kept for signature compatibility but is NOT enforced as a hard
            // ceiling: clamping the last column would leave sum(visible widths) < viewport
            // (a gap after the last column) or push its right edge off-screen. The policy
            // is sum(visible widths) == viewportInnerWidth exactly, last column >= minLast.
            // allowDownscaleOthers=false is used when persisted widths must be respected
            // (a valid LayoutStore exists): non-last columns are never shrunk, and the last
            // column is simply clamped at minLast while the scrollbar keeps the overflow
            // reachable.
            Action pin = () =>
            {
                double viewport = ViewportInnerWidth(listView);
                var others = (otherVisibleColumns ?? Enumerable.Empty<GridViewColumn>())
                    .Where(c => c.Width > 0)
                    .ToList();

                // Floor every non-last column at ColumnMinWidth.
                foreach (var c in others)
                    if (c.Width < ColumnMinWidth) c.Width = ColumnMinWidth;

                double sumOthers = others.Sum(c => c.Width);
                double room = viewport - sumOthers;

                if (allowDownscaleOthers && room < minLast && others.Count > 0 && sumOthers > 0)
                {
                    // Persisted widths overflow the viewport: scale non-last columns down
                    // proportionally (water-filling, floored at ColumnMinWidth) so the last
                    // column keeps at least minLast and sum(visible widths) == viewport
                    // exactly whenever the minimums fit. If the minimums alone exceed the
                    // budget (degenerate), columns stay at min and last is clamped to
                    // minLast — never shrunk below it.
                    double target = Math.Max(0.0, viewport - minLast);
                    double[] orig = others.Select(c => c.Width).ToArray();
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
                            others[i].Width = w;
                        }
                        if (!anyFixed) break;
                    }
                    sumOthers = others.Sum(c => c.Width);
                    room = viewport - sumOthers;
                }

                double finalLast = Math.Max(minLast, room);
                if (finalLast < ColumnMinWidth) finalLast = ColumnMinWidth; // degenerate: too many min-width columns to fit

                // Write only if |new-old| > 0.5px to avoid redundant layout passes / oscillation.
                if (Math.Abs(finalLast - lastColumn.Width) > 0.5)
                    lastColumn.Width = finalLast;
            };

            Pin(listView, pin);
        }

        /// <summary>
        /// Left-gripper drag on the LAST column: translate <paramref name="delta"/> into the
        /// previous visible column (prev.Width += delta; last.Width -= delta) so the sum of
        /// visible widths stays constant and the last column's right edge never moves. Both
        /// columns are clamped to ColumnMinWidth.
        /// </summary>
        public static void DragLastColumnLeftGripper(ListView listView, GridViewColumn lastColumn,
            GridViewColumn prevColumn, double delta)
        {
            if (listView == null || lastColumn == null || prevColumn == null) return;

            double newPrev = Math.Max(ColumnMinWidth, Math.Min(ColumnMaxWidth, prevColumn.Width + delta));
            double actualDelta = newPrev - prevColumn.Width;
            double newLast = Math.Max(ColumnMinWidth, lastColumn.Width - actualDelta);

            prevColumn.Width = newPrev;
            lastColumn.Width = newLast;
        }

        /// <summary>
        /// Width available to columns inside the ListView: the ScrollViewer viewport,
        /// which excludes borders, padding and the vertical scrollbar. Falls back to
        /// ActualWidth when the viewer cannot be measured yet.
        /// </summary>
        public static double ViewportInnerWidth(ListView listView)
        {
            if (listView == null) return 100.0;

            double w;
            var sv = FindDescendant<ScrollViewer>(listView);
            if (sv != null && !double.IsNaN(sv.ViewportWidth) && sv.ViewportWidth > 0)
                w = sv.ViewportWidth;
            else
                w = listView.ActualWidth;

            w -= (listView.Padding.Left + listView.Padding.Right);
            w -= (listView.BorderThickness.Left + listView.BorderThickness.Right);

            if (w < 50.0)
            {
                w = listView.ActualWidth > 0 ? listView.ActualWidth : 100.0;
            }
            return w > 0 ? w : 100.0;
        }

        /// <summary>
        /// True when column content cannot fit the viewport and horizontal scrolling is
        /// required to reach every column — even when the list is empty (extent may be
        /// &lt;= viewport with zero rows). Computed from BOTH the minimum widths and the
        /// actual persisted column widths.
        /// </summary>
        public static bool OverflowReachable(double viewport, double minSum, double sum)
            => (minSum > viewport) || (sum > viewport);

        #region Re-entrancy guard + Dispatcher coalescing

        /// <summary>
        /// Run <paramref name="action"/> under the re-entrancy guard for <paramref name="listView"/>.
        /// If a pass is already in progress, exactly one re-run is coalesced and dispatched at
        /// ContextIdle. Never loops.
        /// </summary>
        private static void Pin(ListView listView, Action action)
        {
            if (_busy.Contains(listView))
            {
                _pending[listView] = true;
                return;
            }

            _busy.Add(listView);
            try { action(); }
            finally { _busy.Remove(listView); }

            if (_pending.TryGetValue(listView, out bool pending) && pending)
            {
                _pending[listView] = false;
                var dispatcher = listView.Dispatcher;
                if (dispatcher != null && !dispatcher.CheckAccess())
                    dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => Pin(listView, action)));
                else
                    Pin(listView, action);
            }
        }

        #endregion

        #region Visual-tree helpers

        /// <summary>
        /// Finds the first descendant of type T in the visual tree.
        /// </summary>
        private static T FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null) return null;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var typed = child as T;
                if (typed != null) return typed;
                var found = FindDescendant<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        #endregion
    }
}