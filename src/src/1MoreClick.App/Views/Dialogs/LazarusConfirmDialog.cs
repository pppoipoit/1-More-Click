using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;
using OneMoreClick.Core;
using OneMoreClick.Models;

namespace OneMoreClick.Views
{
    // ================================================================
    // LAZ1 - LAZARUS PIT danger-zone confirm dialog.
    // Modal, centered in window; backdrop = semi-transparent scrim
    // (NO real blur). CANCEL / Esc / overlay click close with no action.
    // RUN RESCUE keeps the dialog open (buttons disabled) while the
    // injected sequence runs, then closes. All theme surfaces use
    // SetResourceReference so a live theme switch recolors the open
    // dialog. Red appears ONLY on the warning icon + RUN RESCUE button.
    // ================================================================
    internal sealed class LazarusConfirmDialog : Window
    {
        private readonly Func<bool, Action, Task> _onRunAsync;
        private System.Windows.Threading.DispatcherTimer _ticker;
        private TextBlock _caption;
        private DateTime _stage2At;

        public LazarusConfirmDialog(Window owner, Func<bool, Action, Task> onRunAsync)
        {
            _onRunAsync = onRunAsync;

            // LAZ6 - stage-2 elapsed-time caption: 1s DispatcherTimer (UI thread only).
            // Started when the runner reports stage 2 started, stopped when the run ends.
            _ticker = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _ticker.Tick += (s, e) =>
            {
                if (_caption == null) return;
                var secs = (int)Math.Max(0, (DateTime.Now - _stage2At).TotalSeconds);
                _caption.Text = "Deep Repair running - " + secs + "s elapsed (do not interrupt)";
            };

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Width = 460;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            if (owner != null) Owner = owner;

            // Card: BgMainBrush, radius 16, app shadow (same values as ModernDialogBase).
            var card = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    ShadowDepth = 3,
                    Opacity = 0.15,
                    Direction = 315
                }
            };
            card.SetResourceReference(Border.BackgroundProperty, "BgMainBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

            var stack = new StackPanel { Margin = new Thickness(28, 24, 28, 22) };

            // Warning triangle icon (DangerBrush).
            var triangle = new System.Windows.Shapes.Path
            {
                Width = 40,
                Height = 36,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Data = Geometry.Parse("F1 M13,14 L11,14 11,9 13,9 Z M13,18 L11,18 11,16 13,16 Z M1,21 L23,21 12,2 1,21 Z")
            };
            triangle.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "DangerBrush");
            stack.Children.Add(triangle);

            var title = new TextBlock
            {
                Text = "LAZARUS PIT Rescue",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 6)
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            stack.Children.Add(title);

            var desc = new TextBlock
            {
                Text = "Snapshot current settings, then restore rescue defaults.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                LineHeight = 20,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            desc.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(desc);

            var warn = new TextBlock
            {
                Text = "Warning: Windows Update cache will be moved to a backup folder. Pending updates may need to re-download.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                LineHeight = 16,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 6, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            warn.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(warn);
            stack.Children.Add(MakeBullet("Creates backup snapshot first"));
            stack.Children.Add(MakeBullet("Writes result to pipeline log"));
            // LAZ2 - new rescue step disclosed to the user.
            stack.Children.Add(MakeBullet("Re-enables hard-disabled Windows Update (services + policies)"));

            // LAZ6 - opt-in stage 2. Default UNCHECKED, muted small label; the value is
            // captured on the UI thread inside the RUN RESCUE click handler.
            var deepCheck = new CheckBox
            {
                Content = "Deep Repair (DISM + SFC, 30-60 min)",
                FontSize = 12,
                Cursor = Cursors.Hand,
                Margin = new Thickness(6, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            deepCheck.SetResourceReference(Control.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(deepCheck);

            // Buttons right: CANCEL = outline muted/transparent; RUN RESCUE = filled DangerBrush/white, radius full.
            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            var cancelBtn = MakePillButton("CANCEL", danger: false);
            var runBtn = MakePillButton("RUN RESCUE", danger: true);
            cancelBtn.Click += (s, e) => Close();
            runBtn.Click += async (s, e) =>
            {
                // LAZ6 - the checkbox + toggle states are read HERE, on the UI thread,
                // before any background work starts (LAZ2 thread rule).
                bool deepRepair = deepCheck.IsChecked == true;
                deepCheck.IsEnabled = false;
                cancelBtn.IsEnabled = false;
                runBtn.IsEnabled = false;
                try { if (_onRunAsync != null) await _onRunAsync(deepRepair, StartStage2Ticker); }
                finally { StopStage2Ticker(); Close(); }
            };
            buttons.Children.Add(cancelBtn);
            buttons.Children.Add(runBtn);
            stack.Children.Add(buttons);

            // LAZ6 - caption line: collapsed until stage 2 starts, then ticks every second.
            _caption = new TextBlock
            {
                Text = "",
                FontSize = 12,
                LineHeight = 16,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 10, 0, 0),
                Visibility = Visibility.Collapsed
            };
            _caption.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(_caption);

            card.Child = stack;

            // Backdrop: semi-transparent scrim overlay - NO real blur; click closes, nothing happens.
            var scrim = new Border { Child = card };
            scrim.Background = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0x00, 0x00));
            scrim.MouseLeftButtonDown += (s, e) => Close();

            Content = scrim;

            // Esc closes with no action.
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        /// <summary>LAZ6 - start the 1s elapsed caption (UI thread only, safe to call from anywhere).</summary>
        private void StartStage2Ticker()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(StartStage2Ticker); return; }
            _stage2At = DateTime.Now;
            if (_caption != null)
            {
                _caption.Visibility = Visibility.Visible;
                _caption.Text = "Deep Repair running - 0s elapsed (do not interrupt)";
            }
            try { if (_ticker != null) _ticker.Start(); } catch { }
        }

        /// <summary>LAZ6 - stop the caption ticker (called when the rescue run finishes).</summary>
        private void StopStage2Ticker()
        {
            try { if (_ticker != null) _ticker.Stop(); } catch { }
        }

        private TextBlock MakeBullet(string text)
        {
            var tb = new TextBlock
            {
                Text = "- " + text,
                FontSize = 12.5,
                Margin = new Thickness(6, 2, 0, 2)
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            return tb;
        }

        private Button MakePillButton(string label, bool danger)
        {
            var b = new Button
            {
                Content = label,
                Cursor = Cursors.Hand,
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                Margin = new Thickness(8, 0, 0, 0),
                Padding = new Thickness(18, 8, 18, 8)
            };

            var tpl = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border), "bd");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(999)); // radius full
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Border.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Border.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Border.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Border.PaddingProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;
            b.Template = tpl;

            if (danger)
            {
                b.SetResourceReference(Button.BackgroundProperty, "DangerBrush");
                b.BorderThickness = new Thickness(0);
                b.Foreground = Brushes.White;
            }
            else
            {
                b.Background = Brushes.Transparent;
                b.BorderThickness = new Thickness(1);
                b.SetResourceReference(Button.BorderBrushProperty, "TextMutedBrush");
                b.SetResourceReference(Button.ForegroundProperty, "TextMutedBrush");
            }
            return b;
        }
    }
}