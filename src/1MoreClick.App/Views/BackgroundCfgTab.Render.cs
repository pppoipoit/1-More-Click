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
    public partial class BackgroundCfgTab : UserControl
    {
        private void RenderWuUi()
        {
            WuCtrlHost.Children.Clear();
            _headshotExpander = new Expander { IsExpanded = true };
            var hdr = new WrapPanel { Orientation = Orientation.Horizontal };
            hdr.Children.Add(new TextBlock { Text = "▼ HEADSHOT", FontWeight = FontWeights.Black, FontSize = 13, Margin = new Thickness(2) });
            _headshotExpander.Header = hdr;
            _headshotPanel = new StackPanel { Orientation = Orientation.Vertical };
            bool anyExtremeActive = _deadEndExtreme || _paradise7Extreme;
            foreach (var card in HeadshotCards)
            {
                // Extreme toggles (DeadEnd / Paradise7) are ALWAYS enabled + full opacity.
                // The non-extreme macro heads (os/driver/store) lock when ANY extreme is active.
                bool isExtremeToggle = card.Tag == "deadEnd" || card.Tag == "paradise7";
                bool rowLocked = !isExtremeToggle && anyExtremeActive;

                // Row layout mirrors SUPERCOMBO toggle rows: label left, toggle right.
                var border = new Border
                {
                    Background = (Brush)Application.Current.FindResource("BgMainBrush"),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var labelPanel = new StackPanel { Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
                if (rowLocked) labelPanel.Opacity = 0.3;
                // b30 palette: DeadEnd/Paradise7 ON indicator is NEUTRAL DARK GRAY
                // (owner request: black/gray like the OFF state - no teal/green, no ShockingPink).
                // Locked-row hint text uses the same gray so the whole locked board reads dead/
                // inactive. WPF Colors.DarkGray = #FFA9A9A9. (ShockingPink reverted b28,
                // AccentBrush teal replaced b30.) Styles.xaml keeps ShockingPink/NeonGreen defs.
                bool extremeActiveOnCard = (card.Tag == "deadEnd" && _deadEndExtreme)
                                        || (card.Tag == "paradise7" && _paradise7Extreme);
                var activeIndicator = new SolidColorBrush(Colors.DarkGray);
                activeIndicator.Freeze();
                labelPanel.Children.Add(new TextBlock
                {
                    Text = card.Label,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12.5,
                    Foreground = extremeActiveOnCard ? activeIndicator : (Brush)Application.Current.FindResource("TextPrimaryBrush"),
                    VerticalAlignment = VerticalAlignment.Center
                });
                labelPanel.Children.Add(new TextBlock
                {
                    Text = card.Hint,
                    FontFamily = new FontFamily("Courier New"),
                    FontSize = 10,
                    Foreground = rowLocked ? activeIndicator : (Brush)Application.Current.FindResource("TextMutedBrush")
                });
                var btn = new ToggleButton
                {
                    Style = (Style)Application.Current.FindResource("ToggleSwitch"),
                    Tag = card.Tag,
                    IsEnabled = !rowLocked,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (rowLocked) btn.Opacity = 0.3;
                btn.Click += HeadshotToggle_Click;
                Grid.SetColumn(labelPanel, 0);
                grid.Children.Add(labelPanel);
                Grid.SetColumn(btn, 1);
                grid.Children.Add(btn);
                border.Child = grid;
                _headshotPanel.Children.Add(border);
            }
            // Old Paradise7 button REMOVED — now a toggle in HeadshotCards
            _headshotExpander.Content = _headshotPanel;

            _supercomboExpander = new Expander
            {
                IsExpanded = true,
                Header = new TextBlock { Text = "▼ SUPERCOMBO", FontWeight = FontWeights.Black, FontSize = 13, Margin = new Thickness(2) }
            };
            _supercomboPanel = new StackPanel { Orientation = Orientation.Vertical };
            RenderSupercomboToggles();
            _supercomboExpander.Content = _supercomboPanel;

            WuCtrlHost.Children.Add(_headshotExpander);
            WuCtrlHost.Children.Add(_supercomboExpander);
            UpdateHeadshotButtonStates();
        }

        private void RenderSupercomboToggles()
        {
            _supercomboPanel.Children.Clear();
            bool extremeLocked = _deadEndExtreme || _paradise7Extreme;
            foreach (var id in WuItemIds)
            {
                var item = _allItems?.FirstOrDefault(i => i.Id == id);
                if (item == null) continue;
                var border = new Border
                {
                    Background = (Brush)Application.Current.FindResource("BgMainBrush"),
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var labelPanel = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
                if (extremeLocked) labelPanel.Opacity = 0.3;
                labelPanel.Children.Add(new TextBlock { Text = item.Label, FontWeight = FontWeights.Bold, FontSize = 12.5, Foreground = (Brush)Application.Current.FindResource("TextPrimaryBrush") });
                labelPanel.Children.Add(new TextBlock { Text = item.ShortKeyPath, FontFamily = new FontFamily("Courier New"), FontSize = 10, Foreground = (Brush)Application.Current.FindResource("TextMutedBrush") });
                var pendingText = new TextBlock { Text = "◉ PENDING", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.Orange, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) };
                pendingText.SetBinding(UIElement.VisibilityProperty, new Binding("IsPendingVisible") { Source = item, Converter = new BooleanToVisibilityConverter() });
                labelPanel.Children.Add(pendingText);
                var blockedText = new TextBlock { Text = "◉ BLOCKED", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.FindResource("ShockingPinkBrush"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) };
                blockedText.SetBinding(UIElement.VisibilityProperty, new Binding("IsBlockedVisible") { Source = item, Converter = new BooleanToVisibilityConverter() });
                labelPanel.Children.Add(blockedText);
                var toggle = new ToggleButton
                {
                    Style = (Style)Application.Current.FindResource("ToggleSwitch"),
                    IsChecked = item.IsOn,
                    Tag = item.Id,
                    IsEnabled = !extremeLocked
                };
                if (extremeLocked) toggle.Opacity = 0.3;
                toggle.Click += ItemToggle_Click;
                Grid.SetColumn(labelPanel, 0);
                grid.Children.Add(labelPanel);
                Grid.SetColumn(toggle, 1);
                grid.Children.Add(toggle);
                border.Child = grid;
                _supercomboPanel.Children.Add(border);
            }
        }
        private void RenderList()
        {
            if (_allItems == null) return;

            CatHeader.Text = CatLabels.ContainsKey(_cat) ? CatLabels[_cat] : _cat;
            OsHint.Text = $"{_os.ToUpper()} — grayed items not supported on this OS";

            // WU category uses the HEADSHOT/SUPERCOMBO Accordion UI (built in code-behind)
            if (_cat == "wu")
            {
                CfgList.Visibility = Visibility.Collapsed;
                WuCtrlHost.Visibility = Visibility.Visible;
                RenderWuUi();
                return;
            }

            // All other categories use the existing ItemsControl rendering
            CfgList.Visibility = Visibility.Visible;
            WuCtrlHost.Visibility = Visibility.Collapsed;

            List<CfgItemVm> displayItems;

            if (_cat == "system")
            {
                // Build display list with merged rows
                var systemItems = _allItems.Where(i => i.Category == _cat).ToList();
                var hiddenChildIds = new HashSet<string>();
                var mergedParents = new Dictionary<string, CfgItemVm>();
                var mergedPositions = new Dictionary<string, int>();

                // Identify children to hide and compute merged row positions
                foreach (var kv in MergedRowDefs)
                {
                    foreach (var childId in kv.Value.ChildrenIds)
                        hiddenChildIds.Add(childId);

                    // Position = index of first child in original list
                    int firstChildIndex = systemItems.FindIndex(i => i.Id == kv.Value.ChildrenIds[0]);
                    if (firstChildIndex >= 0)
                        mergedPositions[kv.Key] = firstChildIndex;
                }

                // Create merged row view models
                foreach (var kv in MergedRowDefs)
                {
                    var children = kv.Value.ChildrenIds
                        .Select(id => systemItems.FirstOrDefault(i => i.Id == id))
                        .Where(i => i != null)
                        .ToList();

                    // B40: merged parent truth = ANY child live ON (was All()).
                    // ApplySystemStartupDelay writes only the bcdedit timeout and merely
                    // flips no_logevent's VM flag (LogEvent registry stays at Windows
                    // default) - All() rendered the visible row OFF on fresh machines
                    // even with timeout=30. Children are always queued together, so
                    // Any() is behavior-identical for the deferred-queue path.
                    bool allChildrenOn = children.Any(c => c.IsOn);
                    bool anyChildPending = children.Any(c => c.IsPending);

                    var parent = new CfgItemVm
                    {
                        Id = kv.Key,
                        Label = kv.Value.Label,
                        Category = "system",
                        IsMergedRow = true,
                        ChildrenIds = kv.Value.ChildrenIds.ToArray(),
                        MergeDescription = kv.Value.Description,
                        IsCompatible = children.All(c => c.IsCompatible),
                        IsOn = allChildrenOn,
                        IsPending = anyChildPending,
                        PendingState = anyChildPending ? children.First(c => c.IsPending).PendingState : false,
                        ShortKeyPath = string.Join(" + ", children.Select(c => c.ShortKeyPath))
                    };
                    mergedParents[kv.Key] = parent;
                }

                // Build final display list preserving original order
                var result = new List<CfgItemVm>();
                int mergeIndex = 0;
                var mergedKeys = mergedPositions.Keys.OrderBy(k => mergedPositions[k]).ToList();

                for (int i = 0; i < systemItems.Count; i++)
                {
                    // Insert merged rows at their designated positions
                    while (mergeIndex < mergedKeys.Count && mergedPositions[mergedKeys[mergeIndex]] == i)
                    {
                        result.Add(mergedParents[mergedKeys[mergeIndex]]);
                        mergeIndex++;
                    }

                    if (hiddenChildIds.Contains(systemItems[i].Id))
                        continue;

                    result.Add(systemItems[i]);
                }
                // Append any remaining merged rows
                while (mergeIndex < mergedKeys.Count)
                {
                    result.Add(mergedParents[mergedKeys[mergeIndex]]);
                    mergeIndex++;
                }

                displayItems = result;
            }
            else if (_cat == "security")
            {
                // B-3 P5 Task 2: exact 12-row display order comes from catalog order;
                // superseded rows are filtered out here (still restored by SysDef/OriDef).
                displayItems = _allItems.Where(i => i.Category == _cat && !SecurityHiddenIds.Contains(i.Id)).ToList();
            }
            else
            {
                displayItems = _allItems.Where(i => i.Category == _cat).ToList();
            }

            foreach (var item in displayItems)
            {
                if (item.IsMergedRow) continue; // IsCompatible already computed from children

                if (item.Id == "sec_devdrive")
                {
                    // B-3 P7 R3: Dev Drive Protection is a WORKING toggle on Windows 11
                    // 23H2+ (real OS build >= 22631). Grayed "not supported" ONLY below
                    // that build — never blanket-grayed anymore.
                    // Also check Win7 support via adapter (fail-closed = false on Win7).
                    bool realOsSupports = !OSCapabilityService.Current.IsWin7
                        || Win7RegistryAdapter.HasWin7Support(item.Id);
                    item.IsCompatible = (OsBuild >= DevDriveMinBuild && _os == "win11") && realOsSupports;
                    continue;
                }

                // Real OS Gate (Rule 09): item must be supported on REAL OS (Win7RegistryAdapter for Win7)
                bool realOsSupportsGeneral = !OSCapabilityService.Current.IsWin7
                    || Win7RegistryAdapter.HasWin7Support(item.Id);
                item.IsCompatible = (item.SupportedOS?.Contains(_os) ?? true) && realOsSupportsGeneral;
            }

            CfgList.ItemsSource = null;
            CfgList.ItemsSource = displayItems;
            _currentDisplayItems = displayItems; // B40: lets RefreshMergedParentRows reach the displayed parent VMs
            // B-3 P6 Task 1/2: ApplyMasterSwitchLock() removed — it re-set ItemsSource
            // WITHOUT the SecurityHiddenIds filter (which resurrected the leftover
            // sec_smartscreen row) and grayed security sub-toggles (replaced by the
            // master-cascade). OS gating stays in the IsCompatible loop above.
        }

    }
}