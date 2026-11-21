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
    internal sealed class LazarusResultDialog : Window
    {
        public LazarusResultDialog(Window owner, bool allPassed, bool deepRepairIncluded)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Width = 420;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            if (owner != null) Owner = owner;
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
            var info = new System.Windows.Shapes.Path
            {
                Width = 40,
                Height = 40,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Data = Geometry.Parse("F0 M12,12 m-10,0 a10,10 0 1 0 20,0 a10,10 0 1 0 -20,0 M10.5,7 L13.5,7 13.5,9 10.5,9 Z M10.75,10.75 L13.25,10.75 13.25,17 10.75,17 Z")
            };
            info.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "AccentBrush");
            stack.Children.Add(info);
            var title = new TextBlock
            {
                Text = "LAZARUS PIT",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 6)
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            stack.Children.Add(title);
            var body = new TextBlock
            {
                Text = (allPassed
                    ? "All steps completed. A reboot is recommended to apply changes."
                    : "Some steps failed. Check the pipeline log. A reboot may still help.")
                    + (deepRepairIncluded ? " Deep Repair included." : ""),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                LineHeight = 20,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            };
            body.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            stack.Children.Add(body);
            var okBtn = MakeResultOkButton();
            okBtn.HorizontalAlignment = HorizontalAlignment.Center;
            okBtn.Click += (s, e) => Close();
            stack.Children.Add(okBtn);
            card.Child = stack;
            var scrim = new Border { Child = card };
            scrim.Background = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0x00, 0x00));
            Content = scrim;
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }
        private Button MakeResultOkButton()
        {
            var b = new Button
            {
                Content = "OK",
                Cursor = Cursors.Hand,
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                MinWidth = 120,
                Padding = new Thickness(18, 8, 18, 8)
            };
            var tpl = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border), "bd");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(999));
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
            b.SetResourceReference(Button.BackgroundProperty, "AccentBrush");
            var onAccent = Application.Current.TryFindResource("OnAccentBrush") as Brush ?? Brushes.White;
            b.Foreground = onAccent;
            return b;
        }
    }
}