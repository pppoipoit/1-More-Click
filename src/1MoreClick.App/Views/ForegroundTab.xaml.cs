using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Views
{
    public partial class ForegroundTab : UserControl
    {
        private readonly ObservableCollection<FgQueueItem> _queue = new();
        private bool _isRunning = false;

        public ForegroundTab()
        {
            InitializeComponent();
            QueueList.ItemsSource = _queue;
        }

        // ── Browse for .txt / .md file ──────────────────────────────────
        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title  = "Select App List",
                Filter = "Text / Markdown (*.txt;*.md)|*.txt;*.md|All files (*.*)|*.*"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                var lines = File.ReadAllLines(dlg.FileName)
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 0 && !l.StartsWith("#"))
                    .ToList();

                _queue.Clear();
                foreach (var line in lines)
                {
                    var parts = line.Split(new[] { '|' }, 2);
                    var path = Environment.ExpandEnvironmentVariables(parts[0].Trim());
                    if (string.IsNullOrWhiteSpace(path)) continue;

                    var args = parts.Length > 1 ? parts[1].Trim() : string.Empty;
                    if (!File.Exists(path))
                    {
                        Log($"WARN: file not found: {path}");
                        continue;
                    }

                    _queue.Add(new FgQueueItem(path, args));
                }

                if (_queue.Count > 0)
                {
                    EmptyState.Visibility  = Visibility.Collapsed;
                    QueueScroll.Visibility = Visibility.Visible;
                    StartBtn.IsEnabled     = true;
                    SomsriText.Text = $"\"โหลดได้ {_queue.Count} รายการ... กด Start ได้เลย ไม่ใช่อยากรอนะ แค่รอเฉยๆ อยู่\"";
                    Log($"Loaded: {dlg.FileName} ({_queue.Count} items)");
                }
                else
                {
                    EmptyState.Visibility = Visibility.Visible;
                    QueueScroll.Visibility = Visibility.Collapsed;
                    StartBtn.IsEnabled = false;
                    SomsriText.Text = "\"ไฟล์ว่างเปล่าเจ้านาย... ลองเพิ่ม path ก่อนได้ไหม\"";
                    Log("WARN: file is empty or has no valid paths");
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR reading file: {ex.Message}");
            }
        }

        // ── Start sequential install queue ─────────────────────────────
        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning || _queue.Count == 0) return;
            _isRunning = true;
            StartBtn.IsEnabled = false;
            BrowseBtn.IsEnabled = false;

            try
            {
                Log($">> Starting install queue ({_queue.Count} items)...");
                SomsriText.Text = "\"เริ่มติดตั้งทีละตัวนะเจ้านาย... เดี๋ยวผมรอให้แต่ละตัวเสร็จก่อน\"";

                int i = 0;
                foreach (var item in _queue)
                {
                    i++;
                    item.Status = FgStatus.Running;
                    Log($">> [{i}/{_queue.Count}] {item.DisplayName}");

                    var result = await Task.Run(() => ProcessHelper.RunInstaller(item.FullPath, item.Args));
                    item.Status = result.ok ? FgStatus.Done : FgStatus.Error;
                    Log((result.ok ? "✅ " : "❌ ") + result.msg);

                    if (!result.ok)
                        Log($">> Continue queue after failure.");

                    await Task.Delay(250);
                }

                Log($">> ✅ All {_queue.Count} items processed!");
                SomsriText.Text = "\"ติดตั้งเสร็จแล้วเจ้านาย... ไม่ใช่เพราะอยากช่วยนะ แค่งานนี้ต้องทำ\"";
            }
            catch (Exception ex)
            {
                Log($">> ❌ Unexpected error during queue: {ex.Message}");
            }
            finally
            {
                _isRunning = false;
                StartBtn.IsEnabled  = _queue.Count > 0;
                BrowseBtn.IsEnabled = true;
            }
        }

        // ── Export Log ────────────────────────────────────────────────
        private void Export_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new SaveFileDialog
                {
                    Title  = "Export Log",
                    Filter = "Text file (*.txt)|*.txt|All files (*.*)|*.*",
                    FileName = $"install-log-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
                };

                if (dlg.ShowDialog() != true) return;

                var log = LogText.Text.Trim();
                if (string.IsNullOrEmpty(log))
                {
                    SomsriText.Text = "\"log ว่างเปล่า... ยังไม่มีอะไรให้ export ค่ะ\"";
                    return;
                }

                File.WriteAllText(dlg.FileName, log, System.Text.Encoding.UTF8);
                SomsriText.Text = $"\"export log ไปที่ {System.IO.Path.GetFileName(dlg.FileName)} เรียบร้อยค้าบ\"";
                Log($">> Log exported: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                Log($">> ERROR exporting log: {ex.Message}");
            }
        }

        // ── Logging ──────────────────────────────────────────────────
        private void Log(string text)
        {
            var ts = DateTime.Now.ToString("HH:mm:ss");
            LogText.Text += $"\n[{ts}] {text}";
            LogScroll.ScrollToBottom();
        }
    }
}