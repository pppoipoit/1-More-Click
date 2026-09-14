// LAZ2 backend verification — mirrors the fixed Log()/AppendLogLine pattern in
// BackgroundCfgTab.xaml.cs: UI-owned WPF elements + Log() called from Task.Run
// background threads (2 simulated rescue passes). PASS = no
// "calling thread cannot access this object" exception.
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

static class Laz2ThreadTest
{
    static TextBlock _logText;
    static ScrollViewer _logScroll;

    static void Log(string text)
    {
        var ts = DateTime.Now.ToString("HH:mm:ss");
        var d = _logText.Dispatcher;
        if (!d.CheckAccess())
        {
            d.Invoke(() => AppendLogLine(ts, text));
            return;
        }
        AppendLogLine(ts, text);
    }

    static void AppendLogLine(string ts, string text)
    {
        _logText.Text += "\n[" + ts + "] " + text;
        _logScroll.ScrollToBottom();
    }

    [STAThread]
    static int Main()
    {
        _logText = new TextBlock();
        _logScroll = new ScrollViewer { Content = _logText };
        var disp = Dispatcher.CurrentDispatcher;

        var bg = Task.Run(new Action(() =>
        {
            for (int pass = 1; pass <= 2; pass++)
            {
                for (int j = 0; j < 100; j++)
                    Log("[LAZARUS] CachePurge pass " + pass + " line " + j);
            }
            disp.BeginInvoke(new Action(() =>
            {
                int lines = _logText.Text.Split('\n').Length - 1;
                Console.WriteLine("THREAD-TEST: PASS - 2 rescue passes, " + lines + " log lines, no cross-thread exception");
                disp.InvokeShutdown();
            }));
        }));

        try { Dispatcher.Run(); }
        catch (Exception ex)
        {
            Console.WriteLine("THREAD-TEST: FAIL - " + ex.Message);
            return 1;
        }
        bg.Wait();
        return 0;
    }
}
