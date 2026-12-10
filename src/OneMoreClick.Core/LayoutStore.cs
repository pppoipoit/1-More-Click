using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OneMoreClick.Core
{
    public class LayoutStore
    {
        private const string FileName = "ui_layout.json";
        private const string ConfigDirName = "config";
        private static readonly TimeSpan SaveDebounce = TimeSpan.FromMilliseconds(500);
        private const int CurrentLayoutVersion = 2;   // bumped so stale (pre-sanitization) records are discarded
        private const double MaxLayoutWidth = 4000.0; // absurd persisted widths are clamped on load
        private Timer _saveTimer;
        private bool _dirty;
        private string _lastPayload;   // last serialized payload written to disk (guard against save churn)
        private string _lastReason;    // reason of the last user-initiated change

        private sealed class ColumnEntry
        {
            public double Width { get; set; }
            public int Order { get; set; }
            public bool Visible { get; set; }
        }

        private readonly Dictionary<string, Dictionary<string, ColumnEntry>> _store =
            new Dictionary<string, Dictionary<string, ColumnEntry>>(StringComparer.OrdinalIgnoreCase);
        private readonly string _filePath;
        private readonly Action<string> _log;

        public LayoutStore(string exeDir, Action<string> log = null)
        {
            _log = log ?? (s => { });
            var configDir = Path.Combine(exeDir, ConfigDirName);
            Directory.CreateDirectory(configDir);
            _filePath = Path.Combine(configDir, FileName);
            _saveTimer = new Timer(_ => DoSave(), null, Timeout.Infinite, Timeout.Infinite);
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    _log($"[LayoutStore] file not found: {_filePath} — using defaults");
                    return;
                }

                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    _log("[LayoutStore] empty file — using defaults");
                    return;
                }

                // --- Migration: old schema stored a bare JSON array [...]; current schema
                // expects an object { "Version": 2, "Columns": [...] }. Detect array and
                // convert in-place: clamp widths to [60,4000], assign sequential order
                // (0..n-1 per list) for missing/negative/duplicated orders, then write back
                // so subsequent loads are clean. ---
                string trimmed = json.TrimStart();
                LayoutFile file = null;
                if (trimmed.StartsWith("["))
                {
                    List<LayoutRecord> records;
                    string rejectReason;
                    if (!TryMigrateArray(json, out records, out rejectReason))
                    {
                        _log($"[LayoutStore] rejected: {rejectReason} — using defaults, no write-back");
                        _store.Clear();
                        return;
                    }
                    file = new LayoutFile { Version = CurrentLayoutVersion, Columns = records };
                    string migratedJson = JsonConvert.SerializeObject(file, Formatting.Indented);
                    File.WriteAllText(_filePath, migratedJson, Encoding.UTF8);
                    _log($"[LayoutStore] migrated array→object ({records.Count} records) — write-back done");
                }

                if (file == null)
                {
                    file = JsonConvert.DeserializeObject<LayoutFile>(json);
                    if (file == null || file.Columns == null)
                    {
                        _log("[LayoutStore] null payload — using defaults");
                        _store.Clear();
                        return;
                    }
                }

                // Version mismatch → discard ALL persisted layouts. Stale records must not be
                // able to push columns off-screen (e.g. the 12 stale records from older builds).
                if (file.Version != CurrentLayoutVersion)
                {
                    _log($"[LayoutStore] layout version mismatch (file={file.Version}, current={CurrentLayoutVersion}) — discarding persisted layouts");
                    _store.Clear();
                    _log($"[LayoutStore] loaded 0 records from {_filePath} (version mismatch, discarded)");
                    return;
                }

                _store.Clear();
                int loaded = 0;
                foreach (var rec in file.Columns)
                {
                    if (string.IsNullOrWhiteSpace(rec.ColumnHeader)) continue;

                    // Reject ONLY genuinely invalid data: unknown list name or non-numeric width.
                    if (!IsKnownList(rec.ListName))
                    {
                        _log($"[LayoutStore] rejected: unknown list name '{rec.ListName}' — using defaults, no write-back");
                        _store.Clear();
                        return;
                    }

                    // Sanitize persisted widths on load: reject non-numeric widths, clamp
                    // absurd values into a sane range.
                    double w = rec.Width;
                    if (double.IsNaN(w) || double.IsInfinity(w))
                    {
                        _log($"[LayoutStore] rejected: non-numeric width for list '{rec.ListName}' col '{rec.ColumnHeader}' — using defaults, no write-back");
                        _store.Clear();
                        return;
                    }
                    if (w < ColumnLayoutController.ColumnMinWidth) w = ColumnLayoutController.ColumnMinWidth;
                    if (w > MaxLayoutWidth) w = MaxLayoutWidth;

                    if (!_store.TryGetValue(rec.ListName, out var cols))
                    {
                        cols = new Dictionary<string, ColumnEntry>(StringComparer.OrdinalIgnoreCase);
                        _store[rec.ListName] = cols;
                    }

                    cols[rec.ColumnHeader] = new ColumnEntry
                    {
                        Width = w,
                        Order = rec.Order,
                        Visible = rec.Visible
                    };
                    loaded++;
                }

                // Assign sequential order (0..n-1 per list) to any record whose order is
                // missing (-1), negative, or duplicated. Valid unique orders are kept as-is.
                NormalizeOrders();

                _log($"[LayoutStore] loaded {loaded} records from {_filePath}");
            }
            catch (Exception ex)
            {
                _log($"[LayoutStore] rejected: unreadable JSON — using defaults, no write-back ({ex.Message})");
                _store.Clear();
            }
        }

        private static readonly HashSet<string> KnownLists =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SOURCE", "PLIST" };

        private static bool IsKnownList(string listName)
            => !string.IsNullOrWhiteSpace(listName) && KnownLists.Contains(listName);

        /// <summary>Try to convert a legacy bare JSON array into LayoutRecords.
        /// Returns false (with rejectReason) only on genuinely invalid data: non-numeric
        /// width or unknown list name. Out-of-range widths are clamped (not rejected);
        /// missing/negative/duplicated orders are left as-is and fixed by NormalizeOrders.</summary>
        private bool TryMigrateArray(string json, out List<LayoutRecord> records, out string rejectReason)
        {
            records = null;
            rejectReason = null;
            try
            {
                var arr = JArray.Parse(json);
                records = new List<LayoutRecord>();
                foreach (var item in arr)
                {
                    var jArr = item as JArray;
                    string listName = jArr != null && jArr.Count > 0 ? (jArr[0]?.ToString() ?? "SOURCE") : "SOURCE";
                    string header = jArr != null && jArr.Count > 1 ? (jArr[1]?.ToString() ?? "") : "";

                    double width = 100.0;
                    if (jArr != null && jArr.Count > 2 && jArr[2] != null)
                    {
                        try { width = jArr[2].Value<double>(); }
                        catch { rejectReason = "non-numeric width"; return false; }
                    }

                    // Missing order defaults to -1 so NormalizeOrders renumbers it.
                    int order = -1;
                    if (jArr != null && jArr.Count > 3 && jArr[3] != null)
                    {
                        if (!int.TryParse(jArr[3]?.ToString(), out order)) order = -1;
                    }

                    bool visible = true;
                    if (jArr != null && jArr.Count > 4 && jArr[4] != null)
                    {
                        if (!bool.TryParse(jArr[4]?.ToString(), out visible)) visible = true;
                    }

                    if (!IsKnownList(listName))
                    {
                        rejectReason = "unknown list name";
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(header)) continue; // headerless rows are skipped

                    // Migration rule: clamp widths to [60,4000], never reject on range.
                    if (width < ColumnLayoutController.ColumnMinWidth) width = ColumnLayoutController.ColumnMinWidth;
                    if (width > MaxLayoutWidth) width = MaxLayoutWidth;

                    records.Add(new LayoutRecord
                    {
                        ListName = listName,
                        ColumnHeader = header,
                        Width = width,
                        Order = order,
                        Visible = visible
                    });
                }
                return true;
            }
            catch (Exception ex)
            {
                rejectReason = "unreadable JSON (" + ex.Message + ")";
                return false;
            }
        }

        /// <summary>For each list, keep valid unique non-negative orders and renumber any
        /// missing (-1), negative, or duplicated order to the next free sequential index,
        /// so every list ends with dense ordering and nothing below 0 can ever be persisted.</summary>
        private void NormalizeOrders()
        {
            foreach (var kvp in _store)
            {
                var cols = kvp.Value;
                if (cols.Count == 0) continue;

                var ordered = cols
                    .Select(kv => new { Entry = kv.Value, SortKey = kv.Value.Order >= 0 ? kv.Value.Order : int.MaxValue, kv.Key })
                    .OrderBy(x => x.SortKey)
                    .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var seen = new HashSet<int>();
                int next = 0;
                foreach (var item in ordered)
                {
                    int o = item.Entry.Order;
                    if (o >= 0 && !seen.Contains(o))
                    {
                        seen.Add(o); // keep valid unique order
                    }
                    else
                    {
                        while (seen.Contains(next)) next++;
                        item.Entry.Order = next;
                        seen.Add(next);
                        next++;
                    }
                }
            }
        }

        public double? GetWidth(string listName, string columnHeader)
        {
            if (_store.TryGetValue(listName, out var cols) &&
                cols.TryGetValue(columnHeader, out var entry))
                return entry.Width;
            return null;
        }

        public bool? GetVisible(string listName, string columnHeader)
        {
            if (_store.TryGetValue(listName, out var cols) &&
                cols.TryGetValue(columnHeader, out var entry))
                return entry.Visible;
            return null;
        }

        public int? GetOrder(string listName, string columnHeader)
        {
            if (_store.TryGetValue(listName, out var cols) &&
                cols.TryGetValue(columnHeader, out var entry))
                return entry.Order;
            return null;
        }

        /// <summary>True when a valid, non-empty record set exists for <paramref name="listName"/>.</summary>
        public bool ContainsList(string listName)
            => _store.TryGetValue(listName, out var cols) && cols.Count > 0;

        public void Record(string listName, string columnHeader, double width, int order, bool visible, string reason = "user")
        {
            if (!_store.TryGetValue(listName, out var cols))
            {
                cols = new Dictionary<string, ColumnEntry>(StringComparer.OrdinalIgnoreCase);
                _store[listName] = cols;
            }

            if (!cols.TryGetValue(columnHeader, out var entry))
            {
                entry = new ColumnEntry();
                cols[columnHeader] = entry;
            }

            entry.Width = width;
            entry.Order = order;
            entry.Visible = visible;
            _dirty = true;
            _lastReason = reason ?? "user";
            ScheduleSave();
        }

        public void Save(string reason = "close")
        {
            DoSave(reason);
        }

        private void ScheduleSave()
        {
            _saveTimer.Change(SaveDebounce, Timeout.InfiniteTimeSpan);
        }

        private void DoSave(string reason)
        {
            try
            {
                if (!_dirty) return;

                // Guarantee every persisted order is a real per-list index (0..n-1) and
                // nothing below 0 is ever written to disk.
                NormalizeOrders();

                var records = _store
                    .SelectMany(kvp => kvp.Value.Select(inner =>
                        new LayoutRecord
                        {
                            ListName = kvp.Key,
                            ColumnHeader = inner.Key,
                            Width = inner.Value.Width,
                            Order = inner.Value.Order,
                            Visible = inner.Value.Visible
                        }))
                    .ToList();

                var file = new LayoutFile { Version = CurrentLayoutVersion, Columns = records };
                string json = JsonConvert.SerializeObject(file, Formatting.Indented);

                // Guard: skip the write when the serialized payload is identical to the
                // last saved payload — stops save churn on no-op updates.
                if (json == _lastPayload)
                {
                    _dirty = false;
                    _lastReason = reason;
                    return;
                }

                File.WriteAllText(_filePath, json, Encoding.UTF8);
                _lastPayload = json;
                _dirty = false;
                _log($"[LAYOUT] saved reason={reason} ({records.Count} records) to {_filePath}");
            }
            catch (Exception ex)
            {
                _log($"[LayoutStore] save failed: {ex.Message}");
            }
        }

        private void DoSave() => DoSave(_lastReason ?? "user");

        private sealed class LayoutRecord
        {
            public string ListName { get; set; }
            public string ColumnHeader { get; set; }
            public double Width { get; set; }
            public int Order { get; set; }
            public bool Visible { get; set; }
        }

        // Root of ui_layout.json: carries a layout version so stale/absurd persisted widths
        // can be detected and discarded on load instead of pushing columns off-screen.
        private sealed class LayoutFile
        {
            public int Version { get; set; }
            public List<LayoutRecord> Columns { get; set; }
        }
    }
}