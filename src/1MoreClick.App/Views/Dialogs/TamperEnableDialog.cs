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
    // ── v1.6.4 b27: generic modern message dialog (replaces every remaining
    // System.Windows.MessageBox in the app). Inherits ALL chrome rules from
    // ModernDialogBase: no default chrome, AllowsTransparency, rounded 8,
    // soft shadow, custom title bar with drag move + close.
    // ---- B36: Tamper Protection ENABLE popup (code-only, no XAML) ----
    // Appears when sec_tamper is queued ON / factory-restored: enabling Tamper
    // Protection is NOT scriptable - it must be done by a human in the Windows
    // Security UI. Mirror class of TamperBlockDialog with opposite guidance.
    internal class TamperEnableDialog : ModernDialogBase
    {
        public bool OpenSecurityRequested { get; private set; } = false;

        public TamperEnableDialog()
            : base("Tamper Protection ยังปิดอยู่นะ!", 600)
        {
            Body.Children.Add(new TextBlock
            {
                Text = "⚠",
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            Body.Children.Add(MakeMessage(
                "จะเปิด Tamper Protection เหรอ? ระบบมันไม่ยอมให้ฉันเขียนค่าเองหรอก\n" +
                "ต้องไปกดเปิดเองที่ Windows Security เท่านั้น! กดปุ่มข้างล่างแล้วไปเปิดซะ...\n" +
                "ไม่ใช่เพราะฉันอยากสั่งแกนะ แต่ Microsoft มันล็อกไว้แบบนี้ต่างหาก!"));

            var openBtn  = MakeDialogButton("ไปเปิดที่ Windows Security เดี๋ยวนี้", true);
            openBtn.MinWidth = 250;
            var laterBtn = MakeDialogButton("เอาไว้ก่อน");

            openBtn.Click  += (s, e) => { OpenSecurityRequested = true;  Close(); };
            laterBtn.Click += (s, e) => { OpenSecurityRequested = false; Close(); };

            Body.Children.Add(MakeButtonRow(openBtn, laterBtn));
        }
    }
}