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
                // convert in-place, then write back so subsequent loads are clean. ---
                string trimmed = json.TrimStart();
                LayoutFile file = null;
                if (trimmed.StartsWith("["))
                {
                    try
                    {
                        var arr = JArray.Parse(json);
                        var records = new List<LayoutRecord>();
                        var seenOrders = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
                        bool plausible = true;
                        string rejectReason = null;
                        foreach (var item in arr)
                        {
                            // Infer field names from array order: [ListName, ColumnHeader, Width, Order, Visible]
                            // If fewer elements, use defaults.
                            var jArr = item as JArray;
                            var rec = new LayoutRecord
                            {
                                ListName = jArr != null && jArr.Count > 0 ? jArr[0]?.ToString() ?? "SOURCE" : "SOURCE",
                                ColumnHeader = jArr != null && jArr.Count > 1 ? jArr[1]?.ToString() ?? "" : "",
                                Width = jArr != null && jArr.Count > 2 ? jArr[2]?.Value<double>() ?? 100.0 : 100.0,
                                Order = jArr != null && jArr.Count > 3 ? jArr[3]?.Value<int>() ?? 0 : 0,
                                Visible = jArr != null && jArr.Count > 4 ? jArr[4]?.Value<bool>() ?? true : true
                            };

                            // Plausibility gate: an implausible record means the whole array is
                            // untrusted garbage — reject the migration, keep defaults, and do NOT
                            // write corrupted JSON back to disk.
                            if (string.IsNullOrWhiteSpace(rec.ColumnHeader))
                            { plausible = false; rejectReason = "empty header"; break; }
                            if (rec.Width < ColumnLayoutController.ColumnMinWidth || rec.Width > MaxLayoutWidth)
                            { plausible = false; rejectReason = $"width {rec.Width} outside [{ColumnLayoutController.ColumnMinWidth},{MaxLayoutWidth}]"; break; }
                            if (!seenOrders.TryGetValue(rec.ListName, out var orders))
                            { orders = new HashSet<int>(); seenOrders[rec.ListName] = orders; }
                            if (!orders.Add(rec.Order))
                            { plausible = false; rejectReason = $"duplicate order {rec.Order} for list {rec.ListName}"; break; }

                            records.Add(rec);
                        }
                        if (!plausible)
                        {
                            _log($"[LayoutStore] migration rejected: {rejectReason} — using defaults, no write-back");
                            _store.Clear();
                            return;
                        }
                        var migrated = new LayoutFile { Version = CurrentLayoutVersion, Columns = records };
                        string migratedJson = JsonConvert.SerializeObject(migrated, Formatting.Indented);
                        File.WriteAllText(_filePath, migratedJson, Encoding.UTF8);
                        _log("[LayoutStore] migrated array→object");
                        file = migrated; // use the in-memory object directly
                    }
                    catch (Exception ex)
                    {
                        _log($"[LayoutStore] array migration failed ({ex.Message}) — using defaults");
                        _store.Clear();
                        return;
                    }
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

                    // Sanitize persisted widths on load: clamp absurd values into a sane range.
                    double w = rec.Width;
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

                _log($"[LayoutStore] loaded {loaded} records from {_filePath}");
            }
            catch (Exception ex)
            {
                _log($"[LayoutStore] corrupt ({ex.Message}) — using defaults");
                _store.Clear();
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