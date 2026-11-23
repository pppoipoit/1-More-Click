using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using OneMoreClick.Core;

namespace OneMoreClick.Models
{
    public class CfgItemVm : INotifyPropertyChanged
    {
        public string   Id           { get; set; }
        public string   Category     { get; set; }
        public string   Label        { get; set; }
        public string   Hive         { get; set; }
        public string   Key          { get; set; }
        public string   ValueName    { get; set; }
        public string   ValueType    { get; set; }
        public object   CfgValue     { get; set; }
        public object   DefaultValue { get; set; }
        public object   MicrosoftDefault { get; set; }
        public object   OnValue      { get; set; }
        public bool     MissingMeansOn { get; set; }
        public bool     RequiresAclBypass { get; set; }
        public string[] SupportedOS  { get; set; }
        public bool     IsCmdType    { get; set; }
        public string   Command      { get; set; }
        public string   ReverseCmd   { get; set; }
        public bool     InvertToggleValue { get; set; }

        // Merged row support
        public bool     IsMergedRow  { get; set; } = false;
        public string[] ChildrenIds  { get; set; } = Array.Empty<string>();
        public string   MergeDescription { get; set; } = string.Empty;

        // Deferred enforcement support
        public bool     IsPending    { get; set; } = false;
        public bool     PendingState { get; set; } = false;
        public string   ParentMergedRowId { get; set; } = null;

        // ── B-3 Phase 2: BLOCKED chip state ────────────────────────────────
        // After an APPLY batch a queued item either lands (IsPending=false /
        // IsBlocked=false), stays PENDING (queued but not yet attempted), or is
        // BLOCKED (attempted but Write/verify failed). The PENDING chip hides once
        // the item is BLOCKED so exactly one chip shows at a time.
        private bool _blocked = false;
        public bool IsBlocked
        {
            get => _blocked;
            set
            {
                _blocked = value;
                OnPropertyChanged(nameof(IsBlocked));
                OnPropertyChanged(nameof(IsBlockedVisible));
                OnPropertyChanged(nameof(IsPendingVisible));
            }
        }
        public bool IsPendingVisible => IsPending && !_blocked;
        public bool IsBlockedVisible => _blocked;

        // ── B-3 Phase 3 / A1: Defender master lock ─────────────────────────────
        // When win_defender is OFF the security sub-items are locked+grayed via
        // this flag (extreme-mode render semantics). The XAML row template binds
        // ToggleButton.IsEnabled through it; ApplyAll also skips locked items.
        private bool _isLocked;
        public bool IsLocked
        {
            get => _isLocked;
            set { _isLocked = value; OnPropertyChanged(nameof(IsLocked)); }
        }

        private bool _isOn;
        public bool IsOn
        {
            get => _isOn;
            set { _isOn = value; OnPropertyChanged(nameof(IsOn)); }
        }

        private bool _isCompatible = true;
        public bool IsCompatible
        {
            get => _isCompatible;
            set { _isCompatible = value; OnPropertyChanged(nameof(IsCompatible)); }
        }

        private string _shortKeyPath;
        public string ShortKeyPath
        {
            get => _shortKeyPath ?? (IsCmdType ? "(command)" : $@"{Hive}\...\{ValueName}");
            set => _shortKeyPath = value;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public static CfgItemVm[] All()
        {
            var items = new List<CfgItemVm>();
            foreach (var entry in RegistryCatalog.All)
            {
                var item = new CfgItemVm
                {
                    Id = entry.Id,
                    Category = entry.Category,
                    Label = entry.Label,
                    Hive = entry.Hive,
                    Key = entry.Key,
                    ValueName = entry.ValueName,
                    ValueType = entry.ValueType,
                    CfgValue = entry.CfgValue,
                    DefaultValue = entry.DefaultValue,
                    MicrosoftDefault = entry.MicrosoftDefault,
                    OnValue = entry.OnValue,
                    MissingMeansOn = entry.MissingMeansOn,
                    RequiresAclBypass = entry.RequiresAclBypass,
                    SupportedOS = entry.SupportedOS,
                    InvertToggleValue = entry.InvertToggleValue,
                    IsCmdType = entry.IsCmdType,
                    Command = entry.Command,
                    ReverseCmd = entry.ReverseCmd,
                    IsMergedRow = false,
                    ChildrenIds = Array.Empty<string>(),
                    MergeDescription = string.Empty,
                    IsPending = false,
                    PendingState = false,
                    ParentMergedRowId = null
                };
                // R4: OS-specific ShortKeyPath for actctr_off row hint
                if (item.Id == "actctr_off")
                {
                    if (OSCapabilityService.Current.IsWin7)
                        item.ShortKeyPath = @"HKCU\...\Policies\Explorer\HideSCAHealth";
                    else
                        item.ShortKeyPath = @"HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance";
                }
                items.Add(item);
            }
            return items.ToArray();
        }
    }
}