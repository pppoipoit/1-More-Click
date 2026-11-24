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
    /// <summary>
    /// One-liner helpers so every call site goes through ModernDialogBase.
    /// Palette rule (v1.6.5): popups use theme defaults; ShockingPink/NeonGreen reserved for extreme locks.
    /// </summary>
    internal static class ModernPopup
    {
        private static void Show(Window owner, ModernMessageDialog dlg)
        {
            if (owner == null)
                owner = Application.Current?.MainWindow;
            if (owner != null)
                dlg.Owner = owner;
            else
                dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            dlg.ShowDialog();
        }

        /// <summary>Informational popup with a single OK-style button.</summary>
        public static void Info(Window owner, string title, string message, bool success = false)
        {
            Brush accent = null;
            string glyph = "ℹ";
            if (success)
            {
                accent = null;
                glyph = "✓";
            }
            Show(owner, new ModernMessageDialog(title, message,
                new[] { "โอเค เข้าใจแล้ว" }, accent, glyph));
        }

        /// <summary>Error/warning popup (theme default treatment).</summary>
        public static void Error(Window owner, string title, string message)
        {
            Show(owner, new ModernMessageDialog(title, message,
                new[] { "เข้าใจแล้ว" },
                null, "✖"));
        }

        /// <summary>Yes/No confirmation. Returns true only when the primary (yes) action was chosen.</summary>
        public static bool Confirm(Window owner, string title, string message,
                                   string yesLabel, string noLabel)
        {
            var dlg = new ModernMessageDialog(title, message, new[] { yesLabel, noLabel },
                null, "?");
            Show(owner, dlg);
            return dlg.Confirmed;
        }
    }
}