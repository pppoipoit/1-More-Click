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
    // ── B-3 P5 / B-4 merged: Tamper Protection block popup (code-only, no XAML) ──
    internal class TamperBlockDialog : ModernDialogBase
    {
        public bool OpenSecurityRequested { get; private set; } = false;

        public TamperBlockDialog()
            : base("Tamper Protection ยังเปิดอยู่นะ!", 600)
        {
            // Critical warning indicator — theme default per v1.6.5 palette.
            Body.Children.Add(new TextBlock
            {
                Text = "⚠",
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            Body.Children.Add(MakeMessage(
                "เฮ้ย! จะปิด Windows Defender ทั้งที่ Tamper Protection ยังเปิดอยู่เนี่ยนะ?\n" +
                "ระบบมันจะบล็อกแกทันที! ไปปิดมันที่ Windows Security เดี๋ยวนี้...\n" +
                "ไม่ใช่เพราะเป็นห่วงแกนะ แต่ระบบมันพังแล้วฉันลำบากต่างหาก!\n" +
                "กดปุ่มข้างล่างเพื่อไปปิดเดี๋ยวนี้!"));

            var openBtn  = MakeDialogButton("ไปปิดที่ Windows Security เดี๋ยวนี้", true);
            openBtn.MinWidth = 250;
            var laterBtn = MakeDialogButton("เอาไว้ก่อน (Later)");

            openBtn.Click  += (s, e) => { OpenSecurityRequested = true;  Close(); };
            laterBtn.Click += (s, e) => { OpenSecurityRequested = false; Close(); };

            Body.Children.Add(MakeButtonRow(openBtn, laterBtn));
        }
    }
}