using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OneMoreClick.Core;

namespace OneMoreClick.Views
{
    public partial class ForegroundTab : UserControl
    {
        // ── row view-model for SOURCE / PLIST lists (bound from XAML DataTemplates) ──
        public class FgFileVm
        {
            public string FullPath { get; set; }
            public string Args { get; set; }
            public string Name { get; set; }
            public string Size { get; set; }
            public string Type { get; set; }
            public string DateModified { get; set; }

            public static FgFileVm FromPath(string path, string args = "")
            {
                var vm = new FgFileVm
                {
                    FullPath = path,
                    Args = args ?? string.Empty,
                    Name = Path.GetFileName(path),
                    Size = "—",
                    Type = "File",
                    DateModified = "—"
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

        private readonly ObservableCollection<FgFileVm> _plist = new();
        private readonly ObservableCollection<FgFileVm> _sourceFiles = new();

        private bool _isRunning;
        private bool _builderMode;      // false = Screen 1 (empty), true = Screen 2 (builder)
        private string _plistPath;      // last plist file used by SAVE / export_plist
        private string _currentFolder;  // currently selected SOURCE folder

        public ForegroundTab()
        {
            InitializeComponent();
            SourceFileList.ItemsSource = _sourceFiles;
            PlistFileList.ItemsSource = _plist;
            InitSourceTree();
            UpdateScreen();
        }
        // ══════════════════════ screen state (Screen 1 <-> Screen 2) ══════════════════════
        private void UpdateScreen()
        {
            bool b = _builderMode;
            EmptyBrowseBtn.Visibility       = b ? Visibility.Collapsed : Visibility.Visible;
            BuilderHeaderButtons.Visibility = b ? Visibility.Visible : Visibility.Collapsed;
            EmptyStateCard.Visibility       = b ? Visibility.Collapsed : Visibility.Visible;
            BuilderCardContent.Visibility   = b ? Visibility.Visible : Visibility.Collapsed;
            EmptyStartBtn.Visibility        = b ? Visibility.Collapsed : Visibility.Visible;
            BuilderFooterButtons.Visibility = b ? Visibility.Visible : Visibility.Collapsed;

            if (_isRunning) return;
            EmptyStartBtn.IsEnabled  = _plist.Count > 0;
            AddBtn.IsEnabled         = true;
            RemoveBtn.IsEnabled      = true;
            SaveBtn.IsEnabled        = true;
            RabbitRunBtn.IsEnabled   = true;
            SnailTurboBtn.IsEnabled  = true;
            CreatePlistBtn.IsEnabled = true;
            ExportPlistBtn.IsEnabled = true;
            ImportPlistBtn.IsEnabled = true;
            EmptyBrowseBtn.IsEnabled = true;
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
                AddBtn.IsEnabled         = false;
                RemoveBtn.IsEnabled      = false;
                SaveBtn.IsEnabled        = false;
                RabbitRunBtn.IsEnabled   = false;
                SnailTurboBtn.IsEnabled  = false;
                EmptyStartBtn.IsEnabled  = false;
                CreatePlistBtn.IsEnabled = false;
                ExportPlistBtn.IsEnabled = false;
                ImportPlistBtn.IsEnabled = false;
                EmptyBrowseBtn.IsEnabled = false;
            }
            else
            {
                UpdateScreen();
            }
        }
        // ══════════════════════ SOURCE tree (This PC -> drives -> folders, lazy) ══════════════════════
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
                    _sourceFiles.Add(FgFileVm.FromPath(f.FullName));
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
        // ══════════════════════ plist load / create / export / save ══════════════════════
        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select App List",
                Filter = "Text / Markdown (*.txt;*.md)|*.txt;*.md|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;
            LoadPlistFromFile(dlg.FileName);
        }

        private void ImportPlist_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Import PLIST",
                Filter = "Plist (*.txt;*.md;*.plist)|*.txt;*.md;*.plist|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;
            LoadPlistFromFile(dlg.FileName);
        }

        private void LoadPlistFromFile(string file)
        {
            try
            {
                var lines = File.ReadAllLines(file)
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 0 && !l.StartsWith("#"))
                    .ToList();

                _plist.Clear();
                int skipped = 0;
                foreach (var line in lines)
                {
                    var parts = line.Split(new[] { '|' }, 2);
                    var path = Environment.ExpandEnvironmentVariables(parts[0].Trim());
                    if (string.IsNullOrWhiteSpace(path)) continue;
                    if (!File.Exists(path)) { Log($"WARN: file not found: {path}"); skipped++; continue; }
                    var args = parts.Length > 1 ? parts[1].Trim() : string.Empty;
                    _plist.Add(FgFileVm.FromPath(path, args));
                }

                _plistPath = file;
                if (_plist.Count > 0) EnterBuilder();
                UpdateScreen();
                HintCardText.Text = _plist.Count > 0
                    ? $"\"โหลดได้ {_plist.Count} รายการ... กด RABBIT_RUN หรือ SNAIL_TURBO ได้เลย ไม่ใช่ว่ารอนะ แค่รอเฉยๆ อยู่\""
                    : "\"ไฟล์ว่างเปล่าเจ้านาย... ลองเพิ่ม path ก่อนได้ไหม\"";
                Log($"Loaded: {file} ({_plist.Count} items" + (skipped > 0 ? $", {skipped} skipped" : "") + ")");
            }
            catch (Exception ex)
            {
                Log($"ERROR reading file: {ex.Message}");
            }
        }

        private void CreatePlist_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Create PLIST",
                Filter = "Plist (*.txt;*.plist)|*.txt;*.plist|Text file (*.txt)|*.txt|All files (*.*)|*.*",
                FileName = $"autopilot-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                File.WriteAllText(dlg.FileName,
                    "# Auto_Pilot plist — one full path per line, add |args for silent install\r\n",
                    System.Text.Encoding.UTF8);
                _plistPath = dlg.FileName;
                Log($">> create_plist: {dlg.FileName}");
                HintCardText.Text = "\"...สร้าง plist ใหม่แล้ว อย่าลืม ADD แล้ว SAVE นะเจ้านาย\"";
            }
            catch (Exception ex)
            {
                Log($">> ERROR create_plist: {ex.Message}");
            }
        }

        private void ExportPlist_Click(object sender, RoutedEventArgs e) => SavePlist(true, "Export PLIST");
        private void Save_Click(object sender, RoutedEventArgs e)       => SavePlist(false, "Save PLIST");

        private void SavePlist(bool forceDialog, string title)
        {
            try
            {
                if (!forceDialog && _plist.Count == 0)
                {
                    Log(">> SAVE: plist ว่างเปล่า — ยังไม่มีอะไรให้บันทึก");
                    return;
                }

                string target = _plistPath;
                if (forceDialog || string.IsNullOrWhiteSpace(target))
                {
                    var dlg = new SaveFileDialog
                    {
                        Title = title,
                        Filter = "Plist (*.txt;*.plist)|*.txt;*.plist|All files (*.*)|*.*",
                        FileName = string.IsNullOrWhiteSpace(target)
                            ? $"autopilot-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
                            : Path.GetFileName(target)
                    };
                    if (dlg.ShowDialog() != true) return;
                    target = dlg.FileName;
                }

                var lines = _plist.Select(i => string.IsNullOrWhiteSpace(i.Args)
                    ? i.FullPath
                    : i.FullPath + "|" + i.Args);
                File.WriteAllText(target, string.Join("\r\n", lines) + "\r\n", System.Text.Encoding.UTF8);
                _plistPath = target;
                Log($">> saved plist: {target} ({_plist.Count} items)");
            }
            catch (Exception ex)
            {
                Log($">> ERROR saving plist: {ex.Message}");
            }
        }
        // ══════════════════════ ADD / REMOVE ══════════════════════
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var selected = SourceFileList.SelectedItems.Cast<FgFileVm>().ToList();
            if (selected.Count == 0)
            {
                Log(">> ADD: เลือกไฟล์ใน SOURCE ก่อนสิเจ้านาย");
                return;
            }

            int added = 0, dup = 0;
            foreach (var item in selected)
            {
                if (_plist.Any(p => string.Equals(p.FullPath, item.FullPath, StringComparison.OrdinalIgnoreCase)))
                {
                    dup++;
                    continue;
                }
                _plist.Add(new FgFileVm
                {
                    FullPath = item.FullPath,
                    Args = string.Empty,
                    Name = item.Name,
                    Size = item.Size,
                    Type = item.Type,
                    DateModified = item.DateModified
                });
                added++;
            }

            EnterBuilder();
            UpdateScreen();
            Log($">> ADD: +{added} → PLIST {_plist.Count} items" + (dup > 0 ? $" (dup skipped {dup})" : ""));
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            var selected = PlistFileList.SelectedItems.Cast<FgFileVm>().ToList();
            if (selected.Count == 0)
            {
                Log(">> REMOVE: เลือกรายการใน PLIST ก่อนสิเจ้านาย");
                return;
            }

            foreach (var item in selected)
                _plist.Remove(item);
            UpdateScreen();
            Log($">> REMOVE: -{selected.Count} → PLIST {_plist.Count} items");
        }

        // ══════════════════════ run modes ══════════════════════
        // RABBIT_RUN  = fast, parallel (max 3 installers at once)
        // SNAIL_TURBO = slow, strictly sequential + per-item result check
        // START FOREGROUND RUN (screen 1) = same sequential path (legacy behavior)
        private void RabbitRun_Click(object sender, RoutedEventArgs e)  => _ = RunQueueAsync(true);
        private void SnailTurbo_Click(object sender, RoutedEventArgs e) => _ = RunQueueAsync(false);
        private void Start_Click(object sender, RoutedEventArgs e)      => _ = RunQueueAsync(false);

        private async Task RunQueueAsync(bool parallel)
        {
            if (_isRunning) return;
            if (_plist.Count == 0)
            {
                Log(">> RUN: PLIST ว่าง ยังไม่มีอะไรให้ติดตั้ง");
                return;
            }

            SetRunState(true);
            try
            {
                Log($">> {(parallel ? "RABBIT_RUN (parallel x3)" : "SNAIL_TURBO (sequential)")} — starting {_plist.Count} items...");
                HintCardText.Text = parallel
                    ? "\"วิ่งเร็วแบบกระต่ายนะเจ้านาย... ระวังเครื่องอืด\""
                    : "\"ค่อยๆ ทีละตัว... ช้าแต่ชัวร์นะเจ้านาย\"";

                var snapshot = _plist.ToList();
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

                Log($">> {(fail == 0 ? "✅" : "⚠")} finished: {done} ok / {fail} failed ({(parallel ? "RABBIT_RUN" : "SNAIL_TURBO")})");
                HintCardText.Text = fail == 0
                    ? "\"เสร็จหมดแล้วเจ้านาย... ไม่ใช่เพราะอยากช่วยนะ แค่งานนี้ต้องทำ\""
                    : $"\"มี {fail} ตัวพังนะเจ้านาย ลองดู log เอาเอง\"";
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
        // ══════════════════════ export log ══════════════════════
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
                    HintCardText.Text = "\"log ว่างเปล่า... ยังไม่มีอะไรให้ export ค่ะ\"";
                    return;
                }

                File.WriteAllText(dlg.FileName, log, System.Text.Encoding.UTF8);
                HintCardText.Text = $"\"export log ไปที่ {Path.GetFileName(dlg.FileName)} เรียบร้อยค้าบ\"";
                Log($">> Log exported: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                Log($">> ERROR exporting log: {ex.Message}");
            }
        }

        // ══════════════════════ logging ══════════════════════
        private void Log(string text)
        {
            var ts = DateTime.Now.ToString("HH:mm:ss");
            LogText.Text += $"\n[{ts}] {text}";
            LogScroll.ScrollToBottom();
        }





    }
}
