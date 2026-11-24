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
    internal class ModernMessageDialog : ModernDialogBase
    {
        public bool Confirmed { get; private set; } = false;

        public ModernMessageDialog(string title, string message, string[] buttonLabels,
                                   Brush accentBrush = null, string glyph = null)
            : base(title)
        {
            if (!string.IsNullOrEmpty(glyph))
            {
                Body.Children.Add(new TextBlock
                {
                    Text = glyph,
                    FontSize = 30,
                    FontWeight = FontWeights.Bold,
                    Foreground = accentBrush ?? (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                    Margin = new Thickness(0, 2, 0, 6)
                });
            }

            Body.Children.Add(MakeMessage(message));

            // Primary action is buttonLabels[0]; it gets the accent background and
            // decides Confirmed=true. B33 button-order fix: primary = LEFT, secondary/cancel = RIGHT.
            var buttons = new Button[buttonLabels.Length];
            for (int i = 0; i < buttonLabels.Length; i++)
            {
                int idx = i;
                var b = MakeDialogButton(buttonLabels[i], idx == 0);
                b.Click += (s, e) => { Confirmed = (idx == 0); Close(); };
                buttons[i] = b;
            }
            // B33: Array.Reverse removed - primary (buttonLabels[0]) now renders LEFT.
            Body.Children.Add(MakeButtonRow(buttons));
        }
    }
}