using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Data;
using System.Globalization;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Core.Services.SwitchLibrary;

namespace OneMoreClick.Views
{
    public partial class ForegroundTab : UserControl
    {
        // ==== row view-model for SOURCE / PLIST lists (bound from XAML DataTemplates) ====
        // Implements INotifyPropertyChanged so safety-badge / status cell changes
        // pushed after construction (e.g. deferred classification) reflect in the UI.
        public class FgFileVm : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;

            private void Set(ref string field, string value, [CallerMemberName] string prop = null)
            {
                if (string.Equals(field, value, StringComparison.Ordinal)) return;
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
            }

            private void SetBool(ref bool field, bool value, [CallerMemberName] string prop = null)
            {
                if (field == value) return;
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
            }

            private string _fullPath;
            public string FullPath { get => _fullPath; set => Set(ref _fullPath, value); }

            private string _relativePath;
            public string RelativePath { get => _relativePath; set => Set(ref _relativePath, value); }

            private string _args;
            public string Args { get => _args; set => Set(ref _args, value); }

            private string _name;
            public string Name { get => _name; set => Set(ref _name, value); }

            private string _size;
            public string Size { get => _size; set => Set(ref _size, value); }

            private string _type;
            public string Type { get => _type; set => Set(ref _type, value); }

            private string _dateModified;
            public string DateModified { get => _dateModified; set => Set(ref _dateModified, value); }

            private string _status;
            public string Status { get => _status; set => Set(ref _status, value); }    // known / no-switch / unknown

            private string _switch;
            public string Switch { get => _switch; set => Set(ref _switch, value); }    // silent switch shown on PLIST row

            private bool _turboCompatible;
            public bool TurboCompatible { get => _turboCompatible; set => SetBool(ref _turboCompatible, value); }

            private string _safetyLabel;
            public string SafetyLabel { get => _safetyLabel; set => Set(ref _safetyLabel, value); }    // safety badge text

            private string _safetyColor;
            public string SafetyColor { get => _safetyColor; set => Set(ref _safetyColor, value); }    // hex #AARRGGBB badge background
            private string _resolvedFamily;
            public string ResolvedFamily { get => _resolvedFamily; set => Set(ref _resolvedFamily, value); }    // family resolved by the background learn loop (hash path); never touched by ADD sync path
            public SafetyBucket SafetyBucket;    // safety bucket from CreateRowVm classification; used for tier gate at ADD fallback

            public static FgFileVm FromPath(string path, string args = "")
            {
                var vm = new FgFileVm
                {
                    FullPath = path,
                    Args = args ?? string.Empty,
                    RelativePath = string.Empty,
                    Name = Path.GetFileName(path),
                    Size = "-",
                    Type = "File",
                    DateModified = "-",
                    Status = string.Empty,
                    Switch = string.Empty,
                    TurboCompatible = true,
                    SafetyLabel = string.Empty,
                    SafetyColor = string.Empty
                };
                try
                {
                    var fi = new FileInfo(path);
                    if (fi.Exists)
                    {
                        vm.Size = FormatSize(fi.Length);
                        vm.Type = DescribeType(fi.Extension);
                        vm.DateModified = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm");
                    }
                }
                catch { }
                return vm;
            }

            internal static string FormatSize(long bytes)
            {
                if (bytes < 1024) return bytes + " B";
                if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#") + " KB";
                if (bytes < 1024L * 1024 * 1024) return (bytes / (1024.0 * 1024)).ToString("0.#") + " MB";
                return (bytes / (1024.0 * 1024 * 1024)).ToString("0.##") + " GB";
            }

            internal static string DescribeType(string ext)
                => string.IsNullOrEmpty(ext) ? "File" : ext.TrimStart('.').ToUpperInvariant() + " File";
        }

        private const string PlaceholderTag = "__PLACEHOLDER__";

        private enum SessionState { NewUnsaved, SavedClean, Dirty }

        private readonly ObservableCollection<FgFileVm> _plist = new();
        private readonly ObservableCollection<FgFileVm> _sourceFiles = new();



        private const string PlistReorderFormat = "OneMoreClick/PlistReorder";

        // Session checkpoint (SAVE target): %LOCALAPPDATA%\1MoreClick\session.1mt - never shown in a dialog.
        private static readonly string SessionDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "1MoreClick");
        private static readonly string SessionFilePath = Path.Combine(SessionDirectory, "session.1mt");

        private int? _dragStartIndex;    // PLIST row index the drag started on; null when not dragging
        private Point _dragStartPoint;   // mouse position at drag start (threshold check)

        // -- column resize state --
        private const double ColumnMinWidth = 60.0;

        // D2 layout-pass guard: coalesces SizeChanged / viewport-changed pin passes.
        // Only one pass runs at a time; writes lastColumn.Width only when |delta| > 0.5px.
        private bool _layoutPass;

        // R33: throttle fit logging to once per settle cycle per list.
        private bool _fitLoggedSource;
        private bool _fitLoggedPlist;

        // R34: drag-in-progress guard for column resize. Set on DragStarted, cleared on
        // DragCompleted; layout passes must not re-pin while the user is dragging.
        private bool _dragging;

        // D3: true when a valid persisted store exists for a list. When true, DoLayoutPass must
        // NOT reset column widths (scrollbar visibility only) — stored widths win over defaults.
        private readonly Dictionary<string, bool> _storeApplied =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // A9: model width of the last column before any visual stretch by PinLastColumn,
        // captured from the LayoutStore (not the stretched visual width) so RecordLayout
        // (user-initiated) persists model widths and Safety keeps its set value across
        // close/reopen and across overflow.
        private readonly Dictionary<string, double> _lastModelWidth =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        // D5: last observed inner viewport width per list, used to suppress oscillation passes.
        private readonly Dictionary<string, double> _lastViewport =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        // D5: lists inside a suppressed-pass burst — logged at most once per burst.
        private readonly HashSet<string> _suppressedLogged = new HashSet<string>();

        private GridViewColumn _dragColumn;
        private string _dragListName;
        private int _dragColIndex;
        private char _dragEdge; // 'L' = left edge, 'R' = right edge

        // D3: LayoutStore for column width/order/visible persistence.
        private LayoutStore _layoutStore;

        private bool _isRunning;

        // T4: switch DB context loaded at startup from the app's Data folder.
        private SwitchDbContext _switchDb;
        // T3: owner-editable switch rules (Data\\SwitchRules.json).
        private SwitchRules _switchRules;
        // L7-fix-c: deployed LocalLearned.json path (Data folder next to the exe).
        private string _localLearnedJsonPath;
        // L7-fix-c: bounds full-file SHA256 computations at <= 2 concurrent.
        // Shared by the ADD learn loop; the UI thread is never blocked by hashing.
        private static readonly SemaphoreSlim _hashSemaphore = new SemaphoreSlim(2, 2);

        // R6: last emitted action-bar button 5-tuple; [BTN] log fires only on actual change.
        private bool _btnAdd, _btnRemove, _btnSave, _btnRabbit, _btnSnail;
        private bool _btnLogged;

        private bool _builderMode = true;   // true = Screen 2 (builder) by default (owner directive); false = Screen 1 (empty)
        private SessionState _state = SessionState.NewUnsaved;
        private string _sourcePath;         // bound plist file path; null if none
        private string _rootFolderName;     // set on first ADD (current SOURCE folder name)
        private string _originalDrive;      // set on first ADD (drive letter, e.g. "C:")
        private string _anchorRoot;         // full path of SOURCE folder at first ADD (relative base)
        private string _currentFolder;      // currently selected SOURCE folder

        public ForegroundTab()
        {
            InitializeComponent();

            // Safety diagnostics: route t2_map file-I/O diagnostics through the tab log.
            SafetyRules.Log = s => Log(s);

            // FIX A (R32): resolve + validate the column-separator brush once the theme
            // resources are loaded; log the actual value and fall back if it would be invisible.
            this.Loaded += ForegroundTab_Loaded;

            // D3: LayoutStore — load BEFORE first populate so persisted widths apply.
            _layoutStore = new LayoutStore(AppDomain.CurrentDomain.BaseDirectory, s => Dispatcher.BeginInvoke(new Action(() => Log(s))));
            _layoutStore.Load();

            // T4: load silent-switch databases from the app's Data folder at startup.
            // Convention: AppDomain.CurrentDomain.BaseDirectory\Data\<file>.json (same pattern as LayoutStore base dir).
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            _localLearnedJsonPath = Path.Combine(dataDir, "LocalLearned.json");
            _switchDb = SwitchResolver.Load(dataDir);
            int ssCount = _switchDb?.SilentSwitchDb?.Entries?.Count ?? 0;
            int chocoCount = _switchDb?.ChocolateyDb?.Entries?.Count ?? 0;
            int learnedCount = _switchDb?.LocalLearnedDb?.Entries?.Count ?? 0;
            Log(string.Format("[SWITCHDB] loaded silent={0} choco={1} learned={2} from {3}", ssCount, chocoCount, learnedCount, dataDir));

            // T3: load owner-editable switch rules from Data\SwitchRules.json.
            string rulesPath = Path.Combine(dataDir, "SwitchRules.json");
            _switchRules = SwitchRulesLoader.Load(rulesPath);
            SwitchRulesLoader.Log = s => Log(s);
            int famCount = _switchRules?.FamilySwitches?.Count ?? 0;
            int tierCount = _switchRules?.TierRules?.Count ?? 0;
            int repackCount = _switchRules?.SfxRepackAppKeys?.Count ?? 0;
            Log(string.Format("[RULES] families={0} tiers={1} repackOverrides={2}", famCount, tierCount, repackCount));

            if (!Directory.Exists(dataDir))
            {
                Log("[SWITCHDB] missing Data folder — continuing with empty databases.");
            }
            else
            {
                foreach (string dbFile in new string[] { "SilentSwitchDB.json", "LocalLearned.json", "ChocolateySwitchDB.json" })
                {
                    string dbPath = Path.Combine(dataDir, dbFile);
                    if (!File.Exists(dbPath))
                    {
                        Log("[SWITCHDB] missing " + dbFile + " — continuing with the others.");
                    }
                }
            }

            // Close save: persist any user-initiated layout changes on exit (reason=close).
            this.Unloaded += (s, e) => { try { _layoutStore.Save("close"); } catch { } };

            SourceFileList.ItemsSource = _sourceFiles;
            PlistFileList.ItemsSource = _plist;
            // F2: gripper policies + log deferred to ForegroundTab_Loaded (DispatcherPriority.Loaded)
            // once header containers are realized; see ApplyGripperPoliciesAndLog() there.

            // D3: persisted widths/order/visibility are applied after the GridView columns are
            // realized (ForegroundTab_Loaded -> ApplyPersistedLayout). Stored values win over
            // defaults; DoLayoutPass never resets column widths when a valid store exists.

            LogColumnTemplateDiagnostics();
            InitSourceTree();
            UpdateScreen();
            // Pin the SOURCE tree's horizontal scrollbar to the same thickness as the
            // vertical scrollbar (12px). The shared CustomScrollBar template (Styles.xaml)
            // forces Width=12 on vertical bars but leaves the horizontal bar's Height to
            // the default, and a local implicit ScrollBar override may not reach the
            // TreeView's internal ScrollBars, so set it directly on the live ScrollBar.
            PinSourceTreeHorizontalScrollbarThickness();

            // D2: layout pass on SizeChanged + ScrollViewer viewport change (change-detected,
            // coalesced by _layoutPass guard + Dispatcher.BeginInvoke(Background)).
            SourceFileList.SizeChanged += (s, e) => RequestLayoutPass(SourceFileList, "SOURCE");
            PlistFileList.SizeChanged += (s, e) => RequestLayoutPass(PlistFileList, "PLIST");
            HookViewportChanged(SourceFileList, "SOURCE");
            HookViewportChanged(PlistFileList, "PLIST");

            // D3: save on unload (close).
            Unloaded += (s, e) => _layoutStore?.Save();
        }

        // ----------------------- column chooser (right-click header -> show/hide) -----------------------

        // FIX A (R32): resolve the ColumnSeparatorBrush at Loaded, log its actual value,
        // and fall back to a foreground-derived brush at 35% alpha if it would render invisible.
        private void ForegroundTab_Loaded(object sender, RoutedEventArgs e)
        {
            try { EnsureColumnSeparatorBrush(); }
            catch (Exception ex) { Log($"[LAYOUT][WARN] separator resolve failed ({ex.Message}) - using fallback"); ApplySeparatorFallback(); LogSeparatorValue(); }

            // R34: gripper policies attach to header containers, which only exist after the
            // ListView has laid out (the constructor call above is therefore a no-op).
            // Defer to DispatcherPriority.Loaded so the GridViewColumnHeader containers are
            // realized before applying policies/logging; one retry if still null so hitW
            // reflects real thumb.ActualWidth afterwards.
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                new Action(() =>
                {
                    // D3: apply persisted widths/order/visibility (wins over defaults) BEFORE
                    // gripper policies so grippers reflect the realized column order.
                    ApplyPersistedLayout(SourceFileList, "SOURCE");
                    ApplyPersistedLayout(PlistFileList, "PLIST");
                    ApplyGripperPoliciesAndLog();
                    if (AnyHeaderUnrealized(SourceFileList) || AnyHeaderUnrealized(PlistFileList))
                    {
                        Dispatcher.CurrentDispatcher.BeginInvoke(
                            DispatcherPriority.Loaded,
                            new Action(() => ApplyGripperPoliciesAndLog()));
                    }
                }));
        }

        private void ApplyGripperPoliciesAndLog()
        {
            ColumnLayoutController.ApplyGripperPolicies(SourceFileList);
            ColumnLayoutController.ApplyGripperPolicies(PlistFileList);
            LogGripperMap();
        }

        private bool AnyHeaderUnrealized(ListView listView)
        {
            var gv = listView.View as GridView;
            if (gv == null) return false;
            return gv.Columns.Cast<GridViewColumn>()
                .Any(c => GetHeaderContainer(listView, c) == null);
        }

        // R34: one [GRIP] map line per column, emitted at Loaded:
        //   [GRIP] map col=<i> name= policy=<...> leftThumb=<Visible|Collapsed> rightThumb=<...> hitW=<n> bg=<null|brush> z=<n>
        private void LogGripperMap()
        {
            LogGripperMapFor(SourceFileList);
            LogGripperMapFor(PlistFileList);
        }

        private void LogGripperMapFor(ListView listView)
        {
            var gv = listView.View as GridView;
            if (gv == null) return;
            int i = 0;
            foreach (var col in gv.Columns.Cast<GridViewColumn>())
            {
                var header = GetHeaderContainer(listView, col);
                var policy = header == null ? ColumnLayoutController.GripperPolicy.None : ColumnLayoutController.GetGripperPolicy(header);
                Thumb left = null, right = null;
                if (header != null)
                {
                    left = FindDescendant<Thumb>(header).FirstOrDefault(t => t.Name == "LeftThumb");
                    right = FindDescendant<Thumb>(header).FirstOrDefault(t => t.Name == "RightThumb");
                }
                var thumb = left ?? right;
                Log($"[GRIP] map col={i} name={col.Header} policy={policy} " +
                    $"leftThumb={left?.Visibility} rightThumb={right?.Visibility} " +
                    $"hitW={(thumb == null ? 0 : thumb.ActualWidth)} bg={(thumb == null || thumb.Background == null ? "null" : thumb.Background)} z={(thumb == null ? -1 : Panel.GetZIndex(thumb))}");
                i++;
            }
        }

        private void EnsureColumnSeparatorBrush()
        {
            const string key = "ColumnSeparatorBrush";
            var resource = Application.Current.TryFindResource(key) as Brush;
            var solid = resource as SolidColorBrush;
            byte alpha = 0;
            string hex = "null";
            if (solid != null)
            {
                alpha = solid.Color.A;
                hex = $"#{solid.Color.A:X2}{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}";
            }

            if (solid == null || alpha == 0)
            {
                Log("[LAYOUT][WARN] separator invisible - using fallback");
                ApplySeparatorFallback();
                var fb = Application.Current.TryFindResource(key) as SolidColorBrush;
                if (fb != null) { alpha = fb.Color.A; hex = $"#{fb.Color.A:X2}{fb.Color.R:X2}{fb.Color.G:X2}{fb.Color.B:X2}"; }
            }

            Log($"[LAYOUT] separator={hex} alpha={alpha}");
        }

        private void ApplySeparatorFallback()
        {
            const string key = "ColumnSeparatorBrush";
            var fg = Application.Current.FindResource("TextPrimaryBrush") as SolidColorBrush;
            Color baseColor = fg != null ? fg.Color : Colors.White;
            byte fallbackAlpha = (byte)Math.Round(baseColor.A * 0.35);
            Application.Current.Resources[key] = new SolidColorBrush(Color.FromArgb(fallbackAlpha, baseColor.R, baseColor.G, baseColor.B));
        }

        private void LogSeparatorValue()
        {
            const string key = "ColumnSeparatorBrush";
            var fb = Application.Current.TryFindResource(key) as SolidColorBrush;
            if (fb == null) { Log("[LAYOUT] separator=null alpha=0"); return; }
            Log($"[LAYOUT] separator=#{fb.Color.A:X2}{fb.Color.R:X2}{fb.Color.G:X2}{fb.Color.B:X2} alpha={fb.Color.A}");
        }


        // -- startup diagnostic: report per-column CellTemplate/DisplayMemberBinding presence.
        //    Catches the GridView render regression where rows show item.ToString() instead of bound fields. --
        private void LogColumnTemplateDiagnostics()
        {
            void LogColumns(ListView list, string label)
            {
                var gv = list.View as GridView;
                if (gv == null)
                {
                    Log($"[UI] {label} columns: (View is not GridView)");
                    return;
                }
                var parts = new List<string>();
                foreach (GridViewColumn col in gv.Columns)
                {
                    string header = col.Header as string ?? "?";
                    bool hasBinding = col.CellTemplate != null || col.DisplayMemberBinding != null;
                    parts.Add($"{header}({(hasBinding ? "tpl" : "NONE")})");
                }
                Log($"[UI] {label} columns: {string.Join(" ", parts)}");
            }

            LogColumns(SourceFileList, "SOURCE");
            LogColumns(PlistFileList, "PLIST");
        }

        // D2: Set per-column gripper policy based on position in visible column list.
        // Exactly ONE gripper per column boundary: the right thumb of header N is the single
        // gripper for the boundary to its right (columns 0..n-2). The last column is
        // right-anchored at the frame edge and shows no thumb — its right edge is the frame,
        // so no boundary exists there and no gripper is needed. Thin single separators on
        // both SOURCE and PLIST (no "Both" double-thumb boundaries).


        // D3: Apply persisted widths/order/visibility to a list's GridView columns AFTER they are
        // realized. Stored values win over defaults. Hidden columns (Width=0, Visible=false) are
        // excluded by ApplyPersistedLayout on the next reload. Logs per-column application plus a
        // colActual snapshot; enforces reachability (HScroll + offset 0) when the stored sum
        // overflows the viewport. Marks the list as store-applied so DoLayoutPass won't reset widths.
        private void ApplyPersistedLayout(ListView listView, string listName)
        {
            var gv = listView.View as GridView;
            if (gv == null) return;

            var allCols = gv.Columns.Cast<GridViewColumn>().ToList();
            if (allCols.Count == 0) return;

            // Gather stored width/order/visibility per column (fall back to current/default).
            var entries = new List<(GridViewColumn Col, string Header, double Width, int Order, bool Visible)>();
            foreach (var col in allCols)
            {
                string header = col.Header as string ?? col.DisplayMemberBinding?.ToString() ?? "";
                double width = _layoutStore.GetWidth(listName, header) ?? col.Width;
                int order = _layoutStore.GetOrder(listName, header) ?? -1;
                bool colVisible = _layoutStore.GetVisible(listName, header) ?? true;
                entries.Add((col, header, width, order, colVisible));
            }

            // Visible columns only, ordered by stored order (unstored entries keep relative pos).
            var visibleCols = entries.Where(e => e.Visible).ToList();
            visibleCols.Sort((a, b) =>
            {
                int oa = a.Order >= 0 ? a.Order : int.MaxValue;
                int ob = b.Order >= 0 ? b.Order : int.MaxValue;
                return oa.CompareTo(ob);
            });

            // Rebuild GridView.Columns: visible columns in stored order.
            foreach (var c in allCols) gv.Columns.Remove(c);
            foreach (var e in visibleCols) gv.Columns.Add(e.Col);

            // Apply stored widths (win over defaults), floored at ColumnMinWidth.
            double sum = 0.0;
            foreach (var e in visibleCols)
            {
                double w = Math.Max(ColumnLayoutController.ColumnMinWidth, e.Width);
                if (Math.Abs(w - e.Col.Width) > 0.5)
                    e.Col.Width = w;
                sum += w;
                Log($"[LayoutStore] applied list={listName} col={e.Header} width={w:F0} order={e.Order} visible={e.Visible}");
            }

            // Reachability: if the stored sum overflows the viewport, show the horizontal
            // scrollbar and reset the offset to 0 so no column sits outside the frame.
            double viewport = ColumnLayoutController.ViewportInnerWidth(listView);
            bool overflows = ColumnLayoutController.OverflowReachable(viewport, visibleCols.Count * ColumnLayoutController.ColumnMinWidth, sum);
            var sv = FindDescendant<ScrollViewer>(listView).FirstOrDefault();
            ScrollViewer.SetHorizontalScrollBarVisibility(listView,
                overflows ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled);
            if (overflows && sv != null)
            {
                sv.ScrollToHorizontalOffset(0);
                Log($"[SCROLL] list={listName} initial horizontal offset reset to 0 (stored sum {sum:F0} > viewport {viewport:F0})");
            }

            _storeApplied[listName] = true;
            Log($"[LAYOUT] colActual={listName}: {string.Join(",", visibleCols.Select(e => $"{e.Header}={e.Width:F0}"))}");
        }

        // D2: Find the GridViewColumnHeader container for a given column (may be virtualized;
        // walk the header row of the GridView).
        private static GridViewColumnHeader GetHeaderContainer(ListView listView, GridViewColumn column)
        {
            if (listView == null || column == null) return null;
            var gv = listView.View as GridView;
            if (gv == null) return null;
            // Headers live in the column header row; walk visual children of the ListView.
            return FindDescendant<GridViewColumnHeader>(listView)
                .FirstOrDefault(h => h.Column == column);
        }

        private static IEnumerable<T> FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null) yield break;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var typed = child as T;
                if (typed != null) yield return typed;
                foreach (var desc in FindDescendant<T>(child))
                    yield return desc;
            }
        }

        // D2: Request a layout pass (coalesced by _layoutPass guard). Writes only lastColumn.Width.
        private void RequestLayoutPass(ListView listView, string listName)
        {
            // R34: never re-pin while the user is dragging a column; the fit runs once
            // on DragCompleted instead.
            if (_dragging) return;
            if (_layoutPass) return;

            // D5: suppress near-no-op passes (|viewport delta| < 2px) to kill the 1px
            // viewport oscillation spam. Log a suppressed pass at most once per burst;
            // a real pass clears the burst flag.
            double viewport = ColumnLayoutController.ViewportInnerWidth(listView);
            if (_lastViewport.TryGetValue(listName, out double lastViewport))
            {
                if (Math.Abs(viewport - lastViewport) < 2.0)
                {
                    if (!_suppressedLogged.Contains(listName))
                    {
                        _suppressedLogged.Add(listName);
                        Log($"[LAYOUT] suppressed pass list={listName} viewport={viewport:F0} (|delta|<2px)");
                    }
                    return;
                }
            }
            _suppressedLogged.Remove(listName);

            _layoutPass = true;
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(() => DoLayoutPass(listView, listName)));
        }

        // Track which ListViews have had their initial horizontal scroll set to 0.
        private static readonly HashSet<ListView> _initialScrollSet = new HashSet<ListView>();

        // D2: Execute layout pass — sets lastColumn.Width = clamp(viewport - sum(others), min, max).
        // D3: records all column widths after the pass for debounced persistence.
        private void DoLayoutPass(ListView listView, string listName = null)
        {
            try
            {
                var gv = listView.View as GridView;
                if (gv == null) return;

                var cols = gv.Columns.Cast<GridViewColumn>().Where(c => c.Width > 0).ToList();
                if (cols.Count < 2) return;

                var last = cols[cols.Count - 1];
                var others = cols.Take(cols.Count - 1).ToList();

                double viewport = ColumnLayoutController.ViewportInnerWidth(listView);
                double minSum = cols.Count * ColumnLayoutController.ColumnMinWidth;
                // Actual summed column widths (pre-pin) — the real extent vs viewport.
                double sum = cols.Sum(c => c.Width);
                // Overflow from BOTH the minimum widths and the actual widths vs viewport.
                bool overflows = ColumnLayoutController.OverflowReachable(viewport, minSum, sum);

                // D3: when a valid store exists, DoLayoutPass must NEVER reset column widths —
                // persisted widths win and this pass decides scrollbar visibility only.
                bool storeApplied = _storeApplied.TryGetValue(listName, out bool applied) && applied;

                // D2: pin the last column on EVERY layout pass (resize included) so its
                // right edge is locked to the ListView inner right edge and
                // sum(visible widths) == viewport exactly. Only the flexing last column is
                // rewritten; persisted widths of other columns are never reset here.
                string lastHeader = last.Header as string ?? last.DisplayMemberBinding?.ToString() ?? "?";
                double modelLast = _layoutStore.GetWidth(listName ?? "list", lastHeader) ?? last.Width;
                _lastModelWidth[listName ?? "list"] = modelLast;

                bool allowDownscaleOthers = !storeApplied; // signature compatibility only; no downscale is performed
                var pin = ColumnLayoutController.PinLastColumn(listView, last, others,
                    ColumnLayoutController.ColumnMinWidth, 400.0, allowDownscaleOthers);
                viewport = ColumnLayoutController.ViewportInnerWidth(listView);
                double sumPost = cols.Sum(c => c.Width); // post-pin sum varies (spare space fills / overflow keeps model); NOT constant viewport
                if (pin.Applied)
                Log($"[PIN] list={listName ?? "list"} last={lastHeader} visual-fill=+{pin.VisualFill:F0}px (model={pin.ModelWidth:F0})");
                    else
                        Log($"[PIN] list={listName ?? "list"} last={lastHeader} skipped reason=overflow (model={pin.ModelWidth:F0})");

                // When a valid store exists, column widths are left exactly as persisted
                // (never reset). Overflow keeps extent > viewport so the scrollbar appears
                // and every column stays reachable; non-overflow leaves stored widths intact.

                // R33: throttle fit logging to once per settle cycle per list.
                bool fitLogAllowed = listName == "PLIST" ? !_fitLoggedPlist : !_fitLoggedSource;
                if (fitLogAllowed)
                {
                    // Log MODEL widths (pre-visual-stretch), not the stretched last column.
                    string fitWidths = string.Join(",", cols.Select(c =>
                    {
                        string h = c.Header as string ?? c.DisplayMemberBinding?.ToString() ?? "?";
                        double w = ReferenceEquals(c, last) && _lastModelWidth.TryGetValue(listName ?? "list", out double mw) ? mw : c.Width;
                        return h + ":" + w.ToString("F0");
                    }));
                    Log("[LAYOUT] fit list=" + (listName ?? "list") + " viewport=" + viewport.ToString("F0") + " sum=" + sumPost.ToString("F0") + " widths=" + fitWidths);
                    if (listName == "PLIST") _fitLoggedPlist = true;
                    else if (listName == "SOURCE") _fitLoggedSource = true;
                }

                // If even the minimum widths overflow the viewport, allow horizontal scrolling
                // so nothing is unreachable — NEVER leave it Disabled while content overflows.
                bool scrollbarVisible = overflows;

                var templateSv = FindDescendant<ScrollViewer>(listView).FirstOrDefault();
                double tvp = templateSv != null ? templateSv.ViewportWidth : 0.0;
                double tev = templateSv != null ? templateSv.ExtentWidth : 0.0;
                double tsc = templateSv != null ? templateSv.ExtentWidth - templateSv.ViewportWidth : 0.0;
                string computed = templateSv != null
                    ? templateSv.HorizontalScrollBarVisibility.ToString()
                    : "Unknown";

                Log("[SCROLL] list=" + (listName ?? "list") + " viewport=" + tvp.ToString("F0") + " extent=" + tev.ToString("F0") + " scrollable=" + tsc.ToString("F0") + " computed=" + computed + " colActual=" + string.Join(",", cols.Select(c => { string h = c.Header as string ?? c.DisplayMemberBinding?.ToString() ?? "?"; double w = ReferenceEquals(c, last) && _lastModelWidth.TryGetValue(listName ?? "list", out double mw) ? mw : c.Width; return h + ":" + w.ToString("F0"); })));

                // Visible (not Auto) so the bar paints even with zero rows — Auto never
                // paints when ExtentWidth <= ViewportWidth on an empty list.
                ScrollViewer.SetHorizontalScrollBarVisibility(listView,
                    scrollbarVisible ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled);

                // R35: initial horizontal scroll offset must be 0 (leftmost), not pre-scrolled
                // to the right. Set once per ListView after the first layout pass.
                if (templateSv != null && !_initialScrollSet.Contains(listView))
                {
                    _initialScrollSet.Add(listView);
                    templateSv.ScrollToHorizontalOffset(0);
                    Log("[SCROLL] list=" + (listName ?? "list") + " initial horizontal offset reset to 0");
                }

                if (scrollbarVisible)
                {
                    Log("[LAYOUT] fit list=" + (listName ?? "list") + " min-sum=" + minSum.ToString("F0") + " sum=" + sumPost.ToString("F0") + " > viewport=" + viewport.ToString("F0") + " -> HScroll=Visible (overflow reachable even when empty)");
                }
            }
            finally
            {
                _layoutPass = false;
                // Record the viewport at which this pass ran so near-no-op re-requests
                // (1px oscillation) are suppressed until a real resize moves the viewport.
                _lastViewport[listName ?? "list"] = ColumnLayoutController.ViewportInnerWidth(listView);
            }
        }

        // R33: Shift+MouseWheel scrolls horizontally; plain wheel stays vertical.
        private void ListView_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            try
            {
                if (Keyboard.Modifiers != ModifierKeys.Shift) return;
                var listView = sender as ListView;
                if (listView == null) return;
                var sv = FindDescendant<ScrollViewer>(listView).FirstOrDefault();
                if (sv == null) return;

                e.Handled = true;
                double delta = -e.Delta; // positive = wheel away from user => content moves left / scroll right
                sv.ScrollToHorizontalOffset(sv.HorizontalOffset + delta);
            }
            catch (Exception ex)
            {
                Log($"[LAYOUT][WARN] ListView_PreviewMouseWheel failed ({ex.Message})");
            }
        }

        // D3: Record the full layout state of one list — called ONLY from
        // user-initiated changes (gripper drag completed, column reorder, visibility
        // toggle). The automatic layout pass (DoLayoutPass) deliberately does NOT
        // Record — see comment there.
        private void RecordLayout(string listName, string reason)
        {
            if (_layoutStore == null) return;
            var listView = listName == "PLIST" ? PlistFileList : SourceFileList;
            var gv = listView.View as GridView;
            if (gv == null) return;

            int i = 0;
            foreach (var col in gv.Columns.Cast<GridViewColumn>())
            {
                string header = col.Header as string ?? col.DisplayMemberBinding?.ToString() ?? "";
                _layoutStore.Record(listName, header, col.Width, i, col.Width > 0, reason);
                i++;
            }
        }

        // D2: Hook ScrollViewer.ScrollChanged to detect viewport-width changes (scrollbar appear/disappear).
        // R33: settle debounce — after a viewport change, wait for quiet before re-pinning.
        // This kills the viewport feedback loop (362 -> 361 -> 358 -> 357 on successive passes).
        private void HookViewportChanged(ListView listView, string listName)
        {
            if (listView == null) return;
            var sv = FindDescendant<ScrollViewer>(listView).FirstOrDefault();
            if (sv == null) return;
            double lastViewport = double.NaN;
            var settleTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            settleTimer.Tick += (s, e) =>
            {
                settleTimer.Stop();
                // R33: reset fit-log throttle at start of each settle cycle so the next
                // DoLayoutPass can log fit numbers once per settle.
                if (listName == "PLIST") _fitLoggedPlist = false;
                else if (listName == "SOURCE") _fitLoggedSource = false;
                double vw = sv.ViewportWidth;
                if (double.IsNaN(lastViewport) || Math.Abs(vw - lastViewport) > 0.5)
                {
                    lastViewport = vw;
                    RequestLayoutPass(listView, listName);
                }
            };
            sv.ScrollChanged += (s, e) =>
            {
                double vw = sv.ViewportWidth;
                if (double.IsNaN(lastViewport) || Math.Abs(vw - lastViewport) > 0.5)
                {
                    lastViewport = vw;
                    settleTimer.Stop();
                    settleTimer.Start();
                }
            };
        }

        private void ColumnHeader_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            if (sender is not GridViewColumnHeader header) return;
            if (header.Column is not GridViewColumn column) return;

            ListView owner = null;
            if (PlistFileList.View is GridView plistGv && plistGv.Columns.Contains(column))
                owner = PlistFileList;
            else if (SourceFileList.View is GridView sourceGv && sourceGv.Columns.Contains(column))
                owner = SourceFileList;

            if (owner == null) return;

            string listName = owner == PlistFileList ? "PLIST" : "SOURCE";
            var gv = owner.View as GridView;
            if (gv == null) return;

            var menu = new ContextMenu();

            foreach (var col in gv.Columns.Cast<GridViewColumn>())
            {
                string colHeader = col.Header as string ?? col.Header?.ToString() ?? "?";
                bool isVisible = col.Width > 0.0;

                var item = new MenuItem
                {
                    Header = colHeader,
                    IsCheckable = true,
                    IsChecked = isVisible
                };

                GridViewColumn targetCol = col;
                string targetColHeader = colHeader;
                item.Click += (s, args) =>
                {
                    bool newVisible = !isVisible;
                    ApplyColumnVisibility(owner, targetCol, listName, targetColHeader, visible: newVisible);
                };

                menu.Items.Add(item);
            }

            header.ContextMenu = menu;
        }

        // D3: show/hide a column from the header context menu. Hide sets Width=0 and records
        // Visible=false in the LayoutStore; Show restores the last known stored width.
        // Only user-initiated changes are persisted here; the automatic layout pass never
        // saves. Any column on either list can be hidden or shown.
        private void ApplyColumnVisibility(ListView owner, GridViewColumn column, string listName,
            string colName, bool visible)
        {
            if (_layoutStore == null) return;

            double oldWidth = column.Width;
            double stored = _layoutStore.GetWidth(listName, colName) ?? ColumnLayoutController.ColumnMinWidth;
            if (stored < ColumnLayoutController.ColumnMinWidth) stored = ColumnLayoutController.ColumnMinWidth;
            // Hide: zero the UI width but keep the pre-hide width in the store so Show can
            // restore it. Show: restore the stored width (floored at ColumnMinWidth).
            double newWidth = visible ? stored : 0.0;
            if (Math.Abs(newWidth - column.Width) > 0.5)
                column.Width = newWidth;

            var gv = owner.View as GridView;
            int order = gv != null ? gv.Columns.Cast<GridViewColumn>().ToList().IndexOf(column) : 0;

            _layoutStore.Record(listName, colName, oldWidth, order, visible, visible ? "show" : "hide");
            _layoutStore.Save(visible ? "show" : "hide");

            Log($"[MENU] list={listName} col={colName} action={(visible ? "show" : "hide")} width={newWidth:F0}");

            // Re-apply gripper policies (last column may change) and re-pin so the last
            // column stays locked to the right edge after show/hide.
            ColumnLayoutController.ApplyGripperPolicies(owner);
            RequestLayoutPass(owner, listName);
        }

        // ----------------------- screen state (Screen 1 <-> Screen 2) + button lock table -------------------------
        private void UpdateScreen()
        {
            bool b = _builderMode;
            BuilderHeaderButtons.Visibility = b ? Visibility.Visible : Visibility.Collapsed;
            EmptyStateCard.Visibility       = b ? Visibility.Collapsed : Visibility.Visible;
            BuilderCardContent.Visibility   = b ? Visibility.Visible : Visibility.Collapsed;
            EmptyStartBtn.Visibility        = b ? Visibility.Collapsed : Visibility.Visible;
            BuilderFooterButtons.Visibility = b ? Visibility.Visible : Visibility.Collapsed;

            if (_isRunning) return;
            EmptyStartBtn.IsEnabled  = _plist.Count > 0;
            RefreshButtonStates();
        }

        /// <summary>
        /// Button lock table per Flow v2 spec (applied when not running).
        /// All five action-bar buttons are enabled ONLY from ButtonStateMatrix.Compute;
        /// the running flag forces all five to false during a run.
        /// Logs [BTN] only when the 5-tuple actually changes.
        /// </summary>
        private void RefreshButtonStates()
        {
            bool dirty  = _state == SessionState.Dirty;
            bool saved  = _state == SessionState.SavedClean;

            var m = ButtonStateMatrix.Compute(
                SourceFileList.SelectedItems.Count,
                PlistFileList.SelectedItems.Count,
                _plist.Count,
                dirty,
                saved,
                _isRunning);

            bool changed = !_btnLogged ||
                _btnAdd != m.Add || _btnRemove != m.Remove || _btnSave != m.Save ||
                _btnRabbit != m.Rabbit || _btnSnail != m.Snail;

            AddBtn.IsEnabled       = m.Add;
            RemoveBtn.IsEnabled    = m.Remove;
            SaveBtn.IsEnabled      = m.Save;
            RabbitRunBtn.IsEnabled = m.Rabbit;
            SnailTurboBtn.IsEnabled = m.Snail;

            if (!_isRunning) ExportPlistBtn.IsEnabled = _plist.Count > 0;

            if (changed)
            {
                _btnAdd  = m.Add;  _btnRemove = m.Remove; _btnSave  = m.Save;
                _btnRabbit = m.Rabbit; _btnSnail = m.Snail;
                _btnLogged = true;
                Log("[BTN] ADD="  + (_btnAdd  ? "t" : "f") +
                    " REMOVE=" + (_btnRemove ? "t" : "f") +
                    " SAVE="   + (_btnSave   ? "t" : "f") +
                    " RABBIT=" + (_btnRabbit ? "t" : "f") +
                    " SNAIL=" + (_btnSnail  ? "t" : "f"));
            }
        }

        private void EnterBuilder()
        {
            if (_builderMode) return;
            _builderMode = true;
            UpdateScreen();
        }

        private void SetRunState(bool running)
        {
            _isRunning = running;
            if (running)
            {
                EmptyStartBtn.IsEnabled  = false;
                CreatePlistBtn.IsEnabled = false;
                ExportPlistBtn.IsEnabled = false;
                ImportPlistBtn.IsEnabled = false;
                // Add/Remove/Save/Rabbit/Snail are refreshed below via the running flag.
            }
            else
            {
                EmptyStartBtn.IsEnabled  = _plist.Count > 0;
                CreatePlistBtn.IsEnabled = true;
                ExportPlistBtn.IsEnabled = _plist.Count > 0;
                ImportPlistBtn.IsEnabled = true;
            }
            RefreshButtonStates();
        }
        // ---------------------- SOURCE tree (This PC -> drives -> folders, lazy) ----------------------
        private void InitSourceTree()
        {
            var root = new TreeViewItem { Header = "This PC" };
            root.IsExpanded = true;
            foreach (var drive in GetReadyDrives())
                root.Items.Add(CreateFolderNode(drive));
            SourceTree.Items.Add(root);
        }

        private static string[] GetReadyDrives()
        {
            try
            {
                return DriveInfo.GetDrives()
                    .Where(d => d.IsReady)
                    .Select(d => d.RootDirectory.FullName)
                    .ToArray();
            }
            catch { return new string[0]; }
        }

        private TreeViewItem CreateFolderNode(string path)
        {
            var node = new TreeViewItem { Header = FolderDisplayName(path), Tag = path };
            node.Items.Add(new TreeViewItem { Header = string.Empty, Tag = PlaceholderTag });
            node.Expanded += FolderNode_Expanded;
            return node;
        }

        private void FolderNode_Expanded(object sender, RoutedEventArgs e)
        {
            if (!(sender is TreeViewItem node)) return;
            if (!(node.Tag is string path) || path == PlaceholderTag) return;
            if (node.Items.Count != 1) return;
            if (!(node.Items[0] is TreeViewItem first) || !PlaceholderTag.Equals(first.Tag)) return;

            node.Items.Clear();
            try
            {
                foreach (var dir in Directory.GetDirectories(path)
                             .OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                    node.Items.Add(CreateFolderNode(dir));
            }
            catch (Exception ex)
            {
                node.Items.Add(new TreeViewItem { Header = "(access denied)", IsEnabled = false });
                Log($"[SOURCE] skip {path}: {ex.Message}");
            }
        }

        private static string FolderDisplayName(string path)
        {
            try
            {
                var root = Path.GetPathRoot(path);
                if (root != null && string.Equals(path.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    // path is a drive root -> show volume label, e.g. "OS (C:)"
                    var di = new DriveInfo(path);
                    var label = string.IsNullOrWhiteSpace(di.VolumeLabel) ? "Local Disk" : di.VolumeLabel;
                    return $"{label} ({di.Name.TrimEnd('\\')})";
                }
            }
            catch { }
            // plain folder -> show folder name (DriveInfo on a subfolder would wrongly return the DRIVE label)
            var name = Path.GetFileName(path.TrimEnd('\\'));
            return string.IsNullOrEmpty(name) ? path : name;
        }

        // Ensures the SOURCE tree's horizontal ScrollBar renders at the same thickness as
        // the vertical ScrollBar (12px). The shared CustomScrollBar template (Styles.xaml)
        // forces Width=12 / MinWidth=12 on vertical bars but does not force Height=12 on the
        // horizontal bar (its HorizontalLayout has no Height setter), so the horizontal bar
        // renders thinner than the vertical one. A local implicit ScrollBar override in
        // ForegroundTab.Resources may not reach the TreeView's internal ScrollBars, so we pin
        // Height directly on the live ScrollBar object. The vertical scrollbar is untouched.
        private void PinSourceTreeHorizontalScrollbarThickness()
        {
            try
            {
                if (SourceTree == null) return;
                foreach (var sb in FindVisualDescendants<ScrollBar>(SourceTree)
                                         .Where(sb => sb.Orientation == Orientation.Horizontal))
                {
                    sb.Height = 12;
                    sb.MinHeight = 12;
                }
            }
            catch
            {
                // Best-effort visual tweak; never block the tab over a scrollbar thickness.
            }
        }

        private static IEnumerable<T> FindVisualDescendants<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null) yield break;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var typed = child as T;
                if (typed != null) yield return typed;
                foreach (var desc in FindVisualDescendants<T>(child)) yield return desc;
            }
        }

        private void SourceTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (!(e.NewValue is TreeViewItem node)) return;
            if (!(node.Tag is string path) || path == PlaceholderTag) return;
            LoadSourceFolder(path);
        }

        private void LoadSourceFolder(string path)
        {
            _currentFolder = path;
            BreadcrumbText.Text = BuildBreadcrumb(path);
            _sourceFiles.Clear();
            try
            {
                foreach (var f in new DirectoryInfo(path).GetFiles()
                             .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                    _sourceFiles.Add(CreateRowVm(f.FullName));
                LogSafetySummary(_sourceFiles, "SOURCE");
                Log($"[SOURCE] {path} ({_sourceFiles.Count} files)");
            }
            catch (Exception ex)
            {
                Log($"[SOURCE] cannot list {path}: {ex.Message}");
            }
        }

        private static string BuildBreadcrumb(string path)
        {
            try
            {
                var full = Path.GetFullPath(path);
                var root = Path.GetPathRoot(full);
                var parts = new List<string> { "This PC", FolderDisplayName(root) };
                var rel = full.Substring(root.Length).Trim('\\');
                if (rel.Length > 0) parts.AddRange(rel.Split('\\'));
                return string.Join(" > ", parts);
            }
            catch { return "This PC"; }
        }
        // ---------------------- plist: import / create / add / remove / save / export ----------------------
        private void ImportPlist_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Import PLIST",
                Filter = "Profiles (*.1mt;*.json;*.txt;*.md)|*.1mt;*.json;*.txt;*.md"
            };
            if (dlg.ShowDialog() != true) return;
            LoadPlistFromFile(dlg.FileName);
        }

        private void LoadPlistFromFile(string file)
        {
            try
            {
                var result = PlistManager.LoadFromFile(file);
                if (!result.Success)
                {
                    Log("ERROR: " + string.Join(" | ", result.Errors));
                    return;
                }

                var doc = result.Document;
                string anchorRoot = ComposeAnchorRoot(doc);

                _plist.Clear();
                if (doc.MainAuto != null)
                {
                    foreach (var entry in doc.MainAuto)
                        _plist.Add(EntryToVm(entry, anchorRoot));
                }

                _sourcePath = file;
                _rootFolderName = doc.RootFolderName;
                _originalDrive = doc.OriginalDrive;
                _anchorRoot = anchorRoot;
                _state = SessionState.SavedClean;

                EnterBuilder();
                UpdateScreen();
                RefreshButtonStates();

                HintCardText.Text = _plist.Count > 0
                    ? string.Format("\"มีรายการในคิว {0} รายการ แล้วกด RABBIT_RUN หรือ SNAIL_TURBO เพื่อเริ่มประมวลผล\"", _plist.Count)
                    : "\"ยังไม่มีคิว โปรด import_plist หรือคลิก ADD เพื่อเพิ่มไฟล์จาก SOURCE ก่อน\"";
                Log(string.Format("Loaded: {0} ({1} items)", file, _plist.Count));
            }
            catch (Exception ex)
            {
                Log("ERROR reading file: " + ex.Message);
            }
        }

        private void CreatePlist_Click(object sender, RoutedEventArgs e)
        {
            if (_state == SessionState.Dirty)
            {
                var result = MessageBox.Show(
                    "คุณต้องการสร้าง PLIST หรือไม่? การสร้างจะรวมรายการจากลิสต์ SOURCE ทั้งหมดเข้าไปในไฟล์ PLIST",
                    "สร้าง PLIST (create_plist)",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No);
                if (result != MessageBoxResult.Yes) return;
            }

            _plist.Clear();
            _sourcePath = null;
            _rootFolderName = null;
            _originalDrive = null;
            _anchorRoot = null;
            _state = SessionState.NewUnsaved;
            EnterBuilder();
            RefreshButtonStates();
            Log("[UI] create_plist -> builder (no dialog)");
        }

        // T4: silent-switch DB lookup via SwitchResolver (P3: SilentSwitchDB > LocalLearned Verified > LocalLearned Candidate).
        // Exact filename match only (P1), case-insensitive, after trimming. No fuzzy matching.

        // T4: resolve switch + family for a file name at ADD time. Returns match source, switch value, family.
        // DB lookup (SilentSwitchDB > LocalLearned) runs FIRST and is unchanged.
        // Only when the DB yields no switch and a full path is available does the
        // runtime binary-signature fallback (PureBinaryFamilyDetector + SwitchRules) run.
        private void ResolveSwitch(string fileName, string fullPath, SafetyBucket bucket, out string matchSource, out string switchValue, out string family)
        {
            matchSource = "none";
            switchValue = string.Empty;
            family = string.Empty;

            // ---- Tier gate (TOP, before DB lookup and fallback) ----
            // All three switch-resolution paths (DB match / import / runtime fallback)
            // are gated by the real safety bucket. Fail-closed: an unmapped or blocked
            // tier yields no switch, never bypassed.
            string tier = BucketToTierKey(bucket);
            if (SwitchPolicy.IsBlockedByTier(bucket, _switchRules))
            {
                matchSource = "none";
                switchValue = string.Empty;
                family = string.Empty;
                Log("[SWITCH] file=" + fileName + " match=none switch=- family=- reason=risk-blocked tier=" + (tier ?? string.Empty));
                return;
            }

            if (_switchDb == null) return;

            var result = SwitchResolver.Lookup(fileName, _switchDb);
            matchSource = result.MatchSource;
            switchValue = result.Switch ?? string.Empty;
            family = result.Family ?? string.Empty;

            // Fallback: resolve silent switch when DB has no match.
            // Fail closed: no key, null value, or unmapped name => no switch.
            // Order: container magic+extension (non-PE) first, then PE binary signature.
            if ((matchSource == "none" || string.IsNullOrEmpty(switchValue))
                && !string.IsNullOrEmpty(fullPath) && _switchRules != null)
            {
                // 2a. Container family from header magic + extension (MSI/MSP/MSU/MSIX/APPX).
                //     Non-PE containers are rejected by PureBinaryFamilyDetector at the MZ gate,
                //     so they are detected here before the PE path runs. Magic AND extension must agree.
                string ruleSwitch = null;
                string containerKey = ContainerFamilyDetector.Detect(fullPath);
                if (containerKey != null)
                {
                    _switchRules.FamilySwitches.TryGetValue(containerKey, out ruleSwitch);
                    if (string.IsNullOrEmpty(ruleSwitch))
                    {
                        // Future-proof: a null-valued container key yields no switch.
                        matchSource = "none";
                        switchValue = string.Empty;
                        family = string.Empty;
                        Log("[SWITCH] file=" + fileName + " match=none switch=- family=- reason=container-null-switch key=" + containerKey);
                        return;
                    }
                    matchSource = "container";
                    switchValue = ruleSwitch;
                    family = containerKey;
                    Log("[SWITCH] file=" + fileName + " match=container switch=" + ruleSwitch + " family=" + containerKey);
                    return;
                }

                // 2. Detect family from binary signature (PE header + overlay, ~130 KB max).
                var detectResult = PureBinaryFamilyDetector.Detect(fullPath);
                string detectedFamily = detectResult.Family;
                if (detectedFamily == null)
                {
                    matchSource = "none";
                    switchValue = string.Empty;
                    family = string.Empty;
                    Log("[SWITCH] file=" + fileName + " match=none switch=- family=- reason=no-signature");
                    return;
                }

                // 3. Map detector family -> SwitchRules.json key (3B), then read switch.
                //    FORBIDDEN (3C): never read InstallerFamilyDetector.FamilyTable /
                //    CandidateArgs / FamilyCandidateArgs. Switch comes from SwitchRules only.
                string ruleKey = MapDetectorFamilyToRuleKey(detectedFamily);
                if (!string.IsNullOrEmpty(ruleKey) && _switchRules.FamilySwitches != null)
                    _switchRules.FamilySwitches.TryGetValue(ruleKey, out ruleSwitch);

                // InstallShield: JSON value is null -> use InstallShieldPolicy helper.
                // At ADD time no subtype evidence is available, so UnknownSwitch (null) applies => no switch.
                if (!string.IsNullOrEmpty(ruleKey)
                    && string.Equals(ruleKey, "installshield", StringComparison.OrdinalIgnoreCase))
                {
                    ruleSwitch = _switchRules.InstallShieldPolicy != null
                        ? _switchRules.InstallShieldPolicy.UnknownSwitch
                        : null;
                }

                if (!string.IsNullOrEmpty(ruleSwitch))
                {
                    matchSource = "runtime";
                    switchValue = ruleSwitch;
                    family = ruleKey;
                    Log("[SWITCH] file=" + fileName + " match=runtime switch=" + ruleSwitch + " family=" + ruleKey);
                }
                else
                {
                    matchSource = "none";
                    switchValue = string.Empty;
                    family = string.Empty;
                    Log("[SWITCH] file=" + fileName + " match=none switch=- family=- reason=no-rule-switch detected=" + detectedFamily);
                }
            }
        }

        /// <summary>
        /// Maps a SafetyBucket to the tier key used by SwitchRules.TierRules.
        /// Returns null when the bucket has no tier rule (not blocked by tier).
        /// </summary>
        private static string BucketToTierKey(SafetyBucket bucket)
        {
            return SwitchPolicy.BucketToTierKey(bucket);
        }

        /// <summary>
        /// Maps a PureBinaryFamilyDetector family name to the SwitchRules.json family key.
        /// Detector names do not all match JSON keys (ordinal, case-insensitive on detector name).
        /// Returns null for unmapped/unknown families (fail closed).
        /// </summary>
        private static string MapDetectorFamilyToRuleKey(string detectorFamily)
        {
            return SwitchPolicy.MapDetectorFamilyToRuleKey(detectorFamily);
        }

        private static bool IsTurboCompatibleFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            string lower = fileName.ToLowerInvariant();
            return !(lower.EndsWith(".msi") || lower.EndsWith(".msp"));
        }

        private static string ComposeAnchorRoot(PlistDocument doc)
        {
            string root = string.Empty;
            if (!string.IsNullOrEmpty(doc.OriginalDrive))
            {
                string d = doc.OriginalDrive.TrimEnd('\\', '/');
                root = (d.Length >= 2 && d[1] == ':') ? d + "\\" : d;
            }
            if (!string.IsNullOrEmpty(doc.RootFolderName))
                root = RootAnchorResolver.ComposePath(root, doc.RootFolderName);
            return root;
        }

        private FgFileVm EntryToVm(PlistEntry entry, string anchorRoot)
        {
            string relative = entry.RelativePath ?? string.Empty;
            string fullPath;
            if (Path.IsPathRooted(relative))
                fullPath = relative;
            else if (!string.IsNullOrEmpty(anchorRoot))
                fullPath = RootAnchorResolver.ComposePath(anchorRoot, relative);
            else
                fullPath = relative;

            string lookupName = !string.IsNullOrEmpty(entry.RelativePath)
                ? Path.GetFileName(entry.RelativePath)
                : entry.AppName;
            if (string.IsNullOrEmpty(lookupName)) lookupName = entry.AppName ?? string.Empty;

            // Classify FIRST via CreateRowVm (calls SafetyRules.ClassifyForUi) so ResolveSwitch
            // sees the REAL classified bucket instead of SafetyBucket.Unknown (PATH A closure).
            var vm = CreateRowVm(fullPath);
            vm.FullPath = fullPath;
            vm.RelativePath = relative;
            vm.Name = !string.IsNullOrEmpty(entry.AppName) ? entry.AppName : Path.GetFileName(relative);
            vm.Args = string.Empty;

            // Resolve switch with the REAL classified bucket so the tier gate applies to all
            // paths (DB match / import / runtime fallback).
            string matchSource, dbSwitch, family;
            ResolveSwitch(lookupName, fullPath, vm.SafetyBucket, out matchSource, out dbSwitch, out family);
            string status = (matchSource == "none") ? "unknown" : "known";

            // Gate the plist's own switch: an imported .1mt switch is never trusted over
            // the tier gate.
            bool blocked = SwitchPolicy.IsBlockedByTier(vm.SafetyBucket, _switchRules);
            vm.Switch = blocked ? string.Empty : (!string.IsNullOrEmpty(entry.Switch) ? entry.Switch : dbSwitch);
            vm.Status = blocked ? "unknown" : status;

            vm.TurboCompatible = IsTurboCompatibleFile(relative);
            return vm;
        }

        private void ScanFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select folder to scan for installers\nChoose a folder containing .exe / .msi / .msp installer files"
            };
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

            string folderPath = dlg.SelectedPath;
            if (string.IsNullOrWhiteSpace(folderPath)) return;

            // Load silent-switch databases (missing/invalid JSON -> empty DB, no exception).
            // Authoritative location is the app's Data folder (deployed to Portable\Data\ by the
            // csproj PostBuildCopyPortable target and read by SwitchResolver.Load). The L2
            // KnowledgeBase\ location is not deployed; LocalLearned.json there was a duplicate
            // of Data\LocalLearned.json (L1 authoritative). All three DBs now load from Data\.
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            string builtinDbPath = Path.Combine(dataDir, "SilentSwitchDB.json");
            string localDbPath = Path.Combine(dataDir, "LocalLearned.json");
            string chocoDbPath = Path.Combine(dataDir, "ChocolateySwitchDB.json");

            var builtinDB = SwitchResolver.LoadSilentSwitchDB(builtinDbPath);
            var localLearnedDB = SwitchResolver.LoadLocalLearnedDB(localDbPath);
            var chocoDB = ChocolateyHarvester.LoadDB(chocoDbPath);

            int builtinCount = (builtinDB == null || builtinDB.Entries == null) ? 0 : builtinDB.Entries.Count;
            int localCount = (localLearnedDB == null || localLearnedDB.Entries == null) ? 0 : localLearnedDB.Entries.Count;
            int chocoCount = (chocoDB == null || chocoDB.Entries == null) ? 0 : chocoDB.Entries.Count;

            Log(string.Format("[DISCOVERY] Data loaded: builtin={0} chocolatey={1} learned={2}", builtinCount, chocoCount, localCount));

            if (!File.Exists(builtinDbPath)) Log(string.Format("[DISCOVERY][WARN] Data missing: {0}", builtinDbPath));
            if (!File.Exists(localDbPath)) Log(string.Format("[DISCOVERY][WARN] Data missing: {0}", localDbPath));
            if (!File.Exists(chocoDbPath)) Log(string.Format("[DISCOVERY][WARN] Data missing: {0}", chocoDbPath));

            // Scan folder (read-only: enumerate + classify, no install execution).
            // LocalLearned.json carries CandidateSwitch, not SilentSwitchDB switches (original LoadDB deserialization
            // yielded none), so pass an empty SilentSwitchDB for identical scan results.
            var localSwitchDB = new SilentSwitchDB();
            var result = InstallerDiscovery.ScanFolder(folderPath, builtinDB, localSwitchDB, chocoDB);
            if (!result.Success)
            {
                Log("[DISCOVERY] scan failed: " + string.Join(" | ", result.Errors));
                return;
            }

            // Populate SourceFileList with discovered installers
            _sourceFiles.Clear();
            int known = 0, unknown = 0, noSwitch = 0;
            foreach (var inv in result.Installers)
            {
                var vm = CreateRowVm(inv.FullPath, inv);
                vm.Size = "-";
                vm.Type = inv.Status.ToUpperInvariant() + " File";
                vm.DateModified = inv.Source;
                _sourceFiles.Add(vm);

                if (inv.Status == "known") known++;
                else if (inv.Status == "unknown") unknown++;
                else if (inv.Status == "no-switch") noSwitch++;
            }

            LogSafetySummary(_sourceFiles, "SOURCE");

            _currentFolder = folderPath;
            BreadcrumbText.Text = folderPath;
            Log(string.Format("[DISCOVERY] {0} -> {1} installers (known={2}, unknown={3}, no-switch={4})",
                folderPath, result.Summary.TotalFiles, known, unknown, noSwitch));

            int famInno = 0, famNsis = 0, famMsi = 0, famInstallShield = 0, famOther = 0, famUnknown = 0;
            foreach (var inv in result.Installers)
            {
                string f = inv.InstallerFamily ?? string.Empty;
                if (string.Equals(f, "inno", StringComparison.OrdinalIgnoreCase)) famInno++;
                else if (string.Equals(f, "nsis", StringComparison.OrdinalIgnoreCase)) famNsis++;
                else if (string.Equals(f, "msi", StringComparison.OrdinalIgnoreCase)) famMsi++;
                else if (string.Equals(f, "installshield", StringComparison.OrdinalIgnoreCase)) famInstallShield++;
                else if (string.Equals(f, "unknown", StringComparison.OrdinalIgnoreCase)) famUnknown++;
                else famOther++;
            }
            Log(string.Format("[DISCOVERY] family candidates: inno={0} nsis={1} msi={2} installshield={3} other={4} unknown={5}",
                famInno, famNsis, famMsi, famInstallShield, famOther, famUnknown));
            RefreshButtonStates();
        }

        // ----------------------------------------------------------------------------------
        // Safety badge (SOURCE list, DISPLAY ONLY - never affects gating / queue / execution)
        // -----------------------------------------------------------------------------------
        // ----------------------------------------------------------------------------------------
        // CreateRowVm - single funnel for every SOURCE/PLIST row.
        // Detects family, classifies safety, maps bucket -> badge, and sets ALL bound
        // values BEFORE the VM is inserted into any collection. No row path may bypass.
        // -----------------------------------------------------------------------------------------
        private FgFileVm CreateRowVm(string fullPath, DiscoveredInstaller inv = null)
        {
            OsArchContext os;
            if (OSCapabilityService.IsInitialized)
            {
                var cur = OSCapabilityService.Current;
                os = new OsArchContext
                {
                    TargetArch = Environment.Is64BitOperatingSystem ? "x64" : "x86",
                    IsWin11OrNewer = cur.IsWin11OrNewer,
                    OsVersion = cur.OsVersion
                };
            }
            else
            {
                os = OsArchContext.Current; // environment fallback
            }

            SafetyBucket bucket;
            string label, color, ruleId;
            try
            {
                // SINGLE decision path: every row flows through SafetyRules.ClassifyForUi.
                // No short-circuit before the classifier — R1 (double-extension) is
                // enforced before W1 (not-whitelist), so "mrt.exe._p" = Suspicious.
                var classification = SafetyRules.ClassifyForUi(fullPath);
                bucket = classification.Bucket;
                ruleId = classification.RuleId;
                MapSafetyBucket(bucket, out label, out color);
            }
            catch (Exception ex)
            {
                Log("[SAFETY] classify failed for " + fullPath + ": " + ex.Message);
                bucket = SafetyBucket.Unknown;
                ruleId = "G2-classify-exception";
                label = "? Unknown";
                color = "#FF9E9E9E";
            }

            // ALL bound values set BEFORE the VM enters any collection.
            var vm = FgFileVm.FromPath(fullPath);
            vm.FullPath = fullPath;
            vm.SafetyLabel = label;
            vm.SafetyColor = color;
            vm.SafetyBucket = bucket;

            // Per-item diagnostic log for EVERY row (truth: no row is silent).
            string ext = System.IO.Path.GetExtension(fullPath)?.ToLowerInvariant() ?? "";
            Log("[SAFETY] file=" + Path.GetFileName(fullPath) + " ext=" + ext + " class=" + bucket + " reason=" + ruleId);

            return vm;
        }

        private void LogSafetySummary(IEnumerable<FgFileVm> rows, string list)
        {
            int app = 0, danger = 0, riskTool = 0, suspicious = 0, noMarker = 0, unknown = 0, other = 0;
            foreach (var r in rows)
            {
                switch (r.SafetyLabel)
                {
                    case "✓ App": app++; break;
                    case "⛔ Danger": danger++; break;
                    case "⚠ RiskTool": riskTool++; break;
                    case "⛔ Suspicious": suspicious++; break;
                    case "? Unknown": unknown++; break;
                    case "? NoMarker": noMarker++; break;
                    default: other++; break;
                }
            }
            Log($"[SAFETY] list={list} buckets=App:{app} Danger:{danger} RiskTool:{riskTool} Unknown:{unknown} Suspicious:{suspicious} NoMarker:{noMarker} Other:{other}");
        }


        private static void MapSafetyBucket(SafetyBucket bucket, out string label, out string color)
        {
            switch (bucket)
            {
                case SafetyBucket.App: label = "✓ App"; color = "#FF2E7D32"; break;
                case SafetyBucket.ScriptUnverified: label = "⚠ Script"; color = "#FFEF6C00"; break; // scripts are never green
                case SafetyBucket.Component: label = "🧩 Component"; color = "#FF1565C0"; break;
                case SafetyBucket.Danger: label = "⛔ Danger"; color = "#FFC62828"; break;
                case SafetyBucket.RiskTool: label = "⚠ RiskTool"; color = "#FFEF6C00"; break;
                case SafetyBucket.SkipSuspect: label = "⊘ SkipSuspect"; color = "#FF757575"; break;
                case SafetyBucket.SfxExtract: label = "📦 SfxExtract"; color = "#FFF9A825"; break;
                case SafetyBucket.ArchIncompatible: label = "⚠ ArchIncompatible"; color = "#FFF9A825"; break;
                case SafetyBucket.OsIncompatible: label = "⚠ OsIncompatible"; color = "#FFF9A825"; break;
                case SafetyBucket.TooSmall: label = "· TooSmall"; color = "#FF9E9E9E"; break;
                case SafetyBucket.NoMarker: label = "? NoMarker"; color = "#FF9E9E9E"; break;
                case SafetyBucket.Suspicious: label = "⛔ Suspicious"; color = "#FFC62828"; break;
                case SafetyBucket.Unknown: label = "? Unknown"; color = "#FF9E9E9E"; break;
                default: label = "? NoMarker"; color = "#FF9E9E9E"; break;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_plist.Count == 0)
            {
                Log(">> SAVE: PLIST ว่างเปล่า — ไม่มีรายการให้บันทึก โปรดเพิ่มไฟล์ก่อนบันทึก");
                return;
            }

            try
            {
                // Ensure session directory exists: %LOCALAPPDATA%\1MoreClick\
                if (!Directory.Exists(SessionDirectory))
                    Directory.CreateDirectory(SessionDirectory);

                var result = PlistManager.SaveToFile(SessionFilePath, BuildDocument());
                if (!result.Success)
                {
                    Log("[SAVE][FAIL] " + string.Join(" | ", result.Errors));
                    MessageBox.Show("บันทึกไม่สำเร็จ: " + string.Join(" | ", result.Errors),
                        "บันทึกผิดพลาด", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                _state = SessionState.SavedClean;
                RefreshButtonStates();
                Log("[SAVE] session -> " + SessionFilePath);
            }
            catch (Exception ex)
            {
                Log("[SAVE][FAIL] " + ex.Message);
                MessageBox.Show("บันทึกไม่สำเร็จ: " + ex.Message,
                    "บันทึกผิดพลาด", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private PlistDocument BuildDocument()
        {
            var doc = new PlistDocument
            {
                RootFolderName = _rootFolderName ?? string.Empty,
                OriginalDrive = _originalDrive ?? string.Empty,
                ExecutionMode = "Rabbit Run",
                TurboBatchSize = 1,
                TurboDelaySeconds = 0
            };
            foreach (var vm in _plist)
                doc.MainAuto.Add(new PlistEntry
                {
                    AppName = vm.Name,
                    RelativePath = vm.RelativePath ?? string.Empty,
                    Switch = vm.Switch ?? string.Empty,
                    Status = vm.Status ?? string.Empty,
                    Phase = string.Empty,
                    TurboCompatible = vm.TurboCompatible
                });
            return doc;
        }

        private void ExportPlist_Click(object sender, RoutedEventArgs e)
        {
            if (_plist.Count == 0)
            {
                Log(">> EXPORT: PLIST ว่างเปล่า — ไม่มีรายการให้ส่งออก โปรดเพิ่มไฟล์ก่อนส่งออก");
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Export PLIST",
                Filter = "1 More Click plist (*.1mt)|*.1mt|JSON (*.json)|*.json|Text list (*.txt)|*.txt",
                DefaultExt = "1mt",
                FileName = "autopilot-export-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".1mt"
            };
            if (dlg.ShowDialog() != true) return;

            // copy only - does NOT change _sourcePath or session state
            var result = PlistManager.SaveToFile(dlg.FileName, BuildDocument());
            if (!result.Success)
            {
                Log(">> ERROR exporting: " + string.Join(" | ", result.Errors));
                return;
            }
            Log("[EXPORT] " + dlg.FileName);
        }
        // ---------------------- ADD / REMOVE ----------------------
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var selected = SourceFileList.SelectedItems.Cast<FgFileVm>().ToList();
            if (selected.Count == 0)
            {
                Log(">> ADD: โปรดเลือกไฟล์จากลิสต์ SOURCE ก่อนกดปุ่ม ADD");
                return;
            }

            // First ADD anchors the root: RootFolderName + OriginalDrive from current SOURCE folder
            if (_anchorRoot == null)
            {
                if (string.IsNullOrEmpty(_currentFolder))
                {
                    Log(">> ADD: ยังไม่มีโฟลเดอร์ SOURCE ที่เลือก กรุณาเลือกโฟลเดอร์ก่อน");
                    return;
                }
                _anchorRoot = _currentFolder;
                _rootFolderName = Path.GetFileName(_currentFolder.TrimEnd('\\'));
                string drive = Path.GetPathRoot(_currentFolder);
                _originalDrive = string.IsNullOrEmpty(drive) ? string.Empty : drive.TrimEnd('\\');
            }

            int added = 0, dup = 0;
            foreach (var item in selected)
            {
                if (_plist.Any(p => string.Equals(p.FullPath, item.FullPath, StringComparison.OrdinalIgnoreCase)))
                {
                    dup++;
                    continue;
                }

                var vm = CreateRowVm(item.FullPath);
                vm.RelativePath = MakeRelative(_anchorRoot, item.FullPath);
                vm.Args = string.Empty;
                vm.Name = item.Name;
                vm.Size = item.Size;
                vm.Type = item.Type;
                vm.DateModified = item.DateModified;
                // ADD execution gate: refuse Suspicious items at ADD time (tsundere popup + log).
                // Unknown/Script items may enter (gray/amber); only non-Suspicious rows join PLIST.
                if (vm.SafetyLabel == "⛔ Suspicious")
                {
                    MessageBox.Show(
                        "バーカ！危険なファイルは絶対に追加させないよ！\n" +
                        "⛔ " + item.Name + " はSuspicious — 実行許可なし。",
                        "ADD拒否",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    Log("[SAFETY] ADD refused file=" + item.Name + " class=Suspicious");
                    continue; // skip adding to PLIST
                }

                // T4: resolve switch per P1/P3 and write into PLIST row's Switch column.
                string matchSource, switchValue, family;
                ResolveSwitch(item.Name, item.FullPath, item.SafetyBucket, out matchSource, out switchValue, out family);
                vm.Switch = switchValue;
                // Status column stays independent — DB value only. "unknown" stays "unknown".
                // Truth is enforced by the execution gate, not by column cosmetics.
                vm.Status = (matchSource == "none") ? "unknown" : "known";
                vm.TurboCompatible = IsTurboCompatibleFile(item.Name);
                string switchDisplay = string.IsNullOrEmpty(switchValue) ? "-" : switchValue;
                string familyDisplay = string.IsNullOrEmpty(family) ? "-" : family;
                Log("[SWITCH] file=" + item.Name + " match=" + matchSource + " switch=" + switchDisplay + " family=" + familyDisplay);
                // preserve source badge (same file → same bucket)
                vm.SafetyLabel = item.SafetyLabel;
                vm.SafetyColor = item.SafetyColor;
                _plist.Add(vm);
                added++;

                // L7-fix-c: background learn loop — enqueued per added item; Add_Click does NOT
                // await it and returns immediately after enqueuing.
                //   hash I/O: background + bounded (<= 2 concurrent via _hashSemaphore)
                //   write-back: single-writer serialized (LearnedDbWriter._writeLock)
                //   tier gate: SwitchPolicy.IsRunnable wins before any hashing / resolver / write I/O
                //   UI thread: never blocked by hashing; results marshalled via Dispatcher.BeginInvoke
                if (SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules))
                {
                    var rowVm = vm;
                    Task.Run(async () =>
                    {
                        SwitchLookupResult result = null;
                        try
                        {
                            await _hashSemaphore.WaitAsync().ConfigureAwait(false);
                            try
                            {
                                result = await SwitchResolver.ResolveWithHashAsync(
                                    rowVm.Name,
                                    rowVm.FullPath,
                                    string.Empty,           // appKey: not tracked on FgFileVm; stored empty on write-back
                                    SwitchPolicy.BucketToTierKey(rowVm.SafetyBucket), // tier key string (IsRunnable already passed)
                                    _switchDb,
                                    _switchRules,
                                    _localLearnedJsonPath,
                                    null).ConfigureAwait(false);
                            }
                            finally
                            {
                                _hashSemaphore.Release();
                            }
                        }
                        catch (Exception ex)
                        {
                            // The learn loop must never fail the ADD; report and drop the row.
                            // Fire-and-forget marshal to the UI thread by design (Add_Click never awaits the learn loop).
                            // Marshalled UI update on the UI thread — Log() writes LogText directly,
                            // safe here because BeginInvoke already marshalled us to the UI thread.
                            // A failure while updating the row must degrade to a log line, never close the app.
                            // NOTE: #pragma CS4014 retained — CS4014 fires on un-awaited awaitable calls.
                            // Dispatcher.BeginInvoke returns DispatcherOperation (awaitable in net48),
                            // so the fire-and-forget marshal triggers CS4014 without this suppress.
#pragma warning disable CS4014 // intentional: fire-and-forget Dispatcher.BeginInvoke
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                try
                                {
                                    Log("[LEARN] file=" + rowVm.Name + " match=error switch=- family=- reason=" + ex.Message);
                                }
                                catch (Exception ex2)
                                {
                                    try { Log("[LEARN] file=" + rowVm.Name + " match=marshal-error reason=" + ex2.Message); }
                                    catch { } // swallow — a failing logger must never crash the UI thread
                                }
                            }));
#pragma warning restore CS4014
                            return;
                        }
                        if (result == null) return;

                        // Marshalled UI update: only when the resolver resolved something,
                        // and never wipe a good sync result with an empty switch.
                        // Fire-and-forget marshal to the UI thread by design (Add_Click never awaits the learn loop).
                        // NOTE: #pragma CS4014 retained — CS4014 fires on un-awaited awaitable calls.
                        // Dispatcher.BeginInvoke returns DispatcherOperation (awaitable in net48),
                        // so the fire-and-forget marshal triggers CS4014 without this suppress.
#pragma warning disable CS4014 // intentional: fire-and-forget Dispatcher.BeginInvoke
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            // Marshalled UI update on the UI thread — Log() writes LogText directly,
                            // safe here because BeginInvoke already marshalled us to the UI thread.
                            // A failure while updating the row must degrade to a log line, never close the app.
                            try
                            {
                                if (result.MatchSource != "none")
                                {
                                    if (!string.IsNullOrEmpty(result.Switch)) rowVm.Switch = result.Switch;
                                    rowVm.Status = "known";
                                    rowVm.ResolvedFamily = result.Family ?? string.Empty;
                                }
                                Log("[LEARN] file=" + rowVm.Name + " match=" + result.MatchSource +
                                    " switch=" + (string.IsNullOrEmpty(result.Switch) ? "-" : result.Switch) +
                                    " family=" + (string.IsNullOrEmpty(result.Family) ? "-" : result.Family));
                            }
                            catch (Exception ex)
                            {
                                try { Log("[LEARN] file=" + rowVm.Name + " match=marshal-error reason=" + ex.Message); }
                                catch { } // swallow — a failing logger must never crash the UI thread
                            }
                        }));
#pragma warning restore CS4014
                    });
                }
            }

            _state = SessionState.Dirty;
            EnterBuilder();
            UpdateScreen();
            RefreshButtonStates();
            LogSafetySummary(_plist, "PLIST");
            Log(string.Format(">> ADD: +{0}  PLIST {1} items{2}", added, _plist.Count, dup > 0 ? " (dup skipped " + dup + ")" : ""));
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            var selected = PlistFileList.SelectedItems.Cast<FgFileVm>().ToList();
            if (selected.Count == 0)
            {
                Log(">> REMOVE: โปรดเลือกรายการจากลิสต์ PLIST ก่อนกดปุ่ม REMOVE");
                return;
            }

            foreach (var item in selected)
                _plist.Remove(item);

            _state = SessionState.Dirty;
            UpdateScreen();
            RefreshButtonStates();
            Log(string.Format(">> REMOVE: -{0} -> PLIST {1} items", selected.Count, _plist.Count));
        }

        private static string MakeRelative(string root, string path)
        {
            string rootNorm = root.TrimEnd('\\');
            string prefix = rootNorm + "\\";
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return path.Substring(prefix.Length);

            string[] rootParts = rootNorm.Split('\\');
            string[] pathParts = path.Split('\\');
            int common = 0;
            while (common < rootParts.Length && common < pathParts.Length &&
                   string.Equals(rootParts[common], pathParts[common], StringComparison.OrdinalIgnoreCase))
                common++;

            var sb = new StringBuilder();
            for (int i = common; i < rootParts.Length; i++) sb.Append("..\\");
            for (int i = common; i < pathParts.Length; i++)
            {
                if (i > common) sb.Append('\\');
                sb.Append(pathParts[i]);
            }
            return sb.ToString();
        }

        private void SourceFileList_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshButtonStates();
        private void PlistFileList_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshButtonStates();

        // ---------------------- PLIST drag-reorder (within-list only) -----------------------
        // Drag source AND drop target = PLIST list only. The custom data format blocks SOURCE
        // rows, files, and external drops (DragOver rejects anything without the format).

        private void PlistFileList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartIndex = null;
            _dragStartPoint = e.GetPosition(PlistFileList);
            var container = ListViewItemFromPoint(PlistFileList, _dragStartPoint);
            if (container != null)
            {
                int idx = PlistFileList.ItemContainerGenerator.IndexFromContainer(container);
                if (idx >= 0) _dragStartIndex = idx; // a PLIST row: may become a drag source
            }
            // Intentionally NOT marking e.Handled -> a plain click still selects the row below threshold.
        }

        private void PlistFileList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            if (!_dragStartIndex.HasValue) return;
            if (_plist.Count < 2) return;

            Point pos = e.GetPosition(PlistFileList);
            if (Math.Abs(pos.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(pos.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return; // below drag threshold -> still a click, selection handles it
            }

            int start = _dragStartIndex.Value;
            _dragStartIndex = null;
            var data = new DataObject(PlistReorderFormat, start);
            try
            {
                DragDrop.DoDragDrop(PlistFileList, data, DragDropEffects.Move);
            }
            finally
            {
                // clear dragStartIndex after return
                _dragStartIndex = null;
            }
        }

        private void PlistFileList_DragOver(object sender, DragEventArgs e)
        {
            // Accept ONLY our custom PLIST format. Files / SOURCE rows / external drops -> None.
            e.Effects = e.Data.GetDataPresent(PlistReorderFormat)
                ? DragDropEffects.Move
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void PlistFileList_Drop(object sender, DragEventArgs e)
        {
            int? source = e.Data.GetData(PlistReorderFormat) as int?;
            if (!source.HasValue) { e.Effects = DragDropEffects.None; e.Handled = true; return; }

            int src = source.Value;
            if (src < 0 || src >= _plist.Count) { e.Effects = DragDropEffects.None; e.Handled = true; return; }

            var targetContainer = ListViewItemFromPoint(PlistFileList, e.GetPosition(PlistFileList));
            int target = targetContainer == null ? -1 : PlistFileList.ItemContainerGenerator.IndexFromContainer(targetContainer);
            if (target < 0 || target == src) { e.Effects = DragDropEffects.None; e.Handled = true; return; } // no container under cursor or same spot -> no-op

            var item = _plist[src];
            _plist.RemoveAt(src);
            _plist.Insert(target, item); // original target index still valid after RemoveAt(src)

            PlistFileList.UnselectAll();
            PlistFileList.SelectedItem = item;
            PlistFileList.ScrollIntoView(item);

            _state = SessionState.Dirty;
            RefreshButtonStates();
            Log($"[UI] plist reorder: {item.Name} index {src} -> {target}");
            RecordLayout("PLIST", "reorder");

            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private static ListViewItem ListViewItemFromPoint(ListView list, Point point)
        {
            DependencyObject hit = list.InputHitTest(point) as DependencyObject;
            while (hit != null && !(hit is ListViewItem)) hit = VisualTreeHelper.GetParent(hit);
            return hit as ListViewItem;
        }

        // ---------------------- run modes ----------------------
        // RABBIT_RUN  = fast, parallel (max 3 installers at once)
        // SNAIL_TURBO = slow, strictly sequential + per-item result check
        // START FOREGROUND RUN (screen 1) = same sequential path (legacy behavior)
        private void RabbitRun_Click(object sender, RoutedEventArgs e)
        {
            if (_state != SessionState.SavedClean)
            {
                MessageBox.Show("คุณยังไม่ได้เพิ่มไฟล์ใดๆ ลงในคิวแล้ว!", "คำเตือน", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_plist.Count == 0)
            {
                Log(">> RUN: PLIST ว่างเปล่า โปรดเพิ่มรายการจากลิสต์ SOURCE ก่อนรัน");
                return;
            }

            // RUN execution gate: classify PLIST items before execution.
            // Suspicious → refuse whole run. Unknown → skipped (not in execution set).
            // Only App / ScriptUnverified rows execute.
            var suspItems = _plist.Where(vm => vm.SafetyLabel == "⛔ Suspicious").ToList();
            if (suspItems.Count > 0)
            {
                MessageBox.Show(
                    "バーカ！実行前にSuspiciousファイルを全部取り除かないとダメだよ！\n" +
                    string.Join("\n", suspItems.Select(vm => "⛔ " + vm.Name).Take(5)) +
                    (suspItems.Count > 5 ? " ...+" + (suspItems.Count - 5) : ""),
                    "RUN拒否",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Log("[SAFETY] RUN refused: Suspicious present in PLIST (" + suspItems.Count + " item(s))");
                return;
            }

            var execSet = _plist.Where(vm => SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules)).ToList();
            int skippedUnknown = _plist.Count - execSet.Count;
            if (skippedUnknown > 0)
                Log("[SAFETY] RUN skip " + skippedUnknown + " Unknown item(s) — not executable");

            // T5 Rule A: partition into runnable (Switch non-empty) and skipped.
            var runnableSet = execSet.Where(vm => !string.IsNullOrEmpty(vm.Switch)).ToList();
            var skippedSet = execSet.Where(vm => string.IsNullOrEmpty(vm.Switch)).ToList();

            // A11: lock the action bar before the first process launches so ADD/REMOVE/SAVE/
            // RABBIT/SNAIL cannot be clicked while a run is in flight. SetRunState also
            // refreshes button states and emits the [BTN] log line.
            SetRunState(true);

            foreach (var vm in skippedSet)
            {
                vm.Status = "Skip";
                Log("[RUN] skip reason=no-silent-switch file=" + vm.Name);
            }

            if (skippedSet.Count > 0)
            {
                string skippedNames = string.Join(", ", skippedSet.Select(vm => vm.Name));
                MessageBox.Show(
                    "รายการต่อไปนี้ข้ามการรันเนื่องจากไม่มี silent switch:\\n" + skippedNames,
                    "ข้ามการรัน",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            if (runnableSet.Count == 0)
            {
                Log("[RUN] nothing runnable (0 of " + execSet.Count + ")");
                MessageBox.Show(
                    "ไม่มีรายการใดที่สามารถรันได้ (ทุกแถวไม่มี silent switch)",
                    "ไม่มีรายการที่รันได้",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                SetRunState(false);
                return;
            }

            _ = Task.Run(() =>
            {
                try
                {
                    var doc = BuildPlistDocumentFromUI(runnableSet);
                    var root = _anchorRoot ?? "C:\\";
                    var result = ExecutionEngine.RunQueue(doc, root, ExecutionMode.RabbitRun, new RealProcessLauncher(), (entry) =>
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AppendLog(string.Format("[{0}] {1} (ExitCode: {2}) - {3}", entry.Status, entry.AppName, entry.ExitCode, entry.Arguments));
                            if (entry.Status == "WAIT") AppendLog("[SYSTEM] Reboot required. Queue halted.");
                        });
                    });
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        if (result.RebootPending)
                        {
                            MessageBox.Show("ต้องรีบูตเครื่อง คำสั่งบางรายการในคิวต้องการรีบูตเพื่อให้การตั้งค่ามีผล โปรดรีบูตแล้วรันคิวใหม่", "Reboot Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        AppendLog("[SYSTEM] Queue finished. Summary: " + result.Summary + ", Skipped(no-switch): " + skippedSet.Count);
                        Log("[SAFETY] RUN execution set=" + runnableSet.Count + " item(s), skipped=" + skippedSet.Count + " item(s)");
                    });
                }
                finally
                {
                    Application.Current.Dispatcher.Invoke(() => SetRunState(false));
                }
            });
        }

        private void SnailTurbo_Click(object sender, RoutedEventArgs e)
        {
            if (_state != SessionState.SavedClean)
            {
                MessageBox.Show("คุณยังไม่ได้เพิ่มไฟล์ใดๆ ลงในคิวแล้ว!", "คำเตือน", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_plist.Count == 0)
            {
                Log(">> RUN: PLIST ว่างเปล่า โปรดเพิ่มรายการจากลิสต์ SOURCE ก่อนรัน");
                return;
            }

            // RUN execution gate: classify PLIST items before execution.
            // Suspicious → refuse whole run. Unknown → skipped (not in execution set).
            // Only App / ScriptUnverified rows execute.
            var suspItems = _plist.Where(vm => vm.SafetyLabel == "⛔ Suspicious").ToList();
            if (suspItems.Count > 0)
            {
                MessageBox.Show(
                    "バーカ！実行前にSuspiciousファイルを全部取り除かないとダメだよ！\n" +
                    string.Join("\n", suspItems.Select(vm => "⛔ " + vm.Name).Take(5)) +
                    (suspItems.Count > 5 ? " ...+" + (suspItems.Count - 5) : ""),
                    "RUN拒否",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Log("[SAFETY] RUN refused: Suspicious present in PLIST (" + suspItems.Count + " item(s))");
                return;
            }

            var execSet = _plist.Where(vm => SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules)).ToList();
            int skippedUnknown = _plist.Count - execSet.Count;
            if (skippedUnknown > 0)
                Log("[SAFETY] RUN skip " + skippedUnknown + " Unknown item(s) — not executable");

            // T5 Rule A: partition into runnable (Switch non-empty) and skipped.
            var runnableSet = execSet.Where(vm => !string.IsNullOrEmpty(vm.Switch)).ToList();
            var skippedSet = execSet.Where(vm => string.IsNullOrEmpty(vm.Switch)).ToList();

            // A11: lock the action bar before the first process launches so ADD/REMOVE/SAVE/
            // RABBIT/SNAIL cannot be clicked while a run is in flight. SetRunState also
            // refreshes button states and emits the [BTN] log line.
            SetRunState(true);

            foreach (var vm in skippedSet)
            {
                vm.Status = "Skip";
                Log("[RUN] skip reason=no-silent-switch file=" + vm.Name);
            }

            if (skippedSet.Count > 0)
            {
                string skippedNames = string.Join(", ", skippedSet.Select(vm => vm.Name));
                MessageBox.Show(
                    "รายการต่อไปนี้ข้ามการรันเนื่องจากไม่มี silent switch:\\n" + skippedNames,
                    "ข้ามการรัน",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            if (runnableSet.Count == 0)
            {
                Log("[RUN] nothing runnable (0 of " + execSet.Count + ")");
                MessageBox.Show(
                    "ไม่มีรายการใดที่สามารถรันได้ (ทุกแถวไม่มี silent switch)",
                    "ไม่มีรายการที่รันได้",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                SetRunState(false);
                return;
            }

            _ = Task.Run(() =>
            {
                try
                {
                    var doc = BuildPlistDocumentFromUI(runnableSet);
                    var root = _anchorRoot ?? "C:\\";
                    var result = ExecutionEngine.RunQueue(doc, root, ExecutionMode.SnailTurbo, new RealProcessLauncher(), (entry) =>
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AppendLog(string.Format("[{0}] {1} (ExitCode: {2}) - {3}", entry.Status, entry.AppName, entry.ExitCode, entry.Arguments));
                            if (entry.Status == "WAIT") AppendLog("[SYSTEM] Reboot required. Queue halted.");
                        });
                    });
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        if (result.RebootPending)
                        {
                            MessageBox.Show("ต้องรีบูตเครื่อง คำสั่งบางรายการในคิวต้องการรีบูตเพื่อให้การตั้งค่ามีผล โปรดรีบูตแล้วรันคิวใหม่", "Reboot Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        AppendLog("[SYSTEM] Queue finished. Summary: " + result.Summary + ", Skipped(no-switch): " + skippedSet.Count);
                        Log("[SAFETY] RUN execution set=" + runnableSet.Count + " item(s), skipped=" + skippedSet.Count + " item(s)");
                    });
                }
                finally
                {
                    Application.Current.Dispatcher.Invoke(() => SetRunState(false));
                }
            });
        }

        private void Start_Click(object sender, RoutedEventArgs e)      => _ = RunQueueAsync(false);

        private async Task RunQueueAsync(bool parallel)
        {
            if (_isRunning) return;
            if (_plist.Count == 0)
            {
                Log(">> RUN: PLIST ว่างเปล่า โปรดเพิ่มรายการจากลิสต์ SOURCE ก่อนรัน");
                return;
            }

            SetRunState(true);
            try
            {
                // RUN execution gate: classify PLIST items before execution.
                // Suspicious → refuse whole run. Unknown → skipped (not in execution set).
                // Only App / ScriptUnverified rows execute.
                var suspItems = _plist.Where(vm => vm.SafetyLabel == "⛔ Suspicious").ToList();
                if (suspItems.Count > 0)
                {
                    MessageBox.Show(
                        "バーカ！実行前にSuspiciousファイルを全部取り除かないとダメだよ！\n" +
                        string.Join("\n", suspItems.Select(vm => "⛔ " + vm.Name).Take(5)) +
                        (suspItems.Count > 5 ? " ...+" + (suspItems.Count - 5) : ""),
                        "RUN拒否",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    Log("[SAFETY] RUN refused: Suspicious present in PLIST (" + suspItems.Count + " item(s))");
                    return;
                }

                var execSet = _plist.Where(vm => SwitchPolicy.IsRunnable(vm.SafetyBucket, _switchRules)).ToList();
                int skippedUnknown = _plist.Count - execSet.Count;
                if (skippedUnknown > 0)
                    Log("[SAFETY] RUN skip " + skippedUnknown + " Unknown item(s) — not executable");

                Log($">> {(parallel ? "RABBIT_RUN (parallel x3)" : "SNAIL_TURBO (sequential)")} — starting {execSet.Count} items...");
                HintCardText.Text = parallel
                    ? "\"กระต่ายวิ่งเร็ว (รันพร้อมกัน x3)... กำลังประมวลผลคิวอยู่...\""
                    : "\"หอยทากเทอร์โบ (รันเรียงลำดับ)... กำลังประมวลผลทีละรายการ...\"";

                var snapshot = execSet.ToList();
                int done = 0, fail = 0;

                if (parallel)
                {
                    using var gate = new SemaphoreSlim(3);
                    var tasks = snapshot.Select(async item =>
                    {
                        await gate.WaitAsync();
                        try
                        {
                            Log($">> {item.Name}");
                            var result = await Task.Run(() => ProcessHelper.RunInstaller(item.FullPath, item.Args));
                            if (result.ok) Interlocked.Increment(ref done);
                            else Interlocked.Increment(ref fail);
                            Log((result.ok ? "✅ " : "❌ ") + result.msg);
                            }
                            finally
                            {
                                gate.Release();
                            }
                        }).ToList();
                    await Task.WhenAll(tasks);
                }
                else
                {
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        var item = snapshot[i];
                        Log($">> [{i + 1}/{snapshot.Count}] {item.Name}");
                        var result = await Task.Run(() => ProcessHelper.RunInstaller(item.FullPath, item.Args));
                        if (result.ok) done++; else fail++;
                        Log((result.ok ? "✅ " : "❌ ") + result.msg);
                        if (!result.ok)
                            Log(">> Continue queue after failure.");
                        await Task.Delay(250);
                    }
                }

                Log($">> {(fail == 0 ? "✅" : "⚠️")} finished: {done} ok / {fail} failed ({(parallel ? "RABBIT_RUN" : "SNAIL_TURBO")})");
                HintCardText.Text = fail == 0
                    ? "\"งานเสร็จสมบูรณ์... คำสั่งทั้งหมดในคิวถูกประมวลผลเรียบร้อยแล้ว ไม่มีข้อผิดพลาด\""
                    : $"\"พบข้อผิดพลาด {fail} รายการจากคิวที่รัน ตรวจสอบรายละเอียดใน log\"";
            }
            catch (Exception ex)
            {
                Log($">> ❌ Unexpected error during queue: {ex.Message}");
            }
            finally
            {
                SetRunState(false);
            }
        }
        // ========== EXPORT LOG ==========
        private void ExportLog_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new SaveFileDialog
                {
                    Title = "Export Log",
                    Filter = "Text file (*.txt)|*.txt|All files (*.*)|*.*",
                    FileName = $"install-log-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
                };
                if (dlg.ShowDialog() != true) return;

                var log = LogText.Text.Trim();
                if (string.IsNullOrEmpty(log))
                {
                    HintCardText.Text = "\"log ว่างเปล่า ไม่มีข้อมูลให้ส่งออก... โปรดรันคิวก่อนจึงจะส่งออก log ได้\"";
                    return;
                }

                File.WriteAllText(dlg.FileName, log, System.Text.Encoding.UTF8);
                HintCardText.Text = $"\"export log สำเร็จแล้ว: {Path.GetFileName(dlg.FileName)} ไฟล์ถูกบันทึกเรียบร้อย\"";
                Log($">> Log exported: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                Log($">> ERROR exporting log: {ex.Message}");
            }
        }

        // ========== LOGGING ==========
        private void Log(string text)
        {
            var ts = DateTime.Now.ToString("HH:mm:ss");
            LogText.AppendText($"\n[{ts}] {text}");
            if (LogText.SelectionLength == 0) LogText.ScrollToEnd();
        }

        // ========== REAL PROCESS LAUNCHER ==========
        private sealed class RealProcessLauncher : IProcessLauncher
        {
            public ProcessResult Launch(string executablePath, string arguments, bool waitForExit, int timeoutSeconds)
            {
                var result = new ProcessResult();
                try
                {
                    using (var process = new Process())
                    {
                        // Route installer extensions to their host executables
                        // (msiexec.exe /i for .msi/.msp, wusa.exe for .msu,
                        // powershell.exe Add-AppxPackage for .msix/.msixbundle/.appx).
                        // .exe and unknown extensions pass through unchanged.
                        var launchSpec = InstallerLaunchRouter.Build(executablePath, arguments);
                        process.StartInfo.FileName = launchSpec.FileName;
                        process.StartInfo.Arguments = launchSpec.Arguments;
                        process.StartInfo.UseShellExecute = false;
                        process.StartInfo.RedirectStandardOutput = true;
                        process.StartInfo.RedirectStandardError = true;
                        process.StartInfo.CreateNoWindow = true;

                        var output = new StringBuilder();
                        process.OutputDataReceived += (s, ev) =>
                        {
                            if (!string.IsNullOrEmpty(ev.Data)) output.AppendLine(ev.Data);
                        };
                        process.ErrorDataReceived += (s, ev) =>
                        {
                            if (!string.IsNullOrEmpty(ev.Data)) output.AppendLine(ev.Data);
                        };

                        process.Start();
                        process.BeginOutputReadLine();
                        process.BeginErrorReadLine();

                        bool exited = waitForExit ? process.WaitForExit(timeoutSeconds * 1000) : true;
                        if (!exited)
                        {
                            try { process.Kill(); } catch { }
                            result.ExitCode = -1;
                        }
                        else
                        {
                            result.ExitCode = process.ExitCode;
                        }
                        process.WaitForExit();

                        result.Output = output.ToString();
                        result.Error = string.Empty;
                        result.Log = output.ToString();
                        result.Success = (result.ExitCode == 0 || result.ExitCode == 3010 || result.ExitCode == 1641);
                    }
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ExitCode = -1;
                    result.Output = string.Empty;
                    result.Error = ex.Message;
                    result.Log = "Exception: " + ex.Message;
                }
                return result;
            }
        }

        // --------------------------- logging helper (UI thread marshaled) ---------------------------------------------------------
        private void AppendLog(string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // FAIL entries from the run engine are written here. A preceding Log(...) never
                // ends with '\n', so append without a leading newline would glue [FAIL] onto the
                // previous line. Guarantee every entry starts on its own line.
                if (LogText.Text.Length > 0 && !LogText.Text.EndsWith("\n"))
                    LogText.AppendText("\n");
                LogText.AppendText(message + "\n");
                if (LogText.SelectionLength == 0) LogText.ScrollToEnd();
            });
        }

        // --------------------------- build PlistDocument from current _plist UI state ---------------------------------------------------------
        private PlistDocument BuildPlistDocumentFromUI()
        {
            return BuildPlistDocumentFromUI(_plist);
        }

        private PlistDocument BuildPlistDocumentFromUI(IEnumerable<FgFileVm> execSet)
        {
            var doc = new PlistDocument
            {
                RootFolderName = _rootFolderName ?? string.Empty,
                OriginalDrive = _originalDrive ?? string.Empty,
                CurrentDriveRoot = _anchorRoot ?? string.Empty,
                ExecutionMode = "Rabbit Run",
                TurboBatchSize = 1,
                TurboDelaySeconds = 0
            };
            foreach (var vm in execSet)
            {
                doc.MainAuto.Add(new PlistEntry
                {
                    AppName = vm.Name ?? string.Empty,
                    RelativePath = vm.RelativePath ?? string.Empty,
                    Switch = vm.Switch ?? string.Empty,
                    Status = vm.Status ?? string.Empty,
                    Phase = string.Empty,
                    TurboCompatible = vm.TurboCompatible
                });
            }
            return doc;
        }






        // ---------------------- column resize: GridViewColumnHeader thumb drag ---------------------
        // GridViewColumn.Width is the SINGLE width source shared by header + cells - no dual-grid sync needed.
        // SINGLE-WRITER RULE (anti-loop):
        //   User drag on LAST column's LEFT gripper  -> writes ONLY previousVisibleColumn.Width.
        //   Layout pass (SizeChanged / viewport)     -> writes ONLY lastColumn.Width.
        //   NOTHING subscribes to GridViewColumn.Width changes. No width-change feedback exists.
        private void HeaderThumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (!_dragging) return;
            _dragging = false;

            var thumb = sender as Thumb;
            if (thumb == null) return;

            var header = FindAncestor<GridViewColumnHeader>(thumb);
            if (header == null) return;

            var column = header.Column as GridViewColumn;
            if (column == null) return;

            ListView owner = null;
            if (PlistFileList.View is GridView plistGv && plistGv.Columns.Contains(column))
                owner = PlistFileList;
            else if (SourceFileList.View is GridView sourceGv && sourceGv.Columns.Contains(column))
                owner = SourceFileList;
            if (owner == null) return;

            string listName = owner == PlistFileList ? "PLIST" : "SOURCE";

            var gv = owner.View as GridView;
            var visible = gv.Columns.Cast<GridViewColumn>().Where(c => c.Width > 0).ToList();
            int index = visible.IndexOf(column);

            // A9: restore last column to model width if a prior layout pass visually stretched it,
            // so RecordLayout persists model widths (not stretched visual widths) and Safety keeps
            // its set value across close/reopen and across overflow.
            if (visible.Count >= 2)
            {
                var last = visible[visible.Count - 1];
                string lastHeader = last.Header as string ?? last.DisplayMemberBinding?.ToString() ?? "";
                if (_lastModelWidth.TryGetValue(listName, out double modelLast) &&
                    Math.Abs(last.Width - modelLast) > 0.5)
                    last.Width = modelLast;
            }

            // Persist the user-initiated resize (reason=user-drag). Identical payloads
            // are skipped by LayoutStore, so a no-change release is a no-op save.
            RecordLayout(listName, "user-drag");

            // Width changes do not raise SizeChanged, so re-pin the last column now
            // to visually fill spare space (or skip on overflow — HScroll handles reachability).
            if (visible.Count >= 2)
            {
                var last = visible[visible.Count - 1];
                var others = visible.Take(visible.Count - 1).ToList();
                ColumnLayoutController.PinLastColumn(owner, last, others,
                    ColumnLayoutController.ColumnMinWidth, 400.0);
            }

            double sum = visible.Sum(c => c.Width); // post-pin sum varies; NOT constant viewport
            Log($"[GRIP] done col={index} w={column.Width:F0} sum={sum:F0}");

            // Flush the debounced save immediately so close/reopen keeps the dragged width.
            // LayoutStore logs "[LAYOUT] saved reason=user-drag (N records)".
            _layoutStore.Save("user-drag");
        }

        // ---------------------- column auto-fit: double-click on gripper thumb ---------------------
        private void HeaderThumb_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var thumb = sender as Thumb;
            if (thumb == null) return;
            var header = FindAncestor<GridViewColumnHeader>(thumb);
            if (header == null) return;
            var column = header.Column as GridViewColumn;
            if (column == null) return;
            ListView owner = null;
            if (PlistFileList.View is GridView plistGv && plistGv.Columns.Contains(column))
                owner = PlistFileList;
            else if (SourceFileList.View is GridView sourceGv && sourceGv.Columns.Contains(column))
                owner = SourceFileList;
            if (owner == null) return;
            string listName = owner == PlistFileList ? "PLIST" : "SOURCE";
            double fitWidth = ComputeAutoFitWidth(owner, column);
            fitWidth = Math.Max(ColumnLayoutController.ColumnMinWidth,
                                Math.Min(ColumnLayoutController.ColumnMaxWidth, fitWidth));
            double oldWidth = column.Width;
            column.Width = fitWidth;

            var gv = owner.View as GridView;
            var visible = gv.Columns.Cast<GridViewColumn>().Where(c => c.Width > 0).ToList();

            // A9: restore last column to model width if a prior layout pass visually stretched it,
            // so RecordLayout persists model widths (not stretched visual widths).
            if (visible.Count >= 2)
            {
                var last = visible[visible.Count - 1];
                string lastHeader = last.Header as string ?? last.DisplayMemberBinding?.ToString() ?? "";
                if (_lastModelWidth.TryGetValue(listName, out double modelLast) &&
                    Math.Abs(last.Width - modelLast) > 0.5)
                    last.Width = modelLast;
            }

            RecordLayout(listName, "autofit");
            if (visible.Count >= 2)
            {
                var last = visible[visible.Count - 1];
                if (!ReferenceEquals(last, column))
                {
                    var others = visible.Take(visible.Count - 1).ToList();
                    ColumnLayoutController.PinLastColumn(owner, last, others,
                        ColumnLayoutController.ColumnMinWidth, 400.0);
                }
            }
            _layoutStore.Save("autofit");
            // D4: on an empty list the fit is header-only (header text + padding) — always
            // applied and always logged so it never appears as a silent no-op.
            string headerOnly = owner.Items.Count == 0 ? " reason=header-only" : "";
            Log($"[AUTOFIT] list={listName} col={column.Header} w={oldWidth:F0}->{fitWidth:F0}{headerOnly}");
            e.Handled = true;
        }

        // R34: drag begins — capture the dragged column/edge and start width, set the
        // drag-in-progress guard so layout passes do not re-pin while the user drags.
        private void HeaderThumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            var thumb = sender as Thumb;
            if (thumb == null) return;

            var header = FindAncestor<GridViewColumnHeader>(thumb);
            if (header == null) return;

            var column = header.Column as GridViewColumn;
            if (column == null) return;

            ListView owner = null;
            if (PlistFileList.View is GridView plistGv && plistGv.Columns.Contains(column))
                owner = PlistFileList;
            else if (SourceFileList.View is GridView sourceGv && sourceGv.Columns.Contains(column))
                owner = SourceFileList;
            if (owner == null) return;

            string listName = owner == PlistFileList ? "PLIST" : "SOURCE";
            var gv = owner.View as GridView;
            var visible = gv.Columns.Cast<GridViewColumn>().Where(c => c.Width > 0).ToList();
            int index = visible.IndexOf(column);
            char edge = thumb.Name == "LeftThumb" ? 'L' : 'R';

            _dragging = true;
            _dragColumn = column;
            _dragListName = listName;
            _dragColIndex = index;
            _dragEdge = edge;

            Log($"[GRIP] hit col={index} edge={edge} w={column.Width:F0}");
        }

        private void HeaderThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var thumb = sender as Thumb;
            if (thumb == null) return;
            if (!_dragging) return;

            var header = FindAncestor<GridViewColumnHeader>(thumb);
            if (header == null) return;

            var column = header.Column as GridViewColumn;
            if (column == null) return;

            bool isLast = ColumnLayoutController.GetIsLastColumn(header);
            ColumnLayoutController.GripperPolicy policy = ColumnLayoutController.GetGripperPolicy(header);

            // Last column with LeftOnly gripper: dragging its LEFT edge adjusts the
            // PREVIOUS column's width (not the last column's). The layout pass will
            // re-pin lastColumn.Width to track the inner right edge.
            if (isLast && policy == ColumnLayoutController.GripperPolicy.LeftOnly)
            {
                // Find previous visible column
                ListView owner = null;
                if (PlistFileList.View is GridView plistGv && plistGv.Columns.Contains(column))
                    owner = PlistFileList;
                else if (SourceFileList.View is GridView sourceGv && sourceGv.Columns.Contains(column))
                    owner = SourceFileList;

                if (owner != null)
                {
                    var gv = owner.View as GridView;
                    var visible = gv.Columns.Cast<GridViewColumn>()
                        .Where(c => c.Width > 0).ToList();
                    int lastIdx = visible.Count - 1;
                    if (lastIdx > 0)
                    {
                        var prev = visible[lastIdx - 1];
                        ColumnLayoutController.DragLastColumnLeftGripper(owner, visible[lastIdx], prev, e.HorizontalChange);
                        e.Handled = true;
                        return;
                    }
                }
            }

            // Normal path: drag this column's own right edge.
            double newWidth = Math.Max(ColumnLayoutController.ColumnMinWidth,
                Math.Min(ColumnLayoutController.ColumnMaxWidth, column.Width + e.HorizontalChange));
            column.Width = newWidth;
            e.Handled = true;
        }

        /// <summary>
        /// Compute auto-fit width for a column: max of header text width and cell text widths,
        /// padded, capped at ColumnMaxWidth by caller.
        /// </summary>
        private double ComputeAutoFitWidth(ListView listView, GridViewColumn column)
        {
            double maxWidth = 0.0;

            // Header text width.
            string headerText = column.Header as string ?? column.Header?.ToString() ?? "";
            if (!string.IsNullOrEmpty(headerText))
            {
                maxWidth = Math.Max(maxWidth, MeasureTextWidth(headerText, 11.0, FontWeights.Bold) + 16.0);
            }

            // Cell text widths — iterate items, get the bound property value, measure it.
            string displayMember = "";
            var binding = column.DisplayMemberBinding as System.Windows.Data.Binding;
            if (binding != null)
                displayMember = binding.Path?.Path ?? "";
            var items = listView.Items;
            int sampleCount = Math.Min(items.Count, 200);
            for (int i = 0; i < sampleCount; i++)
            {
                var item = items[i];
                if (item == null) continue;
                string cellText = "";
                try
                {
                    if (!string.IsNullOrEmpty(displayMember))
                    {
                        var prop = item.GetType().GetProperty(displayMember);
                        if (prop != null)
                        {
                            var val = prop.GetValue(item);
                            cellText = val?.ToString() ?? "";
                        }
                    }
                    if (string.IsNullOrEmpty(cellText) && column.CellTemplate != null)
                    {
                        cellText = item.ToString() ?? "";
                    }
                }
                catch { cellText = item.ToString() ?? ""; }
                if (!string.IsNullOrEmpty(cellText))
                {
                    double w = MeasureTextWidth(cellText, 11.0, FontWeights.Normal) + 16.0;
                    maxWidth = Math.Max(maxWidth, w);
                }
            }

            // Floor at header width (at least show the header).
            double headerMin = string.IsNullOrEmpty(headerText) ? 60.0
                : MeasureTextWidth(headerText, 11.0, FontWeights.Bold) + 16.0;
            return Math.Max(maxWidth, headerMin);
        }

        /// <summary>
        /// Measure text width in device-independent pixels using FormattedText.
        /// </summary>
        private static double MeasureTextWidth(string text, double fontSize, FontWeight fontWeight)
        {
            if (string.IsNullOrEmpty(text)) return 0.0;
            var ft = new FormattedText(
                text,
                System.Globalization.CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                fontSize,
                Brushes.Black);
            return ft.WidthIncludingTrailingWhitespace;
        }

        private static T FindAncestor<T>(DependencyObject dependencyObject) where T : DependencyObject
        {
            var parent = VisualTreeHelper.GetParent(dependencyObject);
            while (parent != null)
            {
                if (parent is T typed) return typed;
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }


    }


    /// <summary>Tiny converter: hex color string (#RRGGBB / #AARRGGBB) -> SolidColorBrush for the Safety badge cell background.</summary>
    public sealed class HexToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                string hex = value as string ?? string.Empty;
                if (string.IsNullOrEmpty(hex)) return Brushes.Transparent;
                var color = (Color)ColorConverter.ConvertFromString(hex);
                return new SolidColorBrush(color);
            }
            catch
            {
                return Brushes.Transparent;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return DependencyProperty.UnsetValue;
        }
    }
}
