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
    // ── UX-1 close guard + TP block popup (tsundere Thai, modern chrome) ──
    internal class CloseGuardDialog : ModernDialogBase
    {
        public enum CloseGuardChoice { Cancel, ApplyNow, Discard }

        public CloseGuardChoice Choice { get; private set; } = CloseGuardChoice.Cancel;

        public CloseGuardDialog(int pendingCount)
            : base("เดี๋ยวก่อน! ยังไม่ได้บันทึกนะ", 560)
        {
            Body.Children.Add(MakeMessage(
                "แกยังมีการตั้งค่าที่ค้างอยู่ (Pending) เลยนะ จะปิดแอปทิ้งเฉยๆ เหรอ?\n" +
                "จะให้ฉันบันทึกให้ (Apply now), ทิ้งมันไปเลย (Discard),\n" +
                "หรือจะให้แกกลับไปคิดใหม่ (Cancel)?\n" +
                "เลือกเร็วๆ ฉันไม่รอแกนานหรอก!"));

            // v1.6.5: neon accent removed from popups - theme default button styling.
            var applyBtn   = MakeDialogButton("บันทึกเลย (Apply now)", true);
            var discardBtn = MakeDialogButton("ทิ้งไป (Discard)");
            var cancelBtn  = MakeDialogButton("คิดก่อน (Cancel)");

            applyBtn.Click   += (s, e) => { Choice = CloseGuardChoice.ApplyNow; Close(); };
            discardBtn.Click += (s, e) => { Choice = CloseGuardChoice.Discard;  Close(); };
            cancelBtn.Click  += (s, e) => { Choice = CloseGuardChoice.Cancel;   Close(); };

            Body.Children.Add(MakeButtonRow(applyBtn, discardBtn, cancelBtn));

            // Chrome X / Esc keeps the default Choice = Cancel → aborts the close.
        }
    }
}