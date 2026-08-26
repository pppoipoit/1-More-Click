using System;
using System.Security.Principal;
using System.Windows;
using OneMoreClick.Core;
using OneMoreClick.Views;

namespace OneMoreClick
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (!ElevationHelper.IsAdmin())
            {
                // v1.6.4 b27: modern tsundere dialog instead of System MessageBox.
                try
                {
                    ModernPopup.Error(null,
                        "สิทธิ์ Admin ไม่มีนะ!",
                        "เปิดแอปแบบปกติมาเหรอ? การแก้ system settings ต้องใช้สิทธิ์ Administrator เท่านั้นนะ!\n\n" +
                        "คลิกขวาที่ 1MoreClick แล้วเลือก 'Run as Administrator' เดี๋ยวนี้!\n" +
                        "ไม่มีสิทธิ์ก็ไม่มีอะไรเกิดขึ้นหรอก... อย่าคิดว่าฉันจะรับผิดชอบนะ!");
                }
                catch { /* theme not ready yet — still exit safely below */ }
                Environment.Exit(0);
            }
        }
    }
}