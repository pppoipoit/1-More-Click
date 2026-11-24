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
    // ── v1.6.2 UI Polish: modern custom-chrome popup base (code-only, no XAML) ──
    // No default Windows chrome: WindowStyle=None + AllowsTransparency + rounded
    // 8px border + soft DropShadow (10/3/0.3) + custom title bar with close button.
    // Every popup in the app inherits from this.
    internal abstract class ModernDialogBase : Window
    {
        protected ModernDialogBase(string title, double width = 540)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;   // lets the rounded border show
            Width = width;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;

            // T3d: title bar follows theme tokens
            var titleBar = new Grid
            {
                Margin = new Thickness(24, 16, 16, 0),
                Background = (Brush)Application.Current.FindResource("BgBarBrush")
            };
            titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleText = new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 15,
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(titleText, 0);
            titleBar.Children.Add(titleText);

            var closeBtn = new Button
            {
                Content = "✕",
                Width = 30,
                Height = 26,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = (Brush)Application.Current.FindResource("TextSecondaryBrush"),
                FontWeight = FontWeights.Bold,
                FontSize = 13
            };
            closeBtn.Click += (s, e) => Close();
            Grid.SetColumn(closeBtn, 1);
            titleBar.Children.Add(closeBtn);

            // T3d: content panel follows theme tokens
            Body = new StackPanel
            {
                Margin = new Thickness(24, 12, 24, 20),
                Background = (Brush)Application.Current.FindResource("BgBarBrush")
            };

            var root = new StackPanel();
            root.Children.Add(titleBar);
            root.Children.Add(Body);

            var chrome = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = (Brush)Application.Current.FindResource("BgMainBrush"),   // T3d: dialog background follows theme
                BorderBrush = (Brush)Application.Current.FindResource("BorderBrush"),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    ShadowDepth = 3,
                    Opacity = 0.15,
                    Direction = 315
                }
            };
            chrome.Child = root;
            Content = chrome;

            // Whole surface is draggable (replaces the removed Windows title bar).
            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                { try { DragMove(); } catch { } }
            };
        }

        /// <summary>Content area below the custom title bar — add message + buttons here.</summary>
        protected StackPanel Body { get; }

        protected TextBlock MakeMessage(string text)
        {
            return new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13.5,
                LineHeight = 22,
                Background = (Brush)Application.Current.FindResource("BgLogBrush"),   // T3d: message body area follows theme
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                Margin = new Thickness(0, 4, 0, 18)
            };
        }

        protected Button MakeDialogButton(string label, bool isPrimary = false)
        {
            // T3d: primary (OK/confirm) button is ALWAYS accent-highlighted with
            // on-accent foreground; secondary/cancel stays plain + subordinate.
            var accentBrush = (Brush)Application.Current.FindResource("AccentBrush");
            var onAccentBrush = Application.Current.TryFindResource("OnAccentBrush") as Brush ?? Brushes.White;
            return new Button
            {
                Content = label,
                MinWidth = 110,
                Margin = new Thickness(8, 0, 0, 0),
                Padding = new Thickness(10, 6, 10, 6),
                Cursor = System.Windows.Input.Cursors.Hand,
                FontWeight = FontWeights.Bold,
                Background = isPrimary ? accentBrush : (Brush)Application.Current.FindResource("BgBarBrush"),
                BorderBrush = isPrimary ? accentBrush : (Brush)Application.Current.FindResource("BorderBrush"),
                BorderThickness = new Thickness(1),
                Foreground = isPrimary ? onAccentBrush : (Brush)Application.Current.FindResource("TextPrimaryBrush")
            };
        }

        protected StackPanel MakeButtonRow(params Button[] buttons)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            // B33 button-order fix (position/margin only): gap BETWEEN buttons; the
            // first (primary) button sits flush - clear its leading 8px margin.
            for (int btnIdx = 0; btnIdx < buttons.Length; btnIdx++)
            {
                buttons[btnIdx].Margin = btnIdx == 0 ? new Thickness(0) : new Thickness(8, 0, 0, 0);
                row.Children.Add(buttons[btnIdx]);
            }
            return row;
        }
    }
}